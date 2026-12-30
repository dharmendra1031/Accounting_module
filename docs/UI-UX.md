# 04 — Screen and UX contract

Design: reuse host layout/theme, one Accounts sidebar/menu with Setup, Vouchers, Parties, Reports, XBRL (if enabled). One shared HTML/vanilla JS/CSS bundle across MVC5 and Core; thin host mount only. Compact white forms, readable dark text, shared components, no decorative dashboard cards with zero values. English/Arabic + RTL. Native controls, optional label, required *, Enter to next appropriate field, Arrow Up/Down and Enter for lists, Escape closes lookup, focus restored. Keyboard support must not accidentally submit or bypass validation. One search popup reused where large master lists warrant it.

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

## Premium yet simple design rules (confirmed)
- Premium means alignment, typography, clear hierarchy and consistent spacing, not decorative cards, animations, shadows or oversized empty boxes. Inherit host font/colors/hover to avoid a separate-looking module. Scoped CSS uses host tokens with readable defaults: dark text, 14–15px labels/field text, larger headings, consistent input heights around 36–40px on desktop and accessible targets. Avoid low-contrast disabled fields that hide values.
- One-screen form by default. Primary Save or Save & Print in a predictable position, secondary Cancel/History without interstitial screens. Ordinary authorized accounting uses Save & Post/Print; Draft exists only where useful, not a forced stage. Historical prints use original values.
- Autofill authorized company/branch, currency, business date, voucher number preview, mapped account and default cash/bank when valid. If only one eligible option, select it. Never re-enter data already available from host. Unknown choice needs one clear selector, not a wizard.
- Required fields always visible. Optional advanced fields (FX, cost centre, manual reference, tax or legal details) only when applicable. COA normal balance defaults from account type, exceptions permitted. User sees valid options; server verifies scope/status.
- One shared voucher editor with transaction-specific labels/rows/validation; Receipt/Payment show party/account + cash/bank + amount by default, not giant journal grid. Contra source, destination and amount; journal grid only where multiple accounting lines required. Shared search/select popup, Enter/Arrow/Escape, no duplicated modal.
- Form errors near field and preserve values; focus first invalid field; prevent double save while processing. No moving header or giant status banner. Show history/print/reverse only when relevant and permitted. Confirm consequential reversal/reopen, not ordinary save.
- One report workspace: date selector, conditional branch/party filters, Summary/Details, totals and Print/Export. Auto-load on selection, debounce/cancel pending calls, no Search button. Consistent table/header; fixed prints centered and correctly paginated.
- RTL, responsive and keyboard tests on real rendered screens; contrast, visible focus, accessible labels, no page-wide horizontal scrolling except table region. Match host look rather than introducing a new framework.

Acceptance: UI/UX is the first release gate. Audit every actual page (not just one representative per screen family), including screenshots at normal desktop and mobile widths and a click-by-click keyboard/mouse workflow. Compare each page against the approved common visual baseline. No phase is complete if any screen has inconsistent font, color, spacing, field height, button placement, hover, focus, loading/error/empty state, RTL or unnecessary fields/clicks. Reuse components, fix differences, and repeat visual audit before marking the page complete. Reuse visual elements, dimensions, spacing, hover and focus. Keep business validation, remove needless steps.

### Phase 2 common controls
One shared date control displays dd-MM-yyyy and sends ISO date to backend. Host locale drives English/Arabic RTL using common labels. Host company profile is read-only and expanded only if requested. Settings tab and action columns are hidden for users without rights; sensitive settings omitted from unauthorized API payload. Reporting basis is read-only after posting.
