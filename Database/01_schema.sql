-- =============================================================================
-- EcoVision Database Baseline Schema (01_schema.sql)
-- Target: SQL Server ((localdb)\MSSQLLocalDB, Database: EcoVision)
-- Scope: Institutional Scope 2 & 3 emissions, AI camera/gallery submissions,
--        daily meter readings, monthly utility bills, emission factors, auth & audit.
-- Idempotent: Safe to re-run against an existing EcoVision database.
-- =============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Users
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserID               UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Users_UserID DEFAULT (NEWSEQUENTIALID()),
        FullName             NVARCHAR(150)    NOT NULL,
        Email                NVARCHAR(256)    NOT NULL,
        PasswordHash         NVARCHAR(500)    NOT NULL,
        Role                 NVARCHAR(20)     NOT NULL,
        IsEmailVerified      BIT              NOT NULL CONSTRAINT DF_Users_IsEmailVerified DEFAULT (0),
        Weight_kg            DECIMAL(6,2)     NOT NULL,
        Age_Years            INT              NOT NULL,
        City                 NVARCHAR(100)    NULL,
        EulaVersionAccepted  NVARCHAR(20)     NOT NULL,
        EulaAcceptedAt       DATETIME2(7)     NOT NULL,
        CreatedAt            DATETIME2(7)     NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
        DeletedAt            DATETIME2(7)     NULL,

        CONSTRAINT PK_Users         PRIMARY KEY CLUSTERED (UserID),
        CONSTRAINT UQ_Users_Email   UNIQUE NONCLUSTERED (Email),
        CONSTRAINT CK_Users_Role    CHECK (Role = N'Admin' OR Role = N'User'),
        CONSTRAINT CK_Users_Age     CHECK (Age_Years >= 10 AND Age_Years <= 110),
        CONSTRAINT CK_Users_Weight  CHECK (Weight_kg >= 20.00 AND Weight_kg <= 300.00)
    );
END
GO

-- 2. AuthTokens
IF OBJECT_ID(N'dbo.AuthTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuthTokens
    (
        TokenID    BIGINT           IDENTITY(1,1) NOT NULL,
        UserID     UNIQUEIDENTIFIER NOT NULL,
        TokenType  NVARCHAR(30)     NOT NULL,
        TokenHash  NVARCHAR(512)    NOT NULL,
        ExpiresAt  DATETIME2(7)     NOT NULL,
        IsRevoked  BIT              NOT NULL CONSTRAINT DF_AuthTokens_IsRevoked DEFAULT (0),
        CreatedAt  DATETIME2(7)     NOT NULL CONSTRAINT DF_AuthTokens_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_AuthTokens           PRIMARY KEY CLUSTERED (TokenID),
        CONSTRAINT FK_AuthTokens_Users     FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID) ON DELETE CASCADE,
        CONSTRAINT CK_AuthTokens_TokenType CHECK (TokenType = N'PasswordReset' OR TokenType = N'VerifyEmail' OR TokenType = N'Refresh')
    );

    CREATE NONCLUSTERED INDEX IX_AuthTokens_UserID_TokenType
        ON dbo.AuthTokens (UserID, TokenType);
END
GO

-- 3. EmissionFactors
IF OBJECT_ID(N'dbo.EmissionFactors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmissionFactors
    (
        FactorID            INT            IDENTITY(1,1) NOT NULL,
        Category            NVARCHAR(30)   NOT NULL,
        ClassCode           NVARCHAR(100)  NOT NULL,
        Unit                NVARCHAR(50)   NOT NULL,
        FactorValue_kgCO2e  DECIMAL(18,6)  NOT NULL,
        Region              NVARCHAR(100)  NOT NULL CONSTRAINT DF_EmissionFactors_Region DEFAULT (N'Egypt'),
        SourceDocument      NVARCHAR(250)  NULL,
        EffectiveFrom       DATETIME2(7)   NOT NULL,
        IsActive            BIT            NOT NULL CONSTRAINT DF_EmissionFactors_IsActive DEFAULT (1),

        CONSTRAINT PK_EmissionFactors             PRIMARY KEY CLUSTERED (FactorID),
        CONSTRAINT CK_EmissionFactors_Category    CHECK (Category = N'Appliance' OR Category = N'Food' OR Category = N'Activity' OR Category = N'Grid'),
        CONSTRAINT CK_EmissionFactors_FactorValue CHECK (FactorValue_kgCO2e >= 0)
    );

    CREATE NONCLUSTERED INDEX IX_EmissionFactors_Category_ClassCode_Active
        ON dbo.EmissionFactors (Category, ClassCode, IsActive, EffectiveFrom DESC);
END
GO

-- 4. MediaSubmissions
IF OBJECT_ID(N'dbo.MediaSubmissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MediaSubmissions
    (
        SubmissionID     UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_MediaSubmissions_SubmissionID DEFAULT (NEWSEQUENTIALID()),
        UserID           UNIQUEIDENTIFIER NOT NULL,
        ClientRequestId  NVARCHAR(128)    NOT NULL,
        SourceType       NVARCHAR(30)     NOT NULL,
        MediaType        NVARCHAR(20)     NOT NULL,
        AIStatus         NVARCHAR(20)     NOT NULL CONSTRAINT DF_MediaSubmissions_AIStatus DEFAULT (N'Pending'),
        ErrorReason      NVARCHAR(500)    NULL,
        SubmittedAt      DATETIME2(7)     NOT NULL CONSTRAINT DF_MediaSubmissions_SubmittedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_MediaSubmissions                 PRIMARY KEY CLUSTERED (SubmissionID),
        CONSTRAINT UQ_MediaSubmissions_ClientRequestId UNIQUE NONCLUSTERED (ClientRequestId),
        CONSTRAINT FK_MediaSubmissions_Users           FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID) ON DELETE CASCADE,
        CONSTRAINT CK_MediaSubmissions_SourceType      CHECK (SourceType = N'FacilityCam' OR SourceType = N'Gallery' OR SourceType = N'NativeCamera'),
        CONSTRAINT CK_MediaSubmissions_MediaType       CHECK (MediaType = N'Video' OR MediaType = N'Image'),
        CONSTRAINT CK_MediaSubmissions_AIStatus        CHECK (AIStatus = N'Failed' OR AIStatus = N'Success' OR AIStatus = N'Pending')
    );

    CREATE NONCLUSTERED INDEX IX_MediaSubmissions_UserID_SubmittedAt
        ON dbo.MediaSubmissions (UserID, SubmittedAt DESC);
END
GO

-- 5. DetectedActivities
IF OBJECT_ID(N'dbo.DetectedActivities', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DetectedActivities
    (
        DetectionID         BIGINT           IDENTITY(1,1) NOT NULL,
        SubmissionID        UNIQUEIDENTIFIER NOT NULL,
        DetectedClass       NVARCHAR(120)    NOT NULL,
        Category            NVARCHAR(30)     NOT NULL,
        QuantityOrDuration  DECIMAL(18,4)    NOT NULL,
        PortionMultiplier   DECIMAL(6,2)     NOT NULL CONSTRAINT DF_DetectedActivities_PortionMultiplier DEFAULT (1.00),
        AIModelVersion      NVARCHAR(100)    NOT NULL,
        DetectedAt          DATETIME2(7)     NOT NULL CONSTRAINT DF_DetectedActivities_DetectedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_DetectedActivities                  PRIMARY KEY CLUSTERED (DetectionID),
        CONSTRAINT FK_DetectedActivities_MediaSubmissions FOREIGN KEY (SubmissionID) REFERENCES dbo.MediaSubmissions(SubmissionID) ON DELETE CASCADE,
        CONSTRAINT CK_DetectedActivities_Category         CHECK (Category = N'Room' OR Category = N'Food' OR Category = N'Activity'),
        CONSTRAINT CK_DetectedActivities_Quantity         CHECK (QuantityOrDuration >= 0),
        CONSTRAINT CK_DetectedActivities_Portion          CHECK (PortionMultiplier > 0)
    );

    CREATE NONCLUSTERED INDEX IX_DetectedActivities_SubmissionID
        ON dbo.DetectedActivities (SubmissionID);
END
GO

-- 6. CarbonCalculations
IF OBJECT_ID(N'dbo.CarbonCalculations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CarbonCalculations
    (
        CalculationID      BIGINT           IDENTITY(1,1) NOT NULL,
        UserID             UNIQUEIDENTIFIER NULL,
        SubmissionID       UNIQUEIDENTIFIER NULL,
        FactorID           INT              NOT NULL,
        Scope              INT              NOT NULL,
        InputSnapshotJSON  NVARCHAR(MAX)    NOT NULL,
        CO2e_kg            DECIMAL(18,6)    NOT NULL,
        CalculatedAt       DATETIME2(7)     NOT NULL CONSTRAINT DF_CarbonCalculations_CalculatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_CarbonCalculations                   PRIMARY KEY CLUSTERED (CalculationID),
        CONSTRAINT FK_CarbonCalculations_Users             FOREIGN KEY (UserID)       REFERENCES dbo.Users(UserID) ON DELETE SET NULL,
        CONSTRAINT FK_CarbonCalculations_MediaSubmissions  FOREIGN KEY (SubmissionID) REFERENCES dbo.MediaSubmissions(SubmissionID) ON DELETE NO ACTION,
        CONSTRAINT FK_CarbonCalculations_EmissionFactors   FOREIGN KEY (FactorID)     REFERENCES dbo.EmissionFactors(FactorID) ON DELETE NO ACTION,
        CONSTRAINT CK_CarbonCalculations_Scope             CHECK (Scope = 2 OR Scope = 3),
        CONSTRAINT CK_CarbonCalculations_CO2e              CHECK (CO2e_kg >= 0),
        CONSTRAINT CK_CarbonCalculations_InputSnapshotJSON CHECK (ISJSON(InputSnapshotJSON) = 1)
    );

    CREATE NONCLUSTERED INDEX IX_CarbonCalculations_Scope_CalculatedAt
        ON dbo.CarbonCalculations (Scope, CalculatedAt DESC);

    CREATE NONCLUSTERED INDEX IX_CarbonCalculations_UserID_CalculatedAt
        ON dbo.CarbonCalculations (UserID, CalculatedAt DESC);
END
GO

-- 7. DailyMeterReadings
IF OBJECT_ID(N'dbo.DailyMeterReadings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DailyMeterReadings
    (
        ReadingID          INT              IDENTITY(1,1) NOT NULL,
        FacilityZone       NVARCHAR(150)    NOT NULL,
        ReadingDate        DATE             NOT NULL,
        MeterValue_kWh     DECIMAL(18,4)    NOT NULL,
        Delta_kWh          DECIMAL(18,4)    NOT NULL,
        CO2e_kg            DECIMAL(18,6)    NOT NULL,
        RecordedByAdminID  UNIQUEIDENTIFIER NULL,
        CreatedAt          DATETIME2(7)     NOT NULL CONSTRAINT DF_DailyMeterReadings_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_DailyMeterReadings            PRIMARY KEY CLUSTERED (ReadingID),
        CONSTRAINT UQ_DailyMeterReadings_Zone_Date  UNIQUE NONCLUSTERED (FacilityZone, ReadingDate),
        CONSTRAINT FK_DailyMeterReadings_AdminUser  FOREIGN KEY (RecordedByAdminID) REFERENCES dbo.Users(UserID) ON DELETE SET NULL,
        CONSTRAINT CK_DailyMeterReadings_MeterValue CHECK (MeterValue_kWh >= 0),
        CONSTRAINT CK_DailyMeterReadings_Delta      CHECK (Delta_kWh >= 0),
        CONSTRAINT CK_DailyMeterReadings_CO2e       CHECK (CO2e_kg >= 0)
    );
END
GO

-- 8. MonthlyUtilityBills
IF OBJECT_ID(N'dbo.MonthlyUtilityBills', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MonthlyUtilityBills
    (
        BillID            INT              IDENTITY(1,1) NOT NULL,
        FacilityZone      NVARCHAR(150)    NOT NULL,
        BillingYear       INT              NOT NULL,
        BillingMonth      INT              NOT NULL,
        Total_kWh         DECIMAL(18,4)    NOT NULL,
        DailyAvg_kWh      DECIMAL(18,4)    NOT NULL,
        TotalCO2e_kg      DECIMAL(18,6)    NOT NULL,
        ReceiptReference  NVARCHAR(250)    NULL,
        EnteredByAdminID  UNIQUEIDENTIFIER NULL,
        CreatedAt         DATETIME2(7)     NOT NULL CONSTRAINT DF_MonthlyUtilityBills_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_MonthlyUtilityBills              PRIMARY KEY CLUSTERED (BillID),
        CONSTRAINT UQ_MonthlyUtilityBills_Zone_Period  UNIQUE NONCLUSTERED (FacilityZone, BillingYear, BillingMonth),
        CONSTRAINT FK_MonthlyUtilityBills_AdminUser    FOREIGN KEY (EnteredByAdminID) REFERENCES dbo.Users(UserID) ON DELETE SET NULL,
        CONSTRAINT CK_MonthlyUtilityBills_Month        CHECK (BillingMonth >= 1 AND BillingMonth <= 12),
        CONSTRAINT CK_MonthlyUtilityBills_Total_kWh    CHECK (Total_kWh >= 0),
        CONSTRAINT CK_MonthlyUtilityBills_DailyAvg_kWh CHECK (DailyAvg_kWh >= 0),
        CONSTRAINT CK_MonthlyUtilityBills_TotalCO2e    CHECK (TotalCO2e_kg >= 0)
    );
END
GO

-- 9. AuditLogs
IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        AuditID        BIGINT           IDENTITY(1,1) NOT NULL,
        ActorUserID    UNIQUEIDENTIFIER NULL,
        ActionType     NVARCHAR(100)    NOT NULL,
        TargetEntity   NVARCHAR(120)    NOT NULL,
        CorrelationId  NVARCHAR(128)    NULL,
        Outcome        NVARCHAR(20)     NOT NULL,
        IPAddress      NVARCHAR(64)     NULL,
        LoggedAt       DATETIME2(7)     NOT NULL CONSTRAINT DF_AuditLogs_LoggedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_AuditLogs           PRIMARY KEY CLUSTERED (AuditID),
        CONSTRAINT FK_AuditLogs_ActorUser FOREIGN KEY (ActorUserID) REFERENCES dbo.Users(UserID) ON DELETE SET NULL,
        CONSTRAINT CK_AuditLogs_Outcome   CHECK (Outcome = N'Failure' OR Outcome = N'Success')
    );

    CREATE NONCLUSTERED INDEX IX_AuditLogs_ActorUserID_LoggedAt
        ON dbo.AuditLogs (ActorUserID, LoggedAt DESC);

    CREATE NONCLUSTERED INDEX IX_AuditLogs_LoggedAt
        ON dbo.AuditLogs (LoggedAt DESC);
END
GO

-- 10. Seed SRS v2.2 Egypt Baseline EmissionFactors (idempotent)
MERGE dbo.EmissionFactors AS target
USING (VALUES
    (N'Grid',      N'EGYPT_GRID_EEHC',   N'kWh',       CAST(0.447000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 - EEHC Baseline',     CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Food',      N'KOSHARY',           N'meal_base', CAST(0.730000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Food',      N'CHICKEN_AND_RICE',  N'meal_base', CAST(1.930000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Food',      N'BEEF_AND_RICE',     N'meal_base', CAST(5.400000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Activity',  N'SMOKING',           N'cigarette', CAST(0.014000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Activity',  N'WALKING',           N'km',        CAST(0.000000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Activity',  N'RUNNING',           N'km',        CAST(0.000000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Activity',  N'SITTING_DESK_WORK', N'hour',      CAST(0.055000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Activity',  N'SLEEPING_IDLE',     N'hour',      CAST(0.020000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Appliance', N'SPLIT_AC',          N'hour',      CAST(0.670000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 - 1.5 kW * 0.447',    CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Appliance', N'DESKTOP_PC',        N'hour',      CAST(0.110000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 - 0.25 kW * 0.447',   CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT)),
    (N'Appliance', N'LIGHTING_BANK',     N'hour',      CAST(0.090000 AS DECIMAL(18,6)), N'Egypt', N'SRS v2.2 Section 3',           CAST('2026-11-13T00:00:00' AS DATETIME2(7)), CAST(1 AS BIT))
) AS src (Category, ClassCode, Unit, FactorValue_kgCO2e, Region, SourceDocument, EffectiveFrom, IsActive)
ON target.Category = src.Category
   AND target.ClassCode = src.ClassCode
   AND target.Region = src.Region
   AND target.IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Category, ClassCode, Unit, FactorValue_kgCO2e, Region, SourceDocument, EffectiveFrom, IsActive)
    VALUES (src.Category, src.ClassCode, src.Unit, src.FactorValue_kgCO2e, src.Region, src.SourceDocument, src.EffectiveFrom, src.IsActive);
GO
