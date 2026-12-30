# 02 — Feature parity and scope register

All 27 baseline reference sections, with independent implementation. A section can share a screen/service but must retain its behavior.

| ID | Feature | Phase |
|---|---|---|
| F01 | Company & Financial Year (periods, lock) | 2 |
| F02 | Create Account | 3 |
| F03 | Chart of Accounts | 3 |
| F04 | Currencies & Rates | 3 |
| F05 | Cost Centres | 3 |
| F06 | Journal Voucher | 4 |
| F07 | Receipt Voucher | 4 |
| F08 | Payment Voucher | 4 |
| F09 | Contra Voucher | 4 |
| F10 | Debit Note | 4 |
| F11 | Credit Note | 4 |
| F12 | General Ledger | 6 |
| F13 | Cash Book | 6 |
| F14 | Customer Master/link | 5 |
| F15 | Customer Opening Balance | 5 |
| F16 | Customer Statement | 5–6 |
| F17 | Credit Sales Invoices | 5 |
| F18 | Advance Receipts | 5 |
| F19 | Customer Outstanding | 5–6 |
| F20 | Customer Ageing | 6 |
| F21 | Bank Book | 6 |
| F22 | Trial Balance | 6 |
| F23 | Audit Trail | 2–7 |
| F24 | Accounting Settings | 2 |
| F25 | Accounting Permissions | 7 |
| F26 | Sales Posting Setup | 7 |
| F27 | Inventory Posting Setup | 7 |

## Full accounting and XBRL extensions
| ID | Feature | Phase |
|---|---|---|
| E01 | AP supplier openings, invoices, payments, advances, notes, allocation, supplier statement and ageing | 8 |
| E02 | Cash/bank reconciliation, fixed assets/depreciation, budgets, cost-centre analysis, expense accounting, FX settlement/revaluation (policy dependent) | 9 |
| E03 | Financial statements, financial reporting mapping/snapshots, close and reopen | 10 |
| X01 | Regulatory profile, filing obligations and calendar | 11 |
| X02 | Taxonomy and version import, concept/relationship store, mapping | 11 |
| X03 | Context, unit, facts, disclosures and validation | 12 |
| X04 | Diagnostic/approved package, evidence, manual filing, rejection/resubmission, archive | 13 |
| X05 | Applicable regulator adapters and official acceptance fixtures | 13 |
| E04 | Fixed bilingual templates, UX checks, permissions, cross-version package and host pilot | 14–15 |

Phase 1 foundation is implemented and CI-tested; no subsequent feature is marked complete merely because it is specified here.
