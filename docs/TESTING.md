# 09 — Coding QA and acceptance catalogue

All Phase 1 tests already passed on development. Every later phase creates runnable cases below before merging; no "done" from titles alone.

| IDs | Required executable coverage |
|---|---|
| T01–T05 | Core compile .NET targets; balance lines exact; one positive side; precision INR/KWD; 2–40 manual-entry lines (Phase 1), later large balanced host/opening path; overflow boundaries |
| T06–T10 | Fresh and repeated SQL migration, existing schema refuses mismatch, FK scope, constraints, rollback on failed creation |
| T11–T15 | Company/branch identity idempotent, unauthorized view/write denied, concurrent FY overlap denied, invalid date rejected, name edit preserves periods |
| T16–T20 | Partial month and leap-day generation correct, >24 months manual only, overlap/outside year blocked, lock/reopen audit/reason, closed period blocks posting |
| T21–T25 | COA duplicate code, parent type/cycle, group cannot post, active/deactivate dependencies, branch scope; account codes stable |
| T26–T30 | Currency precision and positive dated rate, duplicate rate, cost centre inactive, correct rounding, no silent FX conversion |
| T31–T36 | All voucher types, draft edit/concurrency, number preview vs actual, balanced posting, permission denial, once-only reversal, history immutable |
| T37–T42 | Customer link/opening once, credit due/limit, partial receipt, advance allocation, debit/credit note allocation, allocation reversal |
| T43–T48 | Supplier opening/bill/payment/advance/return/credit; overdue AP; paid return refund/credit; AP reconciles |
| T49–T54 | Cash sale, split/credit, sales return, GRN+invoice, purchase return, damage/transfer/BR/old battery; exact source costs and tax mapping |
| T55–T60 | Same token same event retry, differing payload conflict, rollback host+GL, concurrent source event, branch isolation, in-flight correction |
| T61–T66 | Ledger opening/running balance, TB equality, AR/AP ageing as-of, Cash/Bank clearing settlement, P&L/Balance Sheet, cash flow/equity reconciliation |
| T67–T71 | Expense/asset depreciation, bank reconciliation, budget null denominator, FX differences, period close/reopen/snapshot invalidation |
| T72–T77 | Taxonomy version/hash/entry point/concepts, safe import, scoped mapping, context instant/duration, currency units/dimensions, duplicate/invalid facts |
| T78–T83 | XBRL calculation errors and blocking validation, nil vs zero, diagnostic rendering, stale input invalidated, exact candidate hash, independent approver |
| T84–T89 | Exact export, wrong hash denied, manual receipt/acknowledged vs accepted, unknown outcome, rejection new version, archive security |
| T90–T94 | Browser all forms Tab/Enter/Arrow/Escape, required/optional visibility, error in form, responsive/RTL, same POS style/no extra steps |
| T95–T99 | Fixed prints with real rendered PDF/long names/multi-page headers, summary/details exact totals, export access, NuGet pack and restore, host .NET matrix |
| T100–T102 | Real SQL backup/upgrade rehearsal, integration smoke in isolated Spare Parts test clone after explicit approval, legacy MVC 5 integration and publish |

Synthetic financial fixture in REPORTS.md and WORKFLOWS.md must assert exact amounts, not just HTTP 200. Add concurrency tests (two ordinary posts, two allocations same receipt), missing cost/invalid account, stale rowversion, permission revocation, branch 1 vs 2 independent. Include fixed report data and inspect actual PDF. XBRL validation uses conformant processor and authorized applicable fixtures; do not claim regulator acceptance in CI from generic XML.

Performance baseline plan: 10k, 100k and 1m seeded journal lines as host scale requires; paged ledgers and date range indexes by CompanyId/posted/date; measure p50/p95 and memory rather than invent speed. Target ordinary forms responsive within agreed local/LAN threshold; long export bounded/cancelable. Optimize queries first; new cache or job mechanism only after evidence.

## Gap closure regression fixtures (additional acceptance)
- Source host SQL routine and .NET flow call exactly same posting routine; forced GL failure rolls back host save. No side-effect after commit.
- Company vs branch: ordinary transfer leaves company GL unchanged; where separate branch books needed, linked balanced clearing legs reconcile company total. Different legal entities rejected by internal transfer routine.
- Customer 100 sale posts 100 receivable once, not 200 from summary/leaf. Unapplied 20 advance is separate liability; allocation shifts once. Same for supplier asset and AP.
- One cutover opening batch, stock/party detail reconciles to GL; repeated import blocked. Jan 1 opening 100, Jan 2 receipt 20 => opening 100, movement 20, closing 120. After year-end retained earnings transfer P&L remains consistent and equity not doubled.
- Voucher number uniqueness across same type with new fiscal year; preview no reserve. Same local invoice number in separate branches maps distinct source IDs. Same canonical event/purpose/leg retry returns one journal; separate authorized recognition purposes distinct.
- Manual 40-row editor and large balanced opening import not artificially blocked. Preserve canonical source types. Mismatched/partial legacy schema refused by module version handshake, not only name count.
- XBRL statement and account inputs cannot double-tag same economic fact; taxonomy processor validation remains authoritative. Approve exact package; changed inputs invalidate. No live regulator acceptance claim.
- Core and MVC5 host render identical shared UI bundle; validate no duplicate client-side code, accessible contrast, same fonts/heights/hover, native keyboard, single-option autofill; ordinary voucher save/post and print in one step. Compare summary/detail exact totals and same fixed templates.

### Phase 2 second-audit regression scope
Disposable SQL Server: legacy namespace collision (host table preserved), wrong filtered unique index, wrong FK target, wrong CHECK expression, ordered 1→2→3 upgrade including preserved existing row, repeated migration, tampered predecessor and future version rejection. Service: independent chart grant, trusted business date, stale edit/lock/settings rejection, unused period edit/remove, locked/used/cross-company/unauthorized correction denial, period audit date range. Browser: actual custom period save/edit/remove, monthly regeneration, valid anti-forgery stale edit and missing lock state, retained form fields on rejected save, HTML/non-JSON response rejection, desktop/mobile/Arabic/read-only UI capture. Verify CI job outcomes instead of counting planned tests as passes.

Verify a posted or locked month does not prevent an unused month in the same financial year from being corrected; the used month is preserved.
