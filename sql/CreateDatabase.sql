/*
    Lead Finder — database setup script
    ------------------------------------
    Run this once against your local SQL Server instance (SQL Server Management Studio,
    Azure Data Studio, or sqlcmd) before using the "Save to DB" button in the app.

    It creates the LeadFinderDb database (if missing) and the dbo.Leads table (if missing).
    The app itself also creates the table automatically on first "Save to DB" if you skip this
    script, so re-running it is optional but harmless — every statement below is idempotent.

    After running this, open the app's Settings > Database tab and enter:
      Server:    the SQL Server instance name (e.g. "localhost", ".\SQLEXPRESS", or "(local)")
      Database:  LeadFinderDb  (or whatever name you used if you changed it below)
*/

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'LeadFinderDb')
BEGIN
    CREATE DATABASE LeadFinderDb;
END
GO

USE LeadFinderDb;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Leads' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.Leads
    (
        Id              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CreatedDate     DATETIME2          NOT NULL CONSTRAINT DF_Leads_CreatedDate DEFAULT (SYSDATETIME()),
        BusinessName    NVARCHAR(300)      NOT NULL,
        Category        NVARCHAR(200)      NULL,
        Address         NVARCHAR(500)      NULL,
        Phone           NVARCHAR(50)       NULL,
        Website         NVARCHAR(500)      NULL,
        Email           NVARCHAR(320)      NOT NULL,
        GooglePlaceId   NVARCHAR(200)      NULL,
        Rating          FLOAT              NULL,
        ReviewCount     INT                NULL,
        BusinessStatus  NVARCHAR(50)       NULL,

        -- Enforces "no duplicate email addresses" at the database level, on top of the app's
        -- own pre-insert check. Uses the server's default collation, which is case-insensitive
        -- on virtually all SQL Server installs (SQL_Latin1_General_CP1_CI_AS or similar), so
        -- "Info@Acme.com" and "info@acme.com" are treated as the same address.
        CONSTRAINT UQ_Leads_Email UNIQUE (Email)
    );

    CREATE INDEX IX_Leads_CreatedDate ON dbo.Leads (CreatedDate);
END
GO
