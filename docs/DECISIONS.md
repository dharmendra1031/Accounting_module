# 12 — Decisions, prerequisites and non-negotiables

## Confirmed design
- Universal reusable module, same code across hosts; simple in-process MVC approach. Independent public repository with main default and development active; no private client code or records.
- All accounting/XBRL table names use ACC_ prefix. Preserve the verified reference column names; only change semantics when portability or correctness demands it, document before migration.
- Same host database, existing login and roles; no secondary production server; no duplicate customer/supplier/product/invoice/stock records.
- Core Elite reference includes 27 sections; scope now extends to complete accounting and XBRL. Spare Parts remains untouched until approval. Step-by-step work, documents before further phases.
- Single shared double-entry posting mechanism, exact decimal arithmetic, valid period, transaction, idempotency and immutable history. No automatic fake balance or provisional regulatory claim.

## Must resolve before affected phase
| Gate | Owner / required evidence | Affects |
|---|---|---|
| D01 Host company/branch scope and external-key mapping, chart/currency precision, fiscal dates | User/host admin, approved company setup | 2–3 |
| D02 Accounting recognition, tax/discount, tender clearing, negative stock actual cost, GRNI and returns, opening offsets | Finance/host owner; sample signed entries | 4–8 auto-post |
| D03 Currency/FX policy and RateToKwd vs RateToBase compatibility; rate source, rounding, base FX | Finance; actual multi-currency fixture | 3/9 |
| D04 Party advance, allocation, credit and opening policies, historical cutover | Finance; reconciled AR/AP cases | 5/8 |
| D05 Bank reconciliation, asset policy, budgets, cost centre; enable only relevant features | Finance; approved rules | 9 |
| D06 Statement mapping, closing, cash-flow and equity classification, reporting basis/comparatives; no consolidation assumption | Finance; balanced statement fixture | 10 |
| D07 XBRL jurisdiction/entity applicability, form/taxonomy/effective date, filing/attachments, authorized user | Compliance/official source | 11–13 |
| D08 Taxonomy and validator licensing, supported conformance suite; official accepted example | Product/legal/technical owner | 11–13 |
| D09 Exact candidate independent reviewer and submission channel, evidence retention | Compliance; documented authorization | 13 |
| D10 Package licence/source, tested host compatibility, test DB approval, production backup and rollout | User/host owner | 15 |

Unknowns are blockers for the specific policy-dependent feature, not permission to invent rules. Generic setup/ordinary vouchers can progress once their own scope is approved. Rule changes revise docs, tests and affected code together. No public release of private source, real invoices or taxpayer records.

## Design decisions resolved by gap audit
- One authoritative SQL posting routine shared by .NET services and legacy procedure hosts. No duplicate finance engine. Cross-host integration is thin mappings and same transaction.
- Company = legal entity; branch = location; ordinary transfers no GL if same carrying account/value; separate branch books use linked clearing legs only when required.
- Per-party AR/AP leaf and computed group totals, separate advance account/party linkage; no summary co-post. One balanced opening cutover batch or verified history import, not both.
- Unique display number includes fiscal year/start key and voucher type; one source claim per recognition purpose/leg. Internal numeric invoice identity plus scoped source reference, not human invoice number.
- Opening at date-from is reported as opening; management P&L excludes designated closing transfers and linked close reversals; after closing do not include current result twice.
- Same portable lightweight UI bundle across Core MVC/MVC5, one shared form family and report workspace. Premium simple with autofill as UI-UX.md.
- Schema names ACC_, retain columns; RateToBase documented portable exception; canonical OpeningStock/StockDamage source types; tested migration version and DB integrity prior to posting.
- XBRL primary mapping from approved statement snapshot, distinct account-backed disclosures only; taxonomy package authoritative, no duplicate parser/store without real need.

D02–D10 policy/regulatory/compatibility gates still apply. These are design resolutions, not yet implemented fixes or regulator certification. Phase-specific data/policy evidence must be supplied before enabling the corresponding feature in a real host.
