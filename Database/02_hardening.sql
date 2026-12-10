-- =============================================================================
-- EcoVision Database Hardening Migration (02_hardening.sql)
-- Target: SQL Server ((localdb)\MSSQLLocalDB, Database: EcoVision)
-- Non-destructive & idempotent: adds security/concurrency columns, indexes,
-- CHECK constraints, and immutability/soft-delete triggers.
-- =============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- -----------------------------------------------------------------------------
-- 1. Additive Columns
-- -----------------------------------------------------------------------------

-- Users: SecurityStamp, IsActive, LastLoginAt
IF COL_LENGTH(N'dbo.Users', N'SecurityStamp') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD SecurityStamp NVARCHAR(32) NOT NULL
            CONSTRAINT DF_Users_SecurityStamp DEFAULT (REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''));
END
GO

IF COL_LENGTH(N'dbo.Users', N'IsActive') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD IsActive BIT NOT NULL
            CONSTRAINT DF_Users_IsActive DEFAULT (1);
END
GO

IF COL_LENGTH(N'dbo.Users', N'LastLoginAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD LastLoginAt DATETIME2(7) NULL;
END
GO

-- AuthTokens: RevokedAt, RowVersion (concurrency-safe refresh rotation)
IF COL_LENGTH(N'dbo.AuthTokens', N'RevokedAt') IS NULL
BEGIN
    ALTER TABLE dbo.AuthTokens
        ADD RevokedAt DATETIME2(7) NULL;
END
GO

IF COL_LENGTH(N'dbo.AuthTokens', N'RowVersion') IS NULL
BEGIN
    ALTER TABLE dbo.AuthTokens
        ADD RowVersion ROWVERSION NOT NULL;
END
GO

-- DetectedActivities: ConfidenceScore (0..1)
IF COL_LENGTH(N'dbo.DetectedActivities', N'ConfidenceScore') IS NULL
BEGIN
    ALTER TABLE dbo.DetectedActivities
        ADD ConfidenceScore DECIMAL(5,4) NOT NULL
            CONSTRAINT DF_DetectedActivities_ConfidenceScore DEFAULT (1.0000);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_DetectedActivities_ConfidenceScore'
      AND parent_object_id = OBJECT_ID(N'dbo.DetectedActivities')
)
BEGIN
    ALTER TABLE dbo.DetectedActivities
        ADD CONSTRAINT CK_DetectedActivities_ConfidenceScore
            CHECK (ConfidenceScore >= 0.0000 AND ConfidenceScore <= 1.0000);
END
GO

-- MonthlyUtilityBills: BillingYear sanity bound
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_MonthlyUtilityBills_Year'
      AND parent_object_id = OBJECT_ID(N'dbo.MonthlyUtilityBills')
)
BEGIN
    ALTER TABLE dbo.MonthlyUtilityBills
        ADD CONSTRAINT CK_MonthlyUtilityBills_Year
            CHECK (BillingYear >= 2020 AND BillingYear <= 2100);
END
GO

-- -----------------------------------------------------------------------------
-- 2. Unique & Performance Indexes
-- -----------------------------------------------------------------------------

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UQ_AuthTokens_TokenHash'
      AND object_id = OBJECT_ID(N'dbo.AuthTokens')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UQ_AuthTokens_TokenHash
        ON dbo.AuthTokens (TokenHash);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_EmissionFactors_Active_Category_ClassCode_Region'
      AND object_id = OBJECT_ID(N'dbo.EmissionFactors')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_EmissionFactors_Active_Category_ClassCode_Region
        ON dbo.EmissionFactors (Category, ClassCode, Region)
        WHERE IsActive = 1;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_MediaSubmissions_AIStatus_SubmittedAt'
      AND object_id = OBJECT_ID(N'dbo.MediaSubmissions')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_MediaSubmissions_AIStatus_SubmittedAt
        ON dbo.MediaSubmissions (AIStatus, SubmittedAt DESC);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_CarbonCalculations_SubmissionID'
      AND object_id = OBJECT_ID(N'dbo.CarbonCalculations')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_CarbonCalculations_SubmissionID
        ON dbo.CarbonCalculations (SubmissionID)
        WHERE SubmissionID IS NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_CarbonCalculations_FactorID'
      AND object_id = OBJECT_ID(N'dbo.CarbonCalculations')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_CarbonCalculations_FactorID
        ON dbo.CarbonCalculations (FactorID);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_DailyMeterReadings_ReadingDate'
      AND object_id = OBJECT_ID(N'dbo.DailyMeterReadings')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_DailyMeterReadings_ReadingDate
        ON dbo.DailyMeterReadings (ReadingDate DESC);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_MonthlyUtilityBills_Period'
      AND object_id = OBJECT_ID(N'dbo.MonthlyUtilityBills')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_MonthlyUtilityBills_Period
        ON dbo.MonthlyUtilityBills (BillingYear DESC, BillingMonth DESC);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_AuditLogs_CorrelationId'
      AND object_id = OBJECT_ID(N'dbo.AuditLogs')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_AuditLogs_CorrelationId
        ON dbo.AuditLogs (CorrelationId)
        WHERE CorrelationId IS NOT NULL;
END
GO

-- -----------------------------------------------------------------------------
-- 3. Immutability & Soft-Delete Triggers
-- (EF Core configurations MUST declare HasTrigger / UseSqlOutputClause(false))
-- -----------------------------------------------------------------------------

CREATE OR ALTER TRIGGER dbo.TR_AuditLogs_Immutable
ON dbo.AuditLogs
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR(N'AuditLogs is append-only and cannot be modified or deleted.', 16, 1);
    ROLLBACK TRANSACTION;
END
GO

CREATE OR ALTER TRIGGER dbo.TR_CarbonCalculations_Immutable
ON dbo.CarbonCalculations
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR(N'CarbonCalculations is an immutable ledger and cannot be modified or deleted.', 16, 1);
    ROLLBACK TRANSACTION;
END
GO

CREATE OR ALTER TRIGGER dbo.TR_Users_PreventHardDelete
ON dbo.Users
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR(N'Hard deleting Users is prohibited. Use soft-delete by setting DeletedAt and IsActive = 0.', 16, 1);
    ROLLBACK TRANSACTION;
END
GO
