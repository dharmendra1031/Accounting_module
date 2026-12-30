# 04 — Screen and UX contract

Design: reuse host layout/theme, one Accounts sidebar/menu with Setup, Vouchers, Parties, Reports, XBRL (if enabled). Compact white forms, readable dark text, shared components, no decorative dashboard cards with zero values. English/Arabic + RTL. Native controls, optional label, required *, Enter to next appropriate field, Arrow Up/Down and Enter for lists, Escape closes lookup, focus restored. Keyboard support must not accidentally submit or bypass validation. One search popup reused where large master lists warrant it.

| Screen | Fields / filters | Actions and behavior |
|---|---|---|
| Company & financial year | existing company/branch, name, base currency, precision; Year NameEn/NameAr, StartDate, EndDate; Period Name/range | one form; Create/Edit year; generate monthly periods; manual period; Lock/Reopen; no overlapping ranges |
| COA/Create Account | code suggestion, bilingual name, type, parent, group/ledger, normal balance, control, cash/bank, tax, active | tree/search, save/edit, deactivate only if safe, no posted-history deletion |
| Currencies & Rates | code, names, precision, active; date, exchange rate | save/edit, one rate/version per date; base display auto |
| Cost Centres | code, name(s), active | add/edit; linked references preserved |
| Journal Voucher | date, auto number, type, narration, manual ref optional; account, debit, credit, optional cost centre | add/remove row; running totals; Save Draft/Save & Post, Save & Print if posted; History, Reverse |
| Receipt | date, cash/bank, party/ledger, amount, allocation, note, reference | cash default when appropriate; match due or advance; same common voucher editor |
| Payment | date, bank/cash, party/expense ledger, amount, bill allocation, note | same editor; paid allocation or advance as authorized |
| Contra | date, source, destination, amount, note | distinct cash/bank; no sales/expense |
| Debit / Credit Note | party, invoice ref, date, amount/ledger, reason, optional allocation | link and validate; notes are not fake cash; history; reversal |
| Customer Master | host search/link, account, credit limit, payment days, contact from host | no duplicate customer; create standalone only if host absent |
| Customer Opening | party, date, debit/credit, offset account, amount, narration | one opening, posted immutable; no fake invoice/payment |
| Credit Invoices | date, party, invoice, status | outstanding/detail, allocate existing receipt/note |
| Advance Receipts | party, available balance, date, invoice | allocate amount, history; reversal |
| Customer Statement / Outstanding / Ageing | period/as-of, party, branch, bucket | summary/details, drilldown, PDF/Excel |
| Supplier Accounts | host supplier, opening, bills, terms, payments, advance, credits | invoice payment/advance/allocation according to policy, no arbitrary supplier cash in/out |
| General Ledger / Trial Balance | account, dates, scope, status posted-only | opening/debit/credit/closing; drilldown; PDF/Excel |
| Cash/Bank Book | cash/bank account, date range, branch | auto-load opening/running balance; no duplicate daily posting |
| Reconciliation | bank account, statement period, unmatched | import statement, match/unmatch, reconcile |
| Expenses/Assets/Budget/FX | appropriate master/account/amount/date fields | optional features, use same voucher engine and report styles |
| Financial statements/close | entity, period, prior period, basis, statement mapping, checklist | preview, reconcile, authorize frozen version, lock/reopen with reason |
| Settings/Permissions | existing host role, specific actions, default accounts, language, legal/tax fields | admins only, audit updates, no extra user login |
| Sales/Inventory Posting Setup | event role → account, status enabled, cost/tax policy | test mapping before Enable, preview examples, no silent posting |
| Audit Trail | entity, actor, date, action, reference | read-only, filter, drilldown |
| XBRL Profile/Calendar | regulator, entity identifier/scheme, obligation, form, period, due, owner | applicability validated; upcoming/overdue separate from filing state |
| Taxonomy | package, version, entry point, namespace, dates, license | import/review, see concepts and validation; never overwrite prior versions |
| Mapping | source account/statement line, concept/search, sign, unit, dimension, effective dates | missing/duplicate list; draft/review/approve version; no unapproved custom extensions |
| Filing preparation | obligation, approved snapshot, mapping/taxonomy; facts, disclosures, contexts/units | auto-fill from approved source, editable permitted disclosures with reason; validate |
| Validation | fact/concept, rule/severity, status, correction | blocking errors clear before finalization, click affected field |
| Filing Review/Export | exact candidate hash, preview, validation version, attachments | authorized independent sign-off; export same byte package, no regeneration |
| Submission History | channel, reference, receipt, status/error, date | manual portal workflow; acknowledged≠accepted; rejection new version; unknown status reconcile before retry |

Reports: date selection auto loads, no Search button; Summary/Details toggle, date presets, branch/party/account/category only when appropriate, server pagination, stable totals using same cutoff. Fixed print/PDF templates, centered company header regardless name length, correct branch and number, repeated column headers, no meaningless repeated technical notes. Historical prints use stored original amounts. Reports/controls must not inherit separate invoice layouts accidentally.
