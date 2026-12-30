# Integration and packaging

Core has no MVC, EF or host SQL dependency and targets netstandard2.0 for reuse. The Razor Class Library is ASP.NET Core net8.0. It can be included in host publish once tested on each target. The demo references it directly; NuGet release is a later phase.

Host provides its existing authenticated user identity, company/branch selection, permissions, locale, base currency, and named SQL connection. Same database, separate ACC_ tables. Do not add a second login, second website, or separate production database by default. For MVC 5 / .NET Framework 4.8, the engine is reusable, but MVC 5 views/controllers require a compatible integration layer, not a Core Razor library.

Posting contract: application passes original source ID/type, company/branch context and actual amounts, using the same SQL transaction as source save. Persist a unique source link, return the existing journal on a valid retry, reject conflicting retry, reverse linked original exactly once. Never call accounting after the operational transaction has committed. Configure source mapping and opening balance reconciliation before enabling.

The package is versioned once; each host pins a tested version, runs reviewed additive migration where necessary, and publishes its own application normally. No automatic deployment or migration.
