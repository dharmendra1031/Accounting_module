# 14 — Developer implementation contract

Use this alongside the SRS, table dictionary, workflows and traceability. All planned methods share the same implementation for both MVC hosts and optional JSON wrappers.

## Repository and code layout
src/Accounting.Core/{Models,Validation,Services} for neutral rules; src/Accounting.SqlServer/{Setup,Masters,Vouchers,Parties,Reports} for repository operation per functional area as needed; src/Accounting.Mvc/{Controllers,Views,wwwroot} for thin host routes/mount and common framework-neutral UI assets (legacy MVC5 serves same bundle); optional Accounting.Xbrl/{Taxonomy,Mapping,Facts,Validation,Filing}. Database scripts 001 onward, fixed report definitions and typed data contracts; tests by feature. Only create folders/projects as used. No generic repository wrapper just to wrap SQL, no copy-pasted controller per host, no custom auth infrastructure. Use plain DI, typed parameterized SQL, small methods, narrow interfaces at boundaries. Avoid runtime-generated report schema.

## Phase 2 implementation
Trusted host supplies company ID and role. RegisterCompany(externalKey,names,baseCurrency,precision) idempotent; same key cannot silently change historical currency. Map Branch using unique company/external key. No UI-posted tenant scope. Read company setup and existing periods. SaveFinancialYear validates both dates and start<=end; lock company row, select overlapping year with StartDate<=newEnd AND EndDate>=newStart excluding edited ID, reject conflict. Dates can't change after existing periods. CreatePeriod requires full containment in selected year and no overlap. GenerateMonthlyPeriods only if no existing dates overlap; month-end clipped to year end, partial month retained; stop at max 24 months. Lock/reopen company-scoped, reason and audit. Save settings with same fields as reference. Atomic changes and audit. End date on each range inclusive. Test two concurrent year writes and existing date edits.

## Phase 3 implementation
Root account group types Asset, Liability, Equity, Revenue, Expense; group/leaf and parent same type; disallow self or descendant parent. Stable code unique per company; suggest next numeric root/child code, server rechecks uniqueness on save. Parent/active rules checked within transaction; group cannot post, cash/bank only asset leaves, control only ledger. Deactivation must not strand active dependencies or pending draft/auto mapping. Currency exact three-letter code, precision 0–4; rate positive and unique company/currency/rate date. Cost centre code unique; historical ledger reference not physically removed.

## Phase 4 transaction pseudocode
```
principal = trusted host scope
authorize(principal, action)
invoke single canonical SQL Server posting routine inside serializable or joined host transaction
check active company, authorized branch, matching date in open period
canonicalize input and validate line account IDs/status/type, debit xor credit
compare exact rounded base totals; reject mismatch
check request token/canonical source event + purpose + necessary leg key against persisted hash
  same payload and completed → return existing ID
  different payload → conflict
if draft edit: compare expected rowversion, reject if posted
reserve next voucher number under company/year/type sequence lock; include unique fiscal year key + voucher type in number
insert/update draft header and all lines
when posting: verify persisted set again, mark posted, write source claim and audit
commit ONLY if local owner; external caller commits once with host
on failure: rollback all local changes; propagate failure to host
```
Save Draft does not affect GL; edit only while not posted. Posting checks open period again, not just draft date validation. Reversal reads original posted lines, flips debit/credit with new permitted date and linked original, idempotent; never change original. Unique index on ReversesId. Numbering rollback tested; pre-preview never consumes number. Avoid rounding via double and client trust. Receipt requires cash/bank debit; payment cash/bank credit; contra exactly distinct cash/bank movement; notes require proper party/control and reference; no arbitrary control ledger via ordinary journal.

## Phase 5 and 8 allocation algorithm
Resolve invoice and receipt/payment/note journal same company and party, posted and eligible. Lock both deterministic order (invoice then source, stable keys). Available = original source amount minus active allocations as of event date; Due = original invoice minus active allocated/credit reductions plus approved debit adjustments. Reject amount<=0, precision mismatch, amount>available or due; one idempotent RequestToken; insert allocation with exact date and audit. Receipt and payment already produced cash/bank entry; allocation only shifts liability/asset or recorded subledger as policy requires. Never post cash twice. Reversal independent linked correction, as-of reports include only active dated events at requested cutoff; do not delete allocation rows. Opening validated once via balanced cutover batch, no fake invoice; per-party posting leaf under AR/AP calculated group, never duplicate control summary. If a party has no host master, standalone create only if mode explicitly permits.

## Phase 6 and 10 report algorithm
Always filter posted journals to authorized company/branch and as-of date; opening = sum prior to from plus designated Opening dated exactly at from; regular period movement = sum(debit-credit in inclusive range excluding those opening entries); closing = opening+movement. Separate natural sign presentation after canonical debit-credit calculation. Group tree roll-up only once, no parent duplication. TB includes zero-balance lines only if user chooses. Statement mapping maps each posting account to one applicable presentation line with effective dates; unresolved account blocks approved statements. Compare prior approved period version, not today's edited mapping. P&L uses revenue/expense movement excluding designated year-close transfer and its linked reversal; balance sheet includes current result only until transferred to retained earnings, no double count; cash flow and changes equity need approved classification. Freeze consistent source cutoff + exact totals and mappings to immutable snapshot; prior-approved files immutable even after reopen. AR/AP outstanding and ageing as-of must reconcile separate advances to respective control accounts. Sorting/pagination stable; aggregate query not page totals.

## Phase 7 host event contract
Implement source posting only after voucher service stable. Use exactly one authoritative recognition event for the given economic change; SQL stored procedure based host calls shared posting routine inside its transaction. For direct SQL procedures, verify they do not commit independently before GL write. For host managed EF transactions, pass existing DbConnection/DbTransaction. Source ID and canonical payload hash, not mutable edit version. Read persisted tender, tax, signed cost and party, never recalculate using current master price. Reversal/correction mapped to original ledger source; repeated source check protected by unique DB key and transactional lock. Source/GL rollback integration test deliberately fails accounting after operational write.

## Phase 9 extensions
Bank matching: immutable imported statement hash/line reference, same bank account, split matched amounts <= remaining amounts, reversible match, reconciliation statement difference zero. Asset depreciation: deterministic period schedule, no double journal per asset/period, disposal closes carrying amount and gains/loss. Budgets: approved version, period/account/dimension amount, actual derived posted GL, no fake 0% division. FX: original amount/currency + approved rate/date + rounded base amount recorded, settlement and revaluation differences linked; rate rules signed before code.

## Phase 11–13 XBRL coding
Use conformant processor with licensed fixtures. Import archives with entry-point/package/version/hash, resource resolver confined to trusted paths. Map source IDs/QNames through versioned rules, deterministic canonical context and unit keys, typed facts and validation result hashes. Validate mandatory conditional, date/type/unit/dimension/calculation and regulator business rules. Compute InputHash over snapshot, mapping, taxonomy, rules, disclosures and validator version. Store exact generated package bytes and PackageHash. Approver compares both hashes with validated current version, marks approved only once authorized independent review. Export verifies hash then returns stored bytes; no regeneration. Status update requires source evidence; unknown outcome prevents retry. Add explicit tests for each change invalidating approval, denied export and prior archive preservation.

## Shared errors
Use stable error codes ACCOUNT_SCOPE, ACCOUNT_PERMISSION, YEAR_OVERLAP, PERIOD_RANGE, PERIOD_LOCKED, ACCOUNT_INVALID, ENTRY_UNBALANCED, PRECISION_INVALID, DUPLICATE_SOURCE, STALE_DRAFT, ALLOCATION_EXCEEDS_DUE, ALLOCATION_EXCEEDS_AVAILABLE, MAPPING_INCOMPLETE, XBRL_VALIDATION_FAILED, XBRL_STALE_HASH. Display clear human message in form; do not leak SQL detail. Other internal failures rollback, log correlation ID, show generic error. State transition and validation are server-side, never only UI.

## Completion rule
No phase "complete" without source build, actual SQL operations, user-entry UI test, negative-case and reconciliation fixtures. Document schema/column changes and source contract. Main unchanged until explicit release; no client integration until separate approval.

### Pre-code corrections enforced
One posting authority in SQL, service maps/validates and calls it. Source claim distinguishes recognition purpose/branch leg. For ordinary warehouse transfer no financial entry when same ledger/value; if necessary, paired balanced branch-clearing journals. One opening batch, not detail plus summary. Preserve canonical OpeningStock/StockDamage voucher codes. Before posting migrate 40-row hard limit for system/import entries; manual form may remain compact. Add ACC_SchemaVersion and exact predecessor check before upgrade. Widen Audit.EntityId before bigint records. Use RateToBase explicitly; no second writable exchange-rate column. XBRL uses approved statement snapshot as primary mapping source; supporting account sources cannot duplicate same fact.

### Setup correction and concurrency
Use `Can(permission)` for exact grants and `CanSetup(permission)` for setup routes and writes. A chart-only user need not see setup. Trusted host supplies BusinessDate in its business timezone. Read includes opaque version strings; edit year/period, remove period, lock and settings save require the current version. Missing/stale version fails; no silent retry or overwrite. Only admin may edit/remove an unlocked target period with no linked journal (including draft). Other month's activity/lock does not restrict this period. Date containment and no overlap remain mandatory. Audit old/new dates and names. Shared UI request rejects non-JSON, redirects and invalid success payloads; direct inline errors, no extra screens. Migration 003 adds RowVersion columns to FY, Period and CompanySettings.
