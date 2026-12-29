-- Lets the API's identity (kraan-api) read and add rows, and nothing more: it can't
-- change or delete reports, or touch the tables themselves.
-- Safe to run on every deploy.
-- $(ApiClientId) is filled in by the deploy workflow.

-- Azure SQL recognises an app by its client ID, stored as binary.
DECLARE @sid nvarchar(100) =
    CONVERT(nvarchar(100), CONVERT(varbinary(16), CONVERT(uniqueidentifier, '$(ApiClientId)')), 1);

-- If the identity was deleted and made again it has a new ID, so drop the old user.
IF EXISTS (
    SELECT 1 FROM sys.database_principals
    WHERE name = 'kraan-api' AND CONVERT(nvarchar(100), sid, 1) <> @sid
)
    DROP USER [kraan-api];

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'kraan-api')
    EXEC ('CREATE USER [kraan-api] WITH SID = ' + @sid + ', TYPE = E');

GRANT SELECT ON dbo.Suburbs TO [kraan-api];
GRANT SELECT, INSERT ON dbo.Reports TO [kraan-api];
