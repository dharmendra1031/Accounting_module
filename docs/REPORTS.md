# 05 — Report contracts and reconciliation

Common contract: company/branch authorization, date/from/to or as-of cutoff, fiscal year, configured base currency and precision, stable posted-journal ordering (date, id, line), prior-period comparatives where relevant. Summary and Details share same data/query; no search button. Draft/approved snapshot clearly distinguished. Filters apply before grouping. PDF/CSV/Excel obey permissions and exact totals. Drill to source; no values fabricated from missing mappings. Management reports are not automatically statutory statements.

## Accounting reports (28)
| ID | Name | Source / formula / acceptance |
|---|---|---|
| ACC-001 | Chart of Accounts | Account tree, parent/status, code/name/type; hierarchy has no cycle; no ledger duplication |
| ACC-002 | General Ledger | posted opening=sum(D-C before start) plus designated Opening vouchers dated at start; period Dr/Cr excludes those openings; running/closing = opening + movement |
| ACC-003 | Trial Balance | group each ledger closing direction; debit/credit movements equal; opening and closing totals balance |
| ACC-004 | Balance Sheet | posted closing accounts, approved statement mapping; assets=liabilities+equity, include current unclosed result once (not again after transfer to retained earnings); prior snapshot compare |
| ACC-005 | Profit & Loss | revenue minus direct cost/expenses from period posted lines excluding designated closing transfers/linked reversals; gross and net profit reconcile to adjusted mapped TB; no zeroing at year close |
| ACC-006 | Cash Flow | posted cash-equivalent movements classified operating/investing/financing, eliminate internal cash transfers, include approved FX bridge; opening+net movement=closing |
| ACC-007 | Changes in Equity | opening equity + profit/distributions/contributions/other approved movements = closing equity |
| ACC-008 | Notes | approved disclosure schedules and mappings; amounts tie to snapshot lines and supporting evidence |
| ACC-009 | AR Ageing | invoice due as of cutoff, subtract valid dated allocations/notes; bucket by due date, unpaid total reconciles AR |
| ACC-010 | AP Ageing | analogous supplier invoices/allocations, separate unapplied advances; reconcile AP |
| ACC-011 | Customer Statement | opening + invoice/note/receipt movement, allocations not duplicated; balance reconciles party GL |
| ACC-012 | Supplier Statement | opening + bill/note/payment movement; supplier GL reconciliation |
| ACC-013 | Sales Register | host posted sales source, invoice/date/line/tax/net/gross; linked returns separately; tender counted once/document |
| ACC-014 | Purchase Register | host posted bill source/supplier/date/tax/value; GRN not double-counted; reconcile AP and posting |
| ACC-015 | Cash Book | posted cash ledgers, opening/running/closing; actual cash amount after change |
| ACC-016 | Bank Book | bank ledger, clearing and bank settlement distinction; opening/running/closing |
| ACC-017 | Bank Reconciliation | statement opening/closing, matched/unmatched, timing items; match amounts and remaining difference |
| ACC-018 | Expense Analysis | approved expense account grouping + dimensions; summed posted expenses reconcile to GL |
| ACC-019 | Stock Valuation | host signed valuation as-of cost/qty by unit and warehouse, unknown costs marked; reconcile known carrying value to GL, never invent |
| ACC-020 | Stock Movement | opening + receipts/issues/transfers/returns/damage = closing quantities per UOM; host authoritative |
| ACC-021 | Fixed Asset Register | asset movements/acquisition/disposal, cost minus accumulated depreciation and impairment = net book value |
| ACC-022 | Depreciation | approved method/life/date, schedule and posted amount; movement ties asset ledger |
| ACC-023 | Budget vs Actual | approved budget version minus actual by ledger/dimension/period; percent null when budget zero |
| ACC-024 | FX Gain/Loss | original money and rates, realized/unrealized entries; sums tie designated GL accounts |
| ACC-025 | Voucher Register | number/type/date/narration/debit/credit/status, posted vs draft explicit, reversal references |
| ACC-026 | Financial Ratios | approved definitions and denominators; zero denominator = not applicable; underlying FS snapshot |
| ACC-027 | Profitability by Branch/Cost Centre | mapped income/cost/expenses by posted dimension; unassigned separate, company totals reconcile |
| ACC-028 | Closing Checklist | exact blockers and reconciliations by period, lock state, evidence and responsible user |

Baseline operational AR due list, advances, credit invoices, audit and voucher history are separate views of these sources, not additional posting. AP/stock/budget reports only enabled when authoritative source exists. Comparative consolidated statements require approved consolidation/elimination rules, not simple branch totals.

## XBRL reports (30)
| ID | Name | Source / acceptance |
|---|---|---|
| XBRL-001 | Filing Calendar | applicable obligations, due date, urgency/state separate |
| XBRL-002 | Regulatory Entity Profile | identifier/scheme, jurisdiction/category and active obligations |
| XBRL-003 | Taxonomy Version Register | imported version/entry point/hash/effective range/license |
| XBRL-004 | COA Mapping | source account mapping/version/sign/unit/dimensions; unresolved flag |
| XBRL-005 | Statement Mapping | each frozen statement line to concept and source lineage |
| XBRL-006 | Unmapped Concepts/Accounts | mandatory unresolved/ambiguous/inactive mapping, not zero |
| XBRL-007 | Fact Register | concept/aspects, value/nil, precision, reference, hash |
| XBRL-008 | Context/Unit Validation | valid identity/period type/unit/dimensions, affected fact |
| XBRL-009 | Validation Errors | blocking rule/version, affected facts and correction |
| XBRL-010 | Warnings/Exceptions | reason, owner, acknowledged only when allowed |
| XBRL-011 | Calculation Consistency | taxonomy relationships, weights, compatible contexts, expected/actual/difference |
| XBRL-012 | Generation Register | draft/candidate/final file/version/hash/date, validation input hash |
| XBRL-013 | Filing Summary | count by actual status, missing facts, validation/package version |
| XBRL-014 | Disclosure Checklist | mandatory/conditional fields and evidence, completion status |
| XBRL-015 | Financial Position | approved tagged balance sheet values/comparatives reconcile to frozen line IDs |
| XBRL-016 | Profit/Loss | tagged period income/expenses tie to approved statement |
| XBRL-017 | Cash Flow | tagged classified movement facts tie approved cash flow |
| XBRL-018 | Changes in Equity | tagged component movements reconcile rollforward |
| XBRL-019 | Notes/Policies | approved narrative/tabular disclosures completeness |
| XBRL-020 | Related Parties | approved relationship, transaction/balance facts, data permission |
| XBRL-021 | Capital Adequacy | regulator-specific approved form/formula only for applicable entity |
| XBRL-022 | Exchange Disclosures | applicable form/events/evidence/status, not invented triggers |
| XBRL-023 | General Assembly Pack | applicable meeting/forms/attachments/evidence per verified rules |
| XBRL-024 | Auditor Sign-off | reviewer, decision, exact package/input hash, outstanding comments |
| XBRL-025 | Submission Receipt | external reference, portal timestamp/evidence/status |
| XBRL-026 | Rejected/Resubmission | rejection reason, previous/new version link |
| XBRL-027 | Filing Audit Trail | immutable chronology and actor of data/review/exports |
| XBRL-028 | Comparative Consistency | mapping-compatible current/prior facts and explained differences |
| XBRL-029 | Human-readable Rendering | render exact fact/context/notes version; source and hash shown |
| XBRL-030 | Compliance Dashboard | due/overdue by applicable obligation, status separate; accepted only with evidence |

## Numeric release fixture
Seed opening bank 100, stock 60, equity 160. Cash sale 10/cost 6, payment expense 2, credit sale 20/cost 8, receipt 5. Closing cash 113, AR 15, stock 46, equity including net result 174. Total assets 174; P&L revenue 30, COGS 14, expense 2, profit 14. Trial balance totals equal; cash flow operating net 13 (classification policy assumed). All report values are synthetic. Add paid and credit returns, advances, branch mix, late allocations, fiscal rollover and reversal cases before releasing reports. Statutory and regulator-specific formulas remain blocked until approved source-form definitions.

### Reuse and opening/closing fixture
58 titles are report contracts, not 58 screens/controllers or mandatory individual RDLCs. One report workspace and typed datasets per compatible report family; fixed document-specific formats only where required (vouchers and statutory reports), never runtime-generated report schema.

Test opening 100 on Jan 1, regular receipt 20, closing 120: opening must show 100, movement 20. Report P&L before and after year-end retained earnings transfer is identical for operational period; balance sheet equals before/after and retained earnings/current profit not duplicated. Test interbranch transfer with two linked legs and unchanged company total.
