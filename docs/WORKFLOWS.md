# 03 — Accounting engine and posting rules

These debit/credit examples are proposed default business rules, not statutory or finance advice. Actual sources, tax, valuation and recognition must be configured and approved before auto-posting is enabled.

## Invariants and workflow
1. Draft (editable) → Post (locked) → optional linked reversal. Save & Post is allowed for authorized ordinary vouchers; Save Draft is optional. No mandatory request/approval workflow for ordinary entries unless company policy selects it.
2. One journal header and 2–40 nonzero one-sided lines, valid active posting ledgers, same company, open date/period. No group lines. Base totals equal exactly at the configured precision. Server computes all values from persisted business data.
3. Use same source connection/transaction for recognition and stock/payment changes. Unique canonical event key across host transport retries; same hash returns exact existing result, differing payload conflicts. Reversal once, opposite original lines in a currently open permitted period; retain original and historical references.
4. Number assigned once under company/year/type transactional sequence; preview is not reservation. Branch can be part of display numbering where agreed. Numeric identity separate from displayed document number.
5. Reports only posted journal lines. Reversal included on its actual date. Audit actor, before/after setup, source, date and reversal link. No physical delete of posted documents.
6. Direct control-account journals are limited to approved opening/adjustment services with matching party allocation. Credit sales/receipts and physical stock events use same GL and linked subledger. No duplicate cash-day entry.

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
| Stock transfer within company | Branch/in-transit inventory if needed | Source inventory | total company inventory unchanged; no sale |
| Damage / shortage | Loss expense | Inventory | actual signed cost |
| Opening stock | Inventory | Approved opening offset | cutoff reconciled once |
| Positive stock adjustment | Inventory | Approved adjustment offset | no fake sale |
| Free battery replacement | Warranty/replacement expense C | Inventory C | defective custody not sellable, no refund |
| Paid battery replacement | Cash/card or AR extra | Replacement revenue extra | cost entry separate; tax per policy; original sale untouched |
| Old battery cash buy | Scrap inventory at approved acquisition value | Cash | source recorded once |
| Old battery exchange | Scrap value + actual tender / AR | Sales and tax as applicable | approved trade-in treatment; no artificial discount or duplicate expense |
| Scrap disposal sale | Cash/AR | Scrap proceeds; separate profit/cost entry | Dr scrap cost, Cr scrap inventory when sold |
| Opening AR/AP | AR or approved offset | approved offset or AP | parties and cutoff reconciled; no artificial cash |
| Asset acquisition/disposal | Asset / cash or loss | Payable/cash / asset, accumulated depreciation per policy | asset movement reconciles to GL |
| Depreciation | Depreciation expense | Accumulated depreciation | schedule, no duplicated run |
| FX settlement/revaluation | Receivable/payable/bank / loss as applicable | offset/gain | approved rate, original currency and explicit differences |
| Accrual/prepayment/closing | mapped ledger | mapped offset | reversals/carry-forward and retained earnings controlled |

## Example synthetic acceptance fixture
One cash sale 10.000 KWD, signed cost 6.000. Journal DR cash 10, CR revenue 10, DR COGS 6, CR stock 6; total 16 each, gross profit 4. Retry returns original journal. Failed accounting transaction rolls back the host sale. Returning 1 sale with original value/cost reverses relevant amounts, not unrelated receipts; return date is distinct.

Credit invoice 100.00, receipt 30.00, advance 20.00 received earlier then allocated 20.00, credit note 10.00: outstanding 40.00. Receipt/advance each creates cash only once. At a prior cutoff before allocation, due differs; report separately shows unapplied advance.

## Pre-close
Reconcile AR/AP controls, Cash/Bank, stock value, unbilled receipts, unresolved allocations, accrued/prepaid, FX, assets, suspense, and missing cost. All posted totals equal; pending drafts either resolved or explicitly held. Freeze statement version, line mapping, dates, source hash. Reopen creates a new reporting version and invalidates affected validation/filing review; never rewrites submitted evidence.
