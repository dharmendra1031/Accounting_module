# Functional parity checklist

27 reference sections. All remain planned unless explicitly marked complete in a tested release. Phase 1 is foundation only.

| Group | Reference sections |
|---|---|
| Masters and setup | Company & Financial Year (including periods), Create Account, Chart of Accounts, Currencies & Rates, Cost Centres, Customer Master |
| Vouchers | Journal Vouchers, Receipt Vouchers, Payment Vouchers, Contra Vouchers, Debit Notes, Credit Notes, Customer Opening Balance |
| Reports | General Ledger, Cash Book, Bank Book, Customer Statement, Credit Sales Invoices, Advance Receipts, Customer Outstanding, Customer Ageing, Trial Balance, Audit Trail |
| Administration | Accounting Settings, Accounting Permissions, Sales Posting Setup, Inventory Posting Setup |

Voucher behavior: document-specific validation, draft and editing while unposted, immutable posted journal, one linked reversal, automatic numbering, manual reference when applicable, history, fixed print. Opening, adjustment, accrual, prepayment, depreciation and closing journal categories share the same posting engine.

Reference behavior also encompasses customer credit limits, due dates, allocations, inventory/transfer posting mappings, number preview, English/Arabic labels and role access. Exchange rates and cost-centre master data are not proof of complete foreign-currency journal or cost-centre allocation functionality. Supplier workflows and GL-derived financial statements need separate reconciliation and gap review. External posting must be deliberately enabled after testing, never silently activated.
