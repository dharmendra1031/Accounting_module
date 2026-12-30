# Business logic and simplicity audit — 30 December 2026

Audited development commit 02af8b7 (16 specification files + tested Phase 1 foundation). This is a design/source audit, not a live accounting or XBRL acceptance test. Current CI PASS; only Phase 1 is implemented. No client repository or production database touched.

## Blocking decisions and corrections

| ID / gate | Verified gap or contradiction | Required simple correction / acceptance |
|---|---|---|
| G01 Before Phase 4 | One C# posting service and SQL-procedure hosts both described without one persistence authority. Could recreate posting rules in every project. | One canonical SQL Server posting transaction/procedure called by shared .NET wrapper and procedure-based host, no separate implementations. C# validates presentation input, SQL enforces write invariants. All host integrations supply only mapped, persisted actual amounts and source event identity; one fault-injection test rolls back source and GL. |
| G02 Before Phase 2 | Company/legal entity versus store/branch scope must be explicit. Header BranchId alone does not balance transfers between branches. | Legal company owns chart/FY/base currency, branch is location. If same legal entity transfer, company inventory total unchanged; only when separate branch financial books required post linked balanced legs through interbranch clearing. Cross-legal-entity transfer is not same operation. No unnecessary journals for ordinary warehouse movement. |
| G03 Before Phase 5 | Reference ledgers have one customer/supplier leaf, docs also use AR/AP control ledger wording ambiguously. A duplicate summary journal to control would double receivable. | Choose one approach: per-party leaf under AR/AP group (reference-like). Parent group totals are computed, never post same amount to parent. Separate advances liability/asset per approved policy, reconcile allocations and no second cash. Test customer's 100 sale gives exactly 100 receivable. |
| G04 Before Phase 4–5 | Generic opening balance workflow not defined completely. Customer opening and total trial balance import can double count. | One opening import/manual voucher at controlled cutoff; choose detail OR control opening, not both; party/stock details reconcile GL. Verify opening balances explicitly at go-live. Full import or opening balance not both. |
| G05 Before Phase 4/10 | Book opening formula simply prior-to-start; opening dated on start incorrectly appears as period movement; closing journal may zero reported P&L or double count current profit. | Define opening vouchers at selected start as opening, not movement; treat ordinary postings and reversals by actual date. Operational P&L excludes year-end transfer closing entries; balance sheet after close distinguishes transferred retained earnings vs unclosed current result. Test 100 opening on 1 Jan, 20 receipt, closing 120; close-year P&L unchanged. |
| G06 Before Phase 4/7 | Unique journal number scoped by CompanyId+VoucherNo yet sequence resets per year/type. SourceEventKey wording not enough to distinguish multiple recognition events/branch legs. | Include distinct financial year and voucher type in displayed VoucherNo, e.g. JV-FY2027-000001; stable numeric Id separate. Canonical event key includes recognition purpose and necessary branch/leg, not mutable revision. Same event+hash returns same ID; modified payload conflicts; one source may have distinct authorized recognition events. |
| G07 Before Phase 5/7 | ACC_CreditInvoice.InvoiceId / supplier links refer host id; two locations may issue same local number or source integer id. | Module internal invoice ID plus stable company/branch/source document reference; use existing InvoiceId where globally unique, else map without duplicating source invoice. Never identify by display invoice number alone. Unique composite source key and FK same company. |
| G08 Before Phase 7 | VAT/GST/withholding/tax and fees are named but exact host-derived direction and recognition per event still unspecified; partial GRN, price variance, negative stock/cost and return settlement require policy. | Do not build another tax/inventory engine. Host supplies original net, explicit discounts, applicable tax split, eligible input tax and signed cost. Map approved accounts and block posting when essential tax/cost mapping missing. Classify payment reversal separately from return; clearing settlement net fees not revenue. Add exact tests per enabled host policy. |
| G09 Before posting | Foundation schema has one-sided line, cross-company FK and reversal uniqueness, but no actual posted journal immutability, period or balance enforcement boundary. It only smoke-tests schema. | Lock down direct write access and use one controlled posting transaction with open period/balance/status/source checks; protect posted records at DB write boundary. Draft optimistic concurrency. Audit rollback, double post and direct invalid write rejection. |
| G10 Before migration | 001 checks table count and four columns; a different legacy schema could collide. | One small schema-version record/table or host migration mechanism, exact predecessor version/signature; refuse partial/unknown legacy schema, never drop. Test upgrade and rollback. No migration generator/framework beyond needed. |
| G11 Before Phase 11 | XBRL mapping allows both COA and financial statement line mapping; same underlying revenue could be counted twice. | Preferred source is approved statement-line snapshot; account mapping only for approved supporting disclosure schedule or explicit one-source rule. One canonical fact per aspect set; duplicate/ambiguous mappings blocked. |
| G12 Before Phase 11–13 | No selected licensed processor or verified applicable regulator package yet; documented 30 XBRL reports are not proof of acceptance. | Use licensed standards-conformant processor and generic synthetic fixture first; verify required taxonomy, rights, form, deadlines, accepted sample and submission route before regulator-specific enablement. No unofficial API or live filing. |

## Additional compatibility/quality findings
- Core validator and SQL LineNumber constraint hard-cap 40. This is reference manual form behavior, but large opening/import or many source lines may exceed it. Keep manual-entry limit if desired; aggregate by account/dimensions or provide separately tested larger posting/import path before imposing arbitrary hard financial limit. Do not split a journal into unbalanced fragments.
- Core Elite canonical inventory voucher types include OpeningStock and StockDamage. Current foundation CHECK uses Damage/StockAdjustment and does not accept OpeningStock. Align canonical names deliberately in migration before Phase 7. Do not invent separate variants for same business event.
- RateToKwd is country-specific and must not silently stand for INR. Keep verified naming except documented semantic portability change (RateToBase with currency). No duplicate writable rates.
- ACC_Audit.EntityId is int while future XBRL and high-volume IDs may be bigint. Widen without changing column name before those records use it.
- Current .NET CI builds .NET 8 only; neutral netstandard2.0 core compiled, but .NET 9/10 and real MVC5 compatibility and package restore/publish remain unverified. Test before claiming universal installation.

## Remove unnecessary complexity

| Area | Simplify |
|---|---|
| UI | A Core Razor Class Library is not MVC5 compatible. To truly avoid writing screens twice, use one small framework-neutral HTML/vanilla JS/CSS module UI (host layout mount) plus thin Core/MVC5 routes invoking exactly the same service methods. Alternatively explicitly accept legacy UI adapters. Decide now before building 27 full screens. No React or separate site by default. |
| Vouchers | One shared header/line editor + voucher-type field rules; six menus if client wants, NOT six engines, six tables or six redundant confirmation screens. Default direct Save/Post & Print for permitted ordinary workflow; drafts/history available. |
| Reports | 58 are catalogue entries, not 58 independent menus/controllers or mandatory RDLC templates. Reuse report grid, typed data/query services, and fixed report templates by family; distinct statutory templates only when required. Summary/Details toggle, auto-load dates. |
| Roles/masters | Reuse host company/customer/supplier/login roles; account-specific grants mapped to host role IDs. No duplicate customer master, login, employee role system or separate Accounts database by default. Advanced account flags auto-filled by type; show only applicable fields. |
| Optional extensions | Bank reconciliation, asset register, budgets, FX and XBRL are real business functionality but not required to run ordinary cash/credit POS accounts. Feature enablement later, no upfront setup hurdle. No queued jobs/cache/distributed service until measurement requires. |
| XBRL | Taxonomy ZIP + hash and only useful concept index; don't store a full duplicate parsed relationship graph if conformant processor already reads it. Same filing data source, mapping/fact editor and reusable validation views. No custom XML validator masquerading as conformance, no invented regulator workflow. Independent approval applies to final filings; routine vouchers do not need the same approval chain. |

## Recommendation
Fix G01–G07 decisions in the docs before detailed coding; other gates before their respective feature phases. Start Phase 2 small with trusted host company registration, fiscal year/periods and settings. No new accounting-specific customer master, POS, inventory, login, or production installation. New underlying tables only when required for an actual financial invariant or regulatory evidence. This is not a release sign-off.

## Design resolution log — v1.1
All identified architecture/logic contradictions now have explicit design decisions in canonical docs. The audit above remains historical evidence, not additional requirements overriding the revised documents.

| Gap | Decision recorded in | Implementation gate |
|---|---|---|
| G01 | WORKFLOWS, INTEGRATION, CODING, SECURITY | Phase 4/7 single SQL procedure and real rollback verification |
| G02 | WORKFLOWS, DATABASE, CODING | Phase 2 legal company mapping; Phase 7 branch transfer tests |
| G03 | WORKFLOWS, DATABASE, CODING | Phase 5/8 one-party leaf and separate advances |
| G04 | WORKFLOWS, CODING, REPORTS | Phase 4/5 approved cutover and reconciliation |
| G05 | REPORTS, CODING, WORKFLOWS | Phase 6/10 opening and close fixtures |
| G06 | WORKFLOWS, DATABASE, INTEGRATION, CODING | Phase 4/7 unique year/type number and canonical purpose/leg keys |
| G07 | DATABASE, INTEGRATION, TESTING | Phase 5 source-ID uniqueness |
| G08 | WORKFLOWS, DECISIONS | approved source tax/cost/GRNI policy per host before enabling |
| G09 | DATABASE, SECURITY, CODING | real posting DB write boundary before any financial posting |
| G10 | DATABASE, DEPLOYMENT, ROADMAP | Phase 2 exact migration version contract |
| G11 | XBRL, CODING, TESTING | Phase 11/12 statement-first mapping, duplicate fact prevention |
| G12 | XBRL, DECISIONS | external licensing, actual official taxonomy and regulator fixture required; no fabricated acceptance |

Other findings: 40-line cap, canonical voucher codes, RateToBase, bigint EntityId, cross-framework compatibility all assigned in DATABASE/CODING/TESTING. Premium simple UI, shared UI and report families, feature-gated optional extensions, no duplicated account/host masters, no unnecessary approvals: UI-UX, INTEGRATION, REPORTS, SECURITY. No Phase 2+ code changed in this documentation revision. Implementation and external policy/license approval remain separate gates.
