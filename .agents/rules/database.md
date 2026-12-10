# EcoVision Database & EF Core Engineering Standards

These rules are permanent engineering standards for `D:\EcoVision\BackEnd` targeting SQL Server (`(localdb)\MSSQLLocalDB`, database `EcoVision`) with ASP.NET Core, EF Core, and Clean Architecture (`API`, `BLL`, `DAL`, `Models`).

## 1. Data Types & Precision
- Always use `DECIMAL(18,4)` (never `FLOAT` or `REAL`) for carbon emissions, energy readings, utility quantities, and emission factors.
- Always use `DATETIME2` for timestamps.

## 2. Schema Integrity & Database Objects
- Preserve all `CHECK` constraints, foreign keys, indexes, and triggers (including `Users`, `CarbonCalculations`, and audit/immutability rules).
- Never run destructive DDL or DML (`DROP TABLE`, `TRUNCATE`, `DELETE` without a `WHERE` clause) without explicit user approval.

## 3. EF Core Trigger Compatibility
- Configure `.UseSqlOutputClause(false)` / `HasTrigger(...)` in EF Core entity configurations on every table that has SQL Server triggers so `SaveChangesAsync` never fails due to SQL Server `OUTPUT` clause restrictions.

## 4. Clean Architecture & DAL/BLL Separation
- Keep `EcoVision.DAL` and `EcoVision.BLL` strictly separated.
- Place all entity mappings in dedicated `IEntityTypeConfiguration<T>` classes under `EcoVision.DAL/Configurations`.
- Keep `SaveChangesAsync` centralized in `UnitOfWork` (never call `SaveChangesAsync` directly inside individual repositories or controllers).
- Use `AsNoTracking()` along with explicit `.Select()` or `.Include()` projections for read queries to prevent N+1 queries and unnecessary change-tracking overhead.
- Never put raw SQL or direct `DbContext` calls in API controllers.

## 5. Branch & Domain Alignment
- Stay strictly aligned with the current branch's active `DbContext` and `UnitOfWork` types.
- Never mix legacy `Student`/`Admin` types with `User`/`AuthToken` types in the same build.
