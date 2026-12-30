# Verification checklist

## Phase 1
- Build Core, MVC library, demo and smoke tests.
- Debit/credit validator: positive one-sided lines, equal totals, account IDs, bounds, 2/3/4 precision, minimum/maximum lines.
- Install schema twice on a disposable SQL Server DB; verify table existence and cross-company FK enforcement.
- Demo responds at /Accounts; no real data, no fake posting buttons.
- No client source, connection strings, credentials or data committed.

## Later phases (required before integration)
- Invalid account/group, inactive ledger, invalid year/period, locked period, concurrent numbering, rollback, permissions.
- Post, retry, edit draft only, one linked reversal, reports include only posted entries.
- Customer/supplier allocation, partial payment, credit notes, opening and as-of dates; no duplicate balances.
- Sale/purchase/return rollback together with accounting, correct cash/card/credit and cost, scope per branch.
- Trial balance debit = credit; P&L / balance sheet reconcile; ledger balances and opening/carry-forward match.
- Fixed printing, long names, page headers, RTL, keyboard navigation and clear messages.
- Package compatibility builds and deploy in test host; backup and approved migration before any production data.
