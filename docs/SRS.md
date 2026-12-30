# 01 — Scope and functional requirements

## Goal
A reusable accounting module distributed as versioned .NET libraries plus fixed report assets, with SQL Server schema installed into each host database. A standalone sample application exists only to develop and test the module. One portable HTML/vanilla JavaScript/CSS UI bundle serves Core MVC and MVC 5 through thin host routes and a mount in the existing layout. The same .NET service and canonical SQL posting routine serve both; JSON contracts may also be used by Flutter where enabled.

## Baseline: complete reference behavior
- S01 Company profile, existing host company/branch linkage, fiscal year, periodic date ranges, monthly generation, locks and settings.
- S02 Chart of Accounts: group/ledger tree, numeric suggested codes, names English/Arabic, account type, normal balance, control ledger, cash/bank classification, tax attribute, active status.
- S03 Currency master, dated exchange rates, configurable base currency/decimal precision; cost centre master. Foreign-currency transaction and allocation rules explicitly implemented later; rate storage alone is not FX accounting.
- S04 Journal vouchers: opening, adjustment, accrual, prepayment, depreciation, closing and regular journal. Receipt, payment, contra, debit note, credit note share header/lines and one posting engine. History, draft editing, post, linked reversal, references, print.
- S05 Customer master linking through host; opening debit/credit balance, invoices, credit limit/terms, partial receipts, advances, receipt and debit/credit note allocation, statements, due list, ageing.
- S06 General ledger, cash/bank books, trial balance, audit, permissions, sales and inventory auto-posting mapping.
- S07 Supplier ledger link, purchase bills, opening, payments, advances, allocation, returns/credits, ageing; maintain AP to GL reconciliation. These complete AP beyond minimal reference mapping.
- S08 Financial reports: balance sheet, profit/loss, cash flow, equity movements, notes and reconciliation. Financial year close and carry-forward; reopen only by explicit authorized action with dependent report/filing invalidation.
- S09 Optional complete-accounting work areas: cash/bank reconciliation, expense posting, fixed asset register/depreciation, budgets vs actual, FX settlement/revaluation, cost-centre reporting. Enabled only when host business or accounting policy needs them; no duplicate operational masters.
- S10 XBRL: jurisdiction and obligation applicability, taxonomy/version import, mapping, contexts/units/facts, disclosure capture, validation, approved frozen financial statement, exact package review/approval, generation/export and filing status archive. Generic XBRL works with licensed selected taxonomy rather than hardcoded country. Country/regulator packs are separate configuration. Kuwait CMA/iFSAH adapter is priority when applicable; manual export-first, no fabricated regulator API.

## Ownership
| Domain | System of record |
|---|---|
| Login, company/branch users, roles, customers/suppliers, products | Host where present; standalone demo uses synthetic records |
| POS invoice, purchase, stock movement, returns and payment | Host operation; immutable source ID linked to journal |
| Account hierarchy, journals, allocations and accounting controls | Accounts module |
| Operational quantity/cost | Authoritative host stock/costing service; never invent cost |
| Financial statements and approved snapshots | Accounts module from posted GL and approved mapping |
| Taxonomy, mapping, facts, validation/package, filing evidence | XBRL module inside same product |
| Statutory submission and acknowledgement | Authorized regulator process, not ordinary day-to-day POS |

Quotation/order/draft does not post by default. No reimplementation of inventory, sales, purchase, ERP, payroll or customer login in Accounts. Host features not present may be disabled or use manual accounting vouchers. Reports depending on absent sources explicitly indicate unavailable rather than zero.

## Success criteria
- An independent module can be installed once into multiple hosts and updated by version.
- Every posted journal is balanced, date-valid, restricted to an open period at posting, scoped and immutable. One journal per defined recognition purpose/leg, with a stable unique source key. A transfer may have linked balanced branch legs only when branch-level books require them. Concurrent/retried operations never double post.
- Existing operational flows retain their normal Save/Print experience. The host's code has only a small integration hook per economic event.
- Financial statements reconcile to GL; related party, bank, stock and supplier balances reconcile where enabled.
- Every enabled XBRL output passes applicable conformance and rule validation, binds approved financial data and exact bytes, and displays filing state accurately. Generic validation is not a claim of statutory acceptance.
- All applicable features have field, workflow, permissions, database and test coverage before their phase is declared complete.
