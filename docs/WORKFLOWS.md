# 03 — Accounting engine and posting rules

These debit/credit examples are proposed default business rules, not statutory or finance advice. Actual sources, tax, valuation and recognition must be configured and approved before auto-posting is enabled.

## Invariants and workflow
1. Draft (editable) → Post (locked) → optional linked reversal. Save & Post is allowed for authorized ordinary vouchers; Save Draft is optional. No mandatory request/approval workflow for ordinary entries unless company policy selects it.
2. One journal header and at least two nonzero one-sided lines, valid active posting ledgers, same company, open date/period. No group lines. Base totals equal exactly at the configured precision. Manual editor can retain the reference practical 40-row bound; do not hard-limit system/opening postings to 40. Aggregate equivalent account/dimension lines and support tested larger balanced imports (within SQL smallint line numbering). The Phase 1 hard CHECK and validator cap will be adjusted before Phase 4. Server computes values from persisted data.
3. One authoritative SQL Server posting transaction/routine owns financial writes, called by the same .NET service or a procedure-based host. Join the source connection/transaction for recognition and stock/payment changes; no second engine. Unique canonical key is company + economic event identity + recognition purpose + necessary leg/branch, independent of transport/revision. Same payload hash returns existing result; differing payload conflicts. One linked reversal flips original lines in current permitted open period. Control direct data writes and do not bypass balance/period/status checks.
4. Number assigned once under company/year/type transactional sequence; preview is not reservation. Display number includes unique fiscal year key and voucher type, e.g. JV-FY20270401-000001, so the existing unique CompanyId + VoucherNo cannot collide at year reset. No separate branch sequence unless explicitly required. Numeric Id remains independent.
5. Reports only posted journal lines. Reversal included on its actual date. Audit actor, before/after setup, source, date and reversal link. No physical delete of posted documents.
6. Follow the reference per-party leaf approach: each mapped customer/supplier has one posting ledger under AR/AP group. The group is a calculated roll-up, never a second posting; no duplicate control-account balance. Advances use a designated customer-advance liability / supplier-advance asset plus party-linked source/allocation details, separately reconciled; do not treat them as invoice payment until applied. Direct control postings allowed only through controlled opening/adjustment that preserves reconciliation. No duplicate cash-day entry.

## Event matrix (amount symbols: net N, tax T, total G=N+T, cost C)
| Event | Debit | Credit | Control |
|---|---|---|---|
| Cash sale | Cash G | Revenue N + output tax T if applicable | Actual tender retained; change excluded |
| KNET/card/UPI sale | Clearing G | Revenue N + applicable tax T | Settlement Dr Bank, Dr fee expense if netted; Cr Clearing, never second revenue |
| Split tender sale | Cash/card/other amounts + AR remainder | Revenue + tax | tender+due=G |
| Credit sale | AR G | Revenue + tax | due/party/invoice linked |
| Issue valued sold goods | Cost of sales C | Stock C | signed actual host cost; issue once |
| Customer receipt allocated | Cash/Bank | AR | not revenue again |
| Unallocated customer advance | Cash/Bank | Customer advance liability | apply Dr advance, Cr AR; no second cash |
| Customer advance refund | Customer advance liability | Cash/Bank | linked remaining amount |
| Sales return / refund | Sales returns / output tax reduction as permitted | AR decrease or actual tender refund | only returned quantity/value; no duplicate refund |
| Sellable return stock | Inventory original cost | Cost of sales | if non-sellable, use approved damage/custody policy |
| Purchase received, bill same time | Inventory/Expense N + eligible input tax T | AP G or actual paid account | one stock value, no second invoice posting |
| Goods receipt before bill | Inventory C | GRNI C | only if policy uses interim valuation |
| Supplier bill after GRN | GRNI + variance/eligible tax | AP | invoice clears receipt accrual, no second stock |
| Supplier payment | AP | Cash/Bank | allocated against bill, not expense again |
| Supplier advance | Supplier advance asset | Cash/Bank | apply Dr AP, Cr advance; refund Dr Bank, Cr advance |
| Purchase return | AP reduction or supplier receivable/refund | Inventory/cost reversal + eligible tax reversal | original source, paid/credit handling |
| Expense | Expense + eligible input tax | Cash/Bank/AP | expense date/source id |
| Internal cash transfer | Destination cash/bank | Source cash/bank | no revenue or expense |
| Stock transfer within company | Branch/in-transit inventory only if tracked in branch financial books | Source inventory | ordinary warehouse/location movement creates no GL if carrying value/account unchanged; separate branch books use paired balanced interbranch-clearing legs with unique purpose/leg; company total unchanged, no sale |
| Damage / shortage | Loss expense | Inventory | actual signed cost |
| Opening stock | Inventory | Approved opening offset | cutoff reconciled once |
| Positive stock adjustment | Inventory | Approved adjustment offset | no fake sale |
| Free battery replacement | Warranty/replacement expense C | Inventory C | defective custody not sellable, no refund |
| Paid battery replacement | Cash/card or AR extra | Replacement revenue extra | cost entry separate; tax per policy; original sale untouched |
| Old battery cash buy | Scrap inventory at approved acquisition value | Cash | source recorded once |
| Old battery exchange | Scrap value + actual tender / AR | Sales and tax as applicable | approved trade-in treatment; no artificial discount or duplicate expense |
| Scrap disposal sale | Cash/AR | Scrap proceeds; separate profit/cost entry | Dr scrap cost, Cr scrap inventory when sold |
| Opening AR/AP | mapped party leaf or approved opening offset | approved offset or mapped supplier/party leaf | one reconciled opening batch; no duplicate summary control posting or artificial cash; see opening rule below |
| Asset acquisition/disposal | Asset / cash or loss | Payable/cash / asset, accumulated depreciation per policy | asset movement reconciles to GL |
| Depreciation | Depreciation expense | Accumulated depreciation | schedule, no duplicated run |
| FX settlement/revaluation | Receivable/payable/bank / loss as applicable | offset/gain | approved rate, original currency and explicit differences |
| Accrual/prepayment/closing | mapped ledger | mapped offset | reversals/carry-forward and retained earnings controlled |

## Example synthetic acceptance fixture
One cash sale 10.000 KWD, signed cost 6.000. Journal DR cash 10, CR revenue 10, DR COGS 6, CR stock 6; total 16 each, gross profit 4. Retry returns original journal. Failed accounting transaction rolls back the host sale. Returning 1 sale with original value/cost reverses relevant amounts, not unrelated receipts; return date is distinct.

Credit invoice 100.00, receipt 30.00, advance 20.00 received earlier then allocated 20.00, credit note 10.00: outstanding 40.00. Receipt/advance each creates cash only once. At a prior cutoff before allocation, due differs; report separately shows unapplied advance.

## Pre-close
Reconcile AR/AP controls, Cash/Bank, stock value, unbilled receipts, unresolved allocations, accrued/prepaid, FX, assets, suspense, and missing cost. All posted totals equal; pending drafts either resolved or explicitly held. Freeze statement version, line mapping, dates, source hash. Reopen creates a new reporting version and invalidates affected validation/filing review; never rewrites submitted evidence.

## Opening, cutoff and legal entity
Legal company owns chart, currency and fiscal calendar. Branch is a location, not a separate legal company merely because its store number differs. Inter-company movement is a distinct transaction with approved balancing and recognition, never an internal transfer assumption.

For first integration, choose a single cutover: complete verified historic import OR an approved balanced opening batch. Opening inventory and party details feed the same journal lines, not an additional GL posting on top of total trial balance opening. Reconcile sum of party opens to AR/AP group, signed stock to inventory, cash/bank to statements. Record an import reference/cutoff, use balanced journals, prevent duplicate opening and later backdated ordinary postings from silently changing cutoff. A continuous ledger does not need a duplicate opening journal every new fiscal year: balances carry forward through reporting and explicit closing transfers. Opening dated exactly at period start counts as opening, not current movement; after-go-live corrections use linked adjusting entries.

For year close, retain actual original income/expense movements and exclude designated close-transfer journals (and their linked reversals) from management P&L. In balance sheet, current-year unclosed result is included only until closing has transferred it to retained earnings; never count both.
