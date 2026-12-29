# Azure setup

`main.bicep` describes everything Kraan uses on Azure. Nothing has been created from it yet.

| What | Free limit | What stops it costing money |
|---|---|---|
| App Service F1 | 60 CPU minutes a day | The API stops until midnight UTC |
| Azure SQL, free offer | 100,000 vCore seconds and 32 GB a month | `AutoPause`: the database switches off until next month |
| Application Insights | 5 GB of logs a month | Capped at 0.1 GB a day |
| Two managed identities | Free | |

## Setting it up

Only after the Azure account, MFA and the $1 budget alert are in place.

```bash
az login
az group create --name kraan --location southafricanorth

# Shows what would be created, without creating it
az deployment group what-if --resource-group kraan --template-file infra/main.bicep

# Creates it
az deployment group create --resource-group kraan --template-file infra/main.bicep --query properties.outputs
```

Then on GitHub, under Settings, Environments, make an environment called `production`. In it, set "Deployment branches and tags" to "Selected branches and tags" and add only `main`: Azure trusts anything that runs in this environment, so without this any branch could deploy. Under Settings, Secrets and variables, Actions, Variables, add each value from the output under the same name. None of them are secret.

Add the real site to `allowedOrigins` in `main.bicep` once it has an address.

## Check first

The database only lasts the month if it sleeps. Check in the portal that it pauses after 15 minutes of no use, and watch the free amount left in the first week.

Microsoft's docs don't say whether managed identities work on the free F1 plan. Test that straight after creating it, before relying on it.
