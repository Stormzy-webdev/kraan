// Everything Kraan needs on Azure, on free tiers only.
// Nothing here runs by itself: see infra/README.md.
//
//   web app (F1) --managed identity--> Azure SQL (free offer)
//        \--> Application Insights (daily cap)
//   GitHub Actions --OIDC--> deploy identity --> web app + database

@description('Azure region. The free plan and the free database must both be offered there.')
param location string = resourceGroup().location

@description('Web addresses allowed to call the API: the real site and localhost, nothing else.')
param allowedOrigins array = [
  'http://localhost:5173'
]

@description('How GitHub names this repo when it signs in. The numbers are permanent IDs, so a new repo with the same name is not accepted. See it with: gh api repos/OWNER/REPO/actions/oidc/customization/sub')
param githubSubjectPrefix string = 'repo:Stormzy-webdev@258890045/kraan@1488127709'

// Web app and SQL server names must be unique across all of Azure.
var suffix = uniqueString(resourceGroup().id)
var appName = 'kraan-api-${suffix}'
var sqlServerName = 'kraan-sql-${suffix}'
var databaseName = 'kraan'

// ---------------------------------------------------------------- Monitoring

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'kraan-logs'
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
    // The first 5 GB a month are free. 0.1 GB a day stops at about 3 GB.
    workspaceCapping: {
      dailyQuotaGb: json('0.1')
    }
  }
}

resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'kraan-insights'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}

// ---------------------------------------------------- Who GitHub Actions is

// GitHub proves who it is with a short-lived token (OIDC), so there is no
// password or key to store.
resource deployIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'kraan-deploy'
  location: location

  resource github 'federatedIdentityCredentials' = {
    name: 'github-production'
    properties: {
      issuer: 'https://token.actions.githubusercontent.com'
      // Only jobs in this repo's "production" environment are accepted.
      subject: '${githubSubjectPrefix}:environment:production'
      audiences: [
        'api://AzureADTokenExchange'
      ]
    }
  }
}

// ----------------------------------------------------------- Who the API is

// The API signs in to the database as this identity, so it has no password.
resource apiIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'kraan-api'
  location: location
}

// ------------------------------------------------------------------ Database

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: sqlServerName
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    administrators: {
      administratorType: 'ActiveDirectory'
      // No SQL passwords at all, only Microsoft Entra sign-ins.
      azureADOnlyAuthentication: true
      // The deploy identity is the admin because it runs the migrations.
      login: deployIdentity.name
      principalType: 'Application'
      // For an application this is the client ID, not the object ID.
      sid: deployIdentity.properties.clientId
      tenantId: subscription().tenantId
    }
  }

  // 0.0.0.0 is Azure's special value for "services inside Azure". The free web
  // app has no fixed address and GitHub's runners are on Azure, so both need it.
  // Getting past it still takes one of the two identities above.
  resource allowAzure 'firewallRules' = {
    name: 'AllowAzureServices'
    properties: {
      startIpAddress: '0.0.0.0'
      endIpAddress: '0.0.0.0'
    }
  }

  resource database 'databases' = {
    name: databaseName
    location: location
    sku: {
      name: 'GP_S_Gen5' // serverless: it sleeps when nobody uses it
      tier: 'GeneralPurpose'
      family: 'Gen5'
      capacity: 2 // the most it may use, in vCores
    }
    properties: {
      useFreeLimit: true
      // Out of free time? Switch off until next month. Never 'BillOverUsage'.
      freeLimitExhaustionBehavior: 'AutoPause'
      autoPauseDelay: 15 // minutes, fixed by the free offer
      minCapacity: json('0.5')
      maxSizeBytes: 34359738368 // 32 GB, the free amount
      requestedBackupStorageRedundancy: 'Local'
    }
  }
}

// ------------------------------------------------------------------- Web app

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: 'kraan-plan'
  location: location
  sku: {
    name: 'F1'
    tier: 'Free'
  }
}

resource api 'Microsoft.Web/sites@2023-12-01' = {
  name: appName
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${apiIdentity.id}': {}
    }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      netFrameworkVersion: 'v10.0'
      use32BitWorkerProcess: true // F1 has no 64-bit option
      alwaysOn: false // not available on F1
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      appSettings: concat(
        [
          {
            name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
            value: insights.properties.ConnectionString
          }
          {
            name: 'ConnectionStrings__Kraan'
            // User Id says which identity to use; there is no password. Pooling is off because a pooled connection stays open
            // after use, and an open connection keeps the free database awake.
            value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${databaseName};Authentication=Active Directory Managed Identity;User Id=${apiIdentity.properties.clientId};Encrypt=True;Connect Timeout=60;Pooling=False'
          }
        ],
        map(range(0, length(allowedOrigins)), i => {
          name: 'AllowedOrigins__${i}'
          value: string(allowedOrigins[i])
        })
      )
    }
  }
}

// The deploy identity may manage this one web app and nothing else.
var websiteContributor = subscriptionResourceId(
  'Microsoft.Authorization/roleDefinitions',
  'de139f84-1756-47ae-9be6-808fbbe84772'
)

resource deployRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(api.id, deployIdentity.id, websiteContributor)
  scope: api
  properties: {
    roleDefinitionId: websiteContributor
    principalId: deployIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// ------------------- Values to copy into GitHub's variables. None are secret.

output AZURE_CLIENT_ID string = deployIdentity.properties.clientId
output AZURE_TENANT_ID string = subscription().tenantId
output AZURE_SUBSCRIPTION_ID string = subscription().subscriptionId
output AZURE_API_CLIENT_ID string = apiIdentity.properties.clientId
output AZURE_WEBAPP_NAME string = api.name
output AZURE_SQL_SERVER string = sqlServer.properties.fullyQualifiedDomainName
output AZURE_SQL_DATABASE string = databaseName
output API_URL string = 'https://${api.properties.defaultHostName}'
