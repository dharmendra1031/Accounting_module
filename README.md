# Accounting Module

Reusable double-entry accounting and XBRL for .NET applications. SQL Server, independent ACC_ tables, one accounting engine and a shared UI. Fresh implementation with no client data or client-specific source code.

## Current scope
Phase 1 foundation: common validator, nine baseline tables and MVC preview. Phase 2 adds company and branch registration, accounting settings, financial years/periods and lock/reopen using a shared portable setup UI. Version 3 adds safe unused-period correction and prevents stale edits. No real voucher posting, client integration or XBRL filing is enabled. See CI for current test status.

Open `AccountingModule.sln` in Visual Studio, or build the solution with `dotnet build AccountingModule.sln`.

## Run the test demo
Install database/001_AccountingFoundation.sql, database/002_AccountingSetup.sql and database/003_SetupConcurrency.sql in that order in a **disposable** SQL Server database named AccountingDemo. Configure a test connection through environment variables, never commit credentials:
```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:AccountingDemoSql = '<test connection string with Database=AccountingDemo>'
dotnet run --project samples/Accounting.Demo
```
Open /Accounts/Setup from localhost. With no connection, the demo only displays the foundation preview. Actual client hosts supply their existing authenticated context and connection; the demo is not a production login. main is default/stable, development active.

[Complete engineering documentation](docs/README.md).
