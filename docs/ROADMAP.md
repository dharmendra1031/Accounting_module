# Implementation roadmap

Each phase is independently reviewable and has passing tests before the next starts. Keep the established `ACC_` table names and business column names. Document unavoidable changes for a host-neutral design.

| Phase | Delivery | Exit criteria |
|---|---|---|
| 1 | Shared core, MVC library, demo, first database schema, docs | Compile and validate balanced vouchers; create schema twice in disposable SQL database |
| 2 | Company, branch, financial years, periods, period locking, accounting settings | No overlapping dates; authorization and scope checks |
| 3 | Chart of Accounts, Account Create/Edit, currency and exchange rates, cost centres | Valid hierarchy, active ledger checks, currency precision, no unsafe deletion |
| 4 | Journal, Receipt, Payment, Contra, Debit Note, Credit Note | Auto numbering, draft/post/reverse, balanced atomic writes and history |
| 5 | Customer master/link, customer opening, credit sales, advance receipts, receipt/note allocation | No duplicate payment, correct due balances, reversals and credit control |
| 6 | General Ledger, Cash Book, Bank Book, Customer Statement, Outstanding, Ageing, Trial Balance | Posted-only reports; opening + movement = closing; reconcile subledgers |
| 7 | Role permissions, audit, sales/inventory posting setup | Host-context authentication, atomic idempotent source posting, reversal tests |
| 8 | Review supplier accounting, GL-based P&L/Balance Sheet; close gaps | Reconciled AP and financial statements; agreed additional scope |
| 9 | Fixed printable reports, bilingual/RTL UI and keyboard workflow | Visual and multi-page output verification |
| 10 | Package, versioning and host compatibility | Verify .NET 8/9/10; separate MVC 5 integration; deployment tests |

Host application integration (including Spare Parts) is not part of Phase 1. Do not edit any existing client repository or database. Tax and statutory reports are not hard-coded to one country. Treat richer FX workflows and statutory reports as separate scope, not hidden promises.
