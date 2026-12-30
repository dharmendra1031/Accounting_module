# 10 — Build, migration, package and operations

## Repository workflow
main is default/stable. development is active work. Each feature phase has a small commit, tests, notes and review; publish release only after agreed gate; no direct changes to client repositories. New docs can be amended and versioned when evidence changes.

## Build/run
```sh
dotnet build samples/Accounting.Demo/Accounting.Demo.csproj -c Release
dotnet run --project tests/Accounting.Core.Tests/Accounting.Core.Tests.csproj -c Release
dotnet run --project samples/Accounting.Demo
```
Initial repo CI tests SQL Server in disposable container and exercises MVC preview. Later CI adds real UI + SQL operations, .NET 8/9/10 matrix, Windows legacy test host, PDF rendering and XBRL fixtures. Use compatible, patched dependencies and supported runtime; explicitly pin versions, audit vulnerabilities and licence. Do not run migration from request flow or against live database automatically.

## Packaging
One versioned set of packages (Core, SQL Server, MVC, optional XBRL and legacy adapter); do not package sample app or credentials. `dotnet pack` Release after all compatibility checks. Host uses pinned packages via approved NuGet source; includes MVC assets and module DLL in normal `dotnet publish`/IIS deployment. Legacy MVC 5 installs a thin host adapter serving the same UI bundle and shared engine; no separate duplicated screens. No new server/port/account. Host config has existing connection and server-supplied authenticated scope. Keep public source free of client or proprietary taxonomy files. Package licence/distribution and any third-party validator licence reviewed before release.

## Migration
1. Verify current schema, backups/restore and ownership. Do not overwrite old ACC_ tables. Map existing company/branch identifiers, customer/supplier IDs, accounts, opening balances and configured currency.
2. Apply versioned migration (ACC_SchemaVersion/exact predecessor contract) to copied test database first; verify constraints and exact base totals; migrate data only once with source key.
3. Configure posting accounts and enable at explicit cutoff; either audited opening balances or complete verified historical import (never both for same balances).
4. Test a real sample transaction for each enabled source and reversal with rollback and idempotent retry. Verify trial balance, outstanding, stock valuation and clearing.
5. With explicit deployment authorization and backup, install to approved server. Retain old release and backup; rollback app only if schema backward compatible, otherwise reviewed recovery; never destructive schema reset.
6. Monitor exceptions and reconciliation; keep posting disabled if any failed mapping. Never send regulator filing automatically.

No live source/database changes are allowed during this module build. Spare Parts remains untouched until separate approved pilot. Main remains unchanged until release is approved.

### Schema version 3
In a reviewed disposable database or authorized backed-up target, apply database scripts in ascending order: 001_AccountingFoundation.sql, 002_AccountingSetup.sql, 003_SetupConcurrency.sql. Re-running the ordered set is supported; never apply only a later script to an unknown database. 003 preserves existing rows and adds three RowVersion columns; use module binaries matching version 3. Runtime rejects an incompatible schema rather than writing. Future upgrades must keep verified predecessor stamps and skip already-applied migration scripts. Stop the application during migration.
