# 11 — End-to-end roadmap and implementation gates

Phase 1 foundation verified on development. Documentation is finalized for engineering before Phase 2. No phase is considered complete until code, SQL, real UI/reports as applicable, and executable tests pass.

| Phase | Feature delivery | Gate |
|---|---|---|
| 1 | Shared core, MVC preview, SQL foundation, initial docs | build + validation + SQL smoke PASS |
| 2 | Trusted company linkage, module schema-version guard, fiscal years/periods, lock, settings, shared portable UI shell | T11–20, trusted host scope |
| 3 | Chart of Accounts, currencies/rates, cost centre master | T21–30 |
| 4 | One canonical SQL posting routine; journal, receipt, payment, contra, notes; fiscal/type number, balanced large openings, draft/post/reverse | T31–36, real SQL posting |
| 5 | Customer linkage, opening/credit invoices, advance receipts/allocation, credit controls | T37–42 |
| 6 | General ledger, cash/bank book, AR reports, TB, audit | T61–66 applicable subset |
| 7 | Role permissions, sales/inventory/transfer posting mapping and same-transaction contract | T49–60, permission tests |
| 8 | Supplier AP, payments/advances/notes and allocation | T43–48 |
| 9 | Optional bank reconciliation, expense/asset/depreciation, budget/cost-centre and FX | T67–71, finance policies |
| 10 | Complete financial statements, notes, close/carry-forward/snapshots | reconciled exact financial fixtures and independent review |
| 11 | XBRL profiles, obligations/calendar, licensed taxonomy versions, statement-first mapping | licence, conformance processor, rule source gates |
| 12 | Context/unit/fact preparation, disclosures and validation | T72–83, diagnostic only until validated |
| 13 | Candidate package review/approval, exact export, filing archive/resubmission, applicable Kuwait packs | T84–89, authorized official fixture/adapter; no live filing |
| 14 | Full accounting/XBRL reports, fixed bilingual prints, accessibility/UI, performance | all applicable 58 report contracts checked, T90–94 |
| 15 | Pack/version/host wiring, .NET 8/9/10 and legacy MVC5 compatibility, isolated host pilots | T95–102; explicit integration approval |

Dependencies: GL correctness before financial statements, approved statements before filing-ready facts, licensed taxonomy and applicable rule packs before validation/export. Plain generic accounting and optional regulated module can ship separately by version; never wait for regulator scope to fix ordinary books. No needless new architecture between phases. Existing client code unchanged until a separately authorized integration.
