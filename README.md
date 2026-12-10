# EcoVision BackEnd

ASP.NET Core Web API backend for **EcoVision** (institutional Scope 2 & 3 carbon accounting, AI camera/gallery activity estimation, daily meter readings, monthly utility bills, emission factors, and unified auth/audit) built with Clean Architecture (`EcoVision.API`, `EcoVision.BLL`, `EcoVision.DAL`, `EcoVision.Models`, `EcoVision.BLL.Tests`) on **.NET 10** and **SQL Server**.

---

## Prerequisites

- **.NET 10 SDK** (`net10.0`)
- **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`) with `sqlcmd` CLI

---

## 1. Database Setup (`(localdb)\MSSQLLocalDB`)

The default connection string in `EcoVision.API/appsettings.json` targets LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=EcoVision;Trusted_Connection=True;TrustServerCertificate=True;
```

1. Ensure the `EcoVision` database exists:
   ```powershell
   sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID(N'EcoVision') IS NULL CREATE DATABASE EcoVision;"
   ```

2. Run the versioned, idempotent SQL scripts in order (pass `-I` to enable `QUOTED_IDENTIFIER` for filtered indexes):
   ```powershell
   sqlcmd -I -b -S "(localdb)\MSSQLLocalDB" -d EcoVision -E -i Database/01_schema.sql
   sqlcmd -I -b -S "(localdb)\MSSQLLocalDB" -d EcoVision -E -i Database/02_hardening.sql
   ```

3. Verify the 9 tables, 12 seeded SRS v2.2 `EmissionFactors` rows, and 3 hardening triggers:
   ```powershell
   sqlcmd -I -S "(localdb)\MSSQLLocalDB" -d EcoVision -E -W -Q "SELECT COUNT(*) AS TableCount FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' AND TABLE_NAME <> 'sysdiagrams'; SELECT COUNT(*) AS EmissionFactorCount FROM dbo.EmissionFactors; SELECT OBJECT_NAME(parent_id) AS TableName, name AS TriggerName, is_disabled FROM sys.triggers WHERE parent_id > 0 ORDER BY TableName;"
   ```
   Expected result:
   - `9` tables (`AuditLogs`, `AuthTokens`, `CarbonCalculations`, `DailyMeterReadings`, `DetectedActivities`, `EmissionFactors`, `MediaSubmissions`, `MonthlyUtilityBills`, `Users`)
   - `12` `EmissionFactors` rows
   - `3` enabled triggers (`TR_AuditLogs_Immutable`, `TR_CarbonCalculations_Immutable`, `TR_Users_PreventHardDelete`)

---

## 2. Configure Local Secrets (`dotnet user-secrets`)

Tracked `appsettings.json` intentionally contains empty secret fields (`""`). In Development, configure secrets locally using `dotnet user-secrets` (`UserSecretsId` is already configured in `EcoVision.API/EcoVision.API.csproj`):

```powershell
dotnet user-secrets set "Jwt:Key" "EcoVision_Dev_Jwt_Signing_Key_ChangeMe_9f8e7d6c5b4a" --project EcoVision.API
dotnet user-secrets set "InternalApiKey" "EcoVision_Dev_Internal_Api_Key_ChangeMe" --project EcoVision.API
dotnet user-secrets set "AiApiSettings:ApiKey" "EcoVision_Dev_Ai_Api_Key_ChangeMe" --project EcoVision.API
```

> **Note:** `Jwt:Key` must be at least 32 characters and must **not** start with `replace-` or `YOUR_` (startup fails fast on missing or placeholder keys). Outside Development, `InternalApiKey` and `AiApiSettings:ApiKey` are also validated at startup.

Optional — seed an initial Admin account on startup:
```powershell
dotnet user-secrets set "SeedAdmin:Name" "EcoVision Admin" --project EcoVision.API
dotnet user-secrets set "SeedAdmin:Email" "admin@ecovision.local" --project EcoVision.API
dotnet user-secrets set "SeedAdmin:Password" "StrongAdminPass123!" --project EcoVision.API
```

---

## 3. Build, Test & Run

```powershell
dotnet restore EcoVision.sln
dotnet build EcoVision.sln
dotnet test EcoVision.sln --no-build
```

Run the API locally (Swagger UI is enabled in Development at `https://localhost:7027/swagger`):

```powershell
dotnet run --project EcoVision.API --launch-profile https
```

---

## 4. Quick Auth Smoke Tests (`curl`)

With `EcoVision.API` running on `https://localhost:7027` (or use Swagger UI at `https://localhost:7027/swagger`):

1. **Register a user:**
   ```powershell
   curl.exe -k -i -X POST "https://localhost:7027/api/student/auth/register" `
     -H "Content-Type: application/json" `
     -d '{\"name\":\"Ahmed Hassan\",\"email\":\"ahmed.hassan@example.com\",\"password\":\"Strong123\",\"confirmPassword\":\"Strong123\"}'
   ```
2. **Login and copy `accessToken`:**
   ```powershell
   curl.exe -k -s -X POST "https://localhost:7027/api/student/auth/login" `
     -H "Content-Type: application/json" `
     -d '{\"email\":\"ahmed.hassan@example.com\",\"password\":\"Strong123\"}'
   ```
3. **Verify JWT & role check (`/ping`):**
   ```powershell
   curl.exe -k -i -X GET "https://localhost:7027/api/student/auth/ping" `
     -H "Authorization: Bearer <ACCESS_TOKEN>"
   ```
4. **Forgot password (reset link logged in Development via `LoggingEmailSender`):**
   ```powershell
   curl.exe -k -i -X POST "https://localhost:7027/api/student/auth/forgot-password" `
     -H "Content-Type: application/json" `
     -d '{\"email\":\"ahmed.hassan@example.com\"}'
   ```
