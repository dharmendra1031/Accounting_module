# 07 — Architecture and integration/API contract

## Keep code small
- Accounting.Core (netstandard2.0): calculations, model/validator, interfaces and neutral DTOs.
- Accounting.SqlServer (netstandard2.0): parameterized persistence, transaction and migration support; host supplies DbConnection factory. Avoid binding entire engine to EF version or a particular host model.
- Accounting.Mvc (net8.0 Razor Class Library): Core-host mount/routes, shared framework-neutral HTML/vanilla JS/CSS module bundle, fixed report assets, host layout/context. MVC 5 adapter serves exactly the same UI bundle with thin MVC5 routes. One frontend implementation, no duplicate Razor pages, no second site or React build.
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
| SourcePostingService | PostEvent(scope, sourceEvent, DbConnection, DbTransaction); ReverseEvent | shared SQL posting routine owns financial writes; same transaction as host; canonical event/purpose/leg hash; existing result on retry, conflict on changed payload |
| FinancialReportService | Ledger/TB/Statements(scope,from,to,cutoff,mappingVersion); FreezeSnapshot; Close/Reopen | posted-only, exact totals, immutable approved versions |
| XbrlService | operations in XBRL.md | typed version/hash/status, independent approval, no fake submission |

For in-process source posting, the caller owns transaction lifetime. Module joins it, never commits independently. Host rolls back on error. Both C# voucher/service writes and SQL stored-proc hosts call exactly one canonical SQL Server posting routine inside their transaction; database enforces scope/balance/period/status/idempotency; no parallel C# financial-write engine. Outer transaction verified in integration tests. Remote API cannot join another server's DB transaction; use transactional outbox only for a truly remote integration with explicit eventual-consistency/reconciliation design, not default.

### Shared DTO fields
AccountingScope: CompanyId, BranchId? (authorized), ActorId, PermissionSet, Locale.
VoucherInput: JournalDate, VoucherType, Narration, ManualReference?, Lines[AccountId, Debit, Credit, CostCentreId?], SourceEventKey?, RequestToken, RowVersion?; server validates date, account and amounts; no client-computed totals trusted.
SourceEvent: SourceType, stable source document key, CanonicalEventId, PostingPurpose, Leg/BranchId when necessary, EventDate, currency, persisted monetary amounts/tenders/tax/discount/cost, PartyId?, original event link; unique company+canonical event/purpose/leg claim plus payload hash. Not the visible invoice number alone.
AllocationInput: InvoiceId, JournalId, Amount, AllocationDate, RequestToken, reversalOf?; server checks same company and remaining available.
Result: Id, VoucherNo, Status, DebitTotal, CreditTotal, ExistingRetry flag. Error contains stable code, safe message, field errors; no SQL stack or connection strings.

### Shared UI route / JSON surface
Prefix /api/accounts/v1 as needed for the common portable MVC screen bundle. Core MVC and MVC5 expose thin framework-appropriate routes to the same service; Flutter may reuse contracts where enabled. Do not build endpoints before their screen/feature needs them. Same authentication and company/branch scope. These endpoints are design contracts, not yet working routes.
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

### Report rendering
One shared financial query/data contract and fixed template per compatible family. Core/MVC5 renderer adapters may differ by framework, but calculations, typed data definitions, layout/assets and templates are shared. No separate report formulas per project.

### Setup API additions (schema version 3)
Setup state returns BusinessDate from authenticated host context and opaque version per year, period and settings record. Carry the returned version when editing, locking or saving settings. PUT /periods/{id} edits unused/unlocked fiscal period; POST /periods/{id}/remove removes only the unused and unlocked target period, under admin authorization and audit. Missing or stale expected version returns 409; missing lock state returns 400. Exact permissions are independent of SETUP_VIEW; setup endpoints additionally require SETUP_VIEW. Supply actual host business date (do not rely on UTC browser date), and verify host ledger identity before connecting stores.
