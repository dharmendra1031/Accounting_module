# Accounting Module

Reusable double-entry accounting for ASP.NET Core and legacy .NET applications. SQL Server, independent `ACC_` tables, and one accounting engine. This repository uses newly written code, not client application files.

## Status
Phase 1 foundation: shared models and debit/credit validation, initial SQL schema and a small MVC demo. No real financial posting or client-system integration is enabled yet.

## Run
```sh
dotnet run --project samples/Accounting.Demo
dotnet run --project tests/Accounting.Core.Tests
```

Install the initial SQL script only in a new disposable test database. It does not modify host application tables, and is not a production migration.

- [Roadmap](docs/ROADMAP.md)
- [Feature parity checklist](docs/FEATURES.md)
- [Database reference](docs/DATABASE.md)
- [Integration and packaging](docs/INTEGRATION.md)
- [Test and release checklist](docs/TESTING.md)
