# Accounting Module

Reusable double-entry accounting and XBRL for .NET applications. SQL Server, independent ACC_ tables, and one accounting engine. Fresh implementation with no client data or client-specific source code.

## Status
Phase 1 foundation is implemented and CI-tested: shared core validator, initial SQL schema and small MVC preview. Full Accounting + XBRL specification now documents later phases. Phase 2 and later are not yet implemented. No production financial posting, regulator filing or client integration is enabled.

## Start here
[Complete engineering documentation](docs/README.md): scope, 27 reference sections, full accounting/XBRL extensions, table/column reference, workflows, UI, reports, interfaces, security, coding algorithms, testing, deployment, decisions and phase gates.

```sh
dotnet run --project samples/Accounting.Demo
dotnet run --project tests/Accounting.Core.Tests
```
Initial SQL migration only in a disposable reviewed test database. main is default/stable; development is active work.
