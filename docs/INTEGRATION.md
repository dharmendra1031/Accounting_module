# 07 — Architecture and integration/API contract

## Keep code small
- Accounting.Core (netstandard2.0): calculations, model/validator, interfaces and neutral DTOs.
- Accounting.SqlServer (netstandard2.0): parameterized persistence, transaction and migration support; host supplies DbConnection factory. Avoid binding entire engine to EF version or a particular host model.
- Accounting.Mvc (net8.0 Razor Class Library): shared Controllers/Views/CSS/JS, fixed report assets, host layout and user context. Legacy MVC 5 uses a thin compatible presentation/host adapter; don't duplicate accounting rules.
- Accounting.Xbrl: optional taxonomy/validation/report export functionality, uses same posted statement snapshots and auth. Implement only after licensing and processor compatibility review.
- samples/Accounting.Demo: only synthetic local/test database; never a second production login/site.
- tests: runnable core, real SQL and test host browser suite. No unnecessary separate service, event bus, microservice, cache or network hop.

## Host setup contract
One package install and small host configuration: supply authenticated context (CompanyId, BranchId, ActorId, permissions, language, currency), database connection/transaction, company and branch external-key mapping, party/master lookup callbacks and host layout. Enable module and allowed posting roles explicitly. Module never reads company/store from a submitted hidden field as authorization. Reuse existing host document IDs and amounts. Multi-company or branch only within granted scope.

Example intended integration (names are planned, not released API):
```csharp
services.AddAccounting(options => {
    // Host supplies connection factory, trusted scope and lookups.
});
// Load module routes and shared host layout.
```

### Core service contracts
| Service | Operations / arguments | Result / invariants |
|---|---|---|
| SetupService | RegisterCompany(externalKey, names, currency, precision), RegisterBranch; ReadSetup(scope); SaveFinancialYear(scope, id?, names, start,end); CreatePeriod; GenerateMonthlyPeriods; SetPeriodLock; SaveSettings | company/branch stable IDs, no overlaps, date edit blocked with periods, audit |
| ChartService | ReadTree(scope), SuggestCode(type,parent), SaveAccount(scope,id?, code,names,type,parent, flags), SetActive | code uniqueness, leaf/control/hierarchy, no historical ID rewrite |
| CurrencyService | SaveCurrency(scope,code,names,precision,active); SetRate(scope,code,date,rate); ReadRate | versioned rates, base conversion invariant |
| VoucherService | SaveDraft(scope,voucher input,rowVersion?); Post(scope,id,token); SaveAndPost(scope,input,token); Reverse(scope,originalId,date,reason,token) | id, voucher no, status, totals; one posting, rollback, immutable posted rows |
| PartyService | LinkCustomer/Supplier(scope,externalPartyId,accountId), SetCreditTerms, PostOpening | one mapped host master, opening once, valid control |
| AllocationService | AllocateReceipt/Payment/Note(scope,invoiceId,journalId,amount,date,token); ReverseAllocation | never overallocate; both invoice and available receipt checked in one locked transaction |
| SourcePostingService | PostEvent(scope, sourceEvent, DbConnection, DbTransaction); ReverseEvent | same transaction as host; canonical event ID/hash; existing result on retry, conflict on changed payload |
| FinancialReportService | Ledger/TB/Statements(scope,from,to,cutoff,mappingVersion); FreezeSnapshot; Close/Reopen | posted-only, exact totals, immutable approved versions |
| XbrlService | operations in XBRL.md | typed version/hash/status, independent approval, no fake submission |

For in-process source posting, the caller owns transaction lifetime. Module joins it, never commits it independently. Host must roll back on error. SQL stored-proc hosts may call same canonical posting procedure inside the procedure transaction. Outer transaction verified in integration tests. Remote API cannot join another server's DB transaction; use transactional outbox only for a truly remote integration with explicit eventual-consistency/reconciliation design, not default.

### Shared DTO fields
AccountingScope: CompanyId, BranchId? (authorized), ActorId, PermissionSet, Locale.
VoucherInput: JournalDate, VoucherType, Narration, ManualReference?, Lines[AccountId, Debit, Credit, CostCentreId?], SourceEventKey?, RequestToken, RowVersion?; server validates date, account and amounts; no client-computed totals trusted.
SourceEvent: SourceType, SourceDocumentId, CanonicalEventId, EventDate, BranchId, currency, monetary amounts/tenders/tax/cost, PartyId?, linked original event; event captured from posted source, canonical payload hash.
AllocationInput: InvoiceId, JournalId, Amount, AllocationDate, RequestToken, reversalOf?; server checks same company and remaining available.
Result: Id, VoucherNo, Status, DebitTotal, CreditTotal, ExistingRetry flag. Error contains stable code, safe message, field errors; no SQL stack or connection strings.

### HTTP JSON surface for Flutter or non-MVC hosts (only when enabled)
Prefix /api/accounts/v1; same services, authentication and company/branch scope. These endpoints are design contracts, not yet working routes.
| Method/path | Payload and behavior |
|---|---|
| GET /setup | authorized profile/years/periods/settings |
| POST /years, PUT /years/{id} | names/start/end; create/edit |
| POST /years/{id}/periods; POST /years/{id}/generate | range/name; generate monthly |
| POST /periods/{id}/lock | locked, reason (when reopening) |
| GET /accounts; POST /accounts; PUT /accounts/{id} | COA fields, rowVersion edit |
| GET /currencies; PUT /currencies/{code}; POST /rates | currency master and dated rates |
| GET /cost-centres; POST/PUT /cost-centres | master |
| GET /vouchers; GET /vouchers/{id} | filter/type/date/party/page; no unauthorized draft |
| POST /vouchers/draft; PUT /vouchers/{id}/draft | voucher input, optimistic concurrency |
| POST /vouchers/post; POST /vouchers/{id}/reverse | input or posted id, request token and reason |
| GET /parties/{kind}; POST /parties/link; POST /openings | host linkage and opening |
| GET /ar/invoices; GET /ap/invoices; POST /allocations; POST /allocations/{id}/reverse | page/as-of/party, allocation contract |
| GET /reports/{id}; GET /reports/{id}/pdf | report filters, export same scope/calculation |
| POST /statements/freeze; POST /statements/{id}/approve | immutable snapshot/source hash |
| POST /periods/{id}/close; POST /periods/{id}/reopen | checklist, reason, authorization |
| GET/POST /xbrl/profiles; GET /xbrl/obligations | verified config and applicability |
| POST /xbrl/taxonomies/import; GET /xbrl/taxonomies/{id}/concepts | controlled package, paged search |
| POST /xbrl/mappings; POST /xbrl/filings; POST /xbrl/filings/{id}/validate | versioned mapping, approved source or diagnostic |
| POST /xbrl/filings/{id}/candidate; POST /xbrl/filings/{id}/approve | exact input/package hash, independent reviewer |
| GET /xbrl/filings/{id}/export; POST /xbrl/filings/{id}/submission | exact approved artifact, authorized manual evidence |

Use 200/201 for accepted read/write; valid same-token retry 200 with same identity; 400 for field validation, 401/403 auth, 404 for out-of-scope ID, 409 for conflicting token, stale version or closed period. Normal MVC forms reuse same service methods and antiforgery; HTTP is not an extra copy of business logic. GET read only. Report and taxonomy requests use pagination or bounded export; no default async queue unless measured workload requires.
