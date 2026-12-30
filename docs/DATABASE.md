# SQL Server database contract

All module tables use the **ACC_** prefix in dbo; never rename host tables. Preserve reference table/column vocabulary. The new module has its own company identifier and branch mapping rather than a foreign key to a particular POS master. Existing names use PascalCase, integer IDs, explicit CompanyId scope, and same journal column names.

## Reference inventory (25 accounting tables)

| Table | Reference column names (verified fields, not a complete DDL guarantee) |
|---|---|
| ACC_CompanySettings | CompanyId, LegalForm, RegistrationNo, TaxIdentifier, ReportingBasis, ReportingLanguage |
| ACC_FinancialYear | Id, CompanyId, NameEn, NameAr, StartDate, EndDate |
| ACC_Period | Id, CompanyId, FinancialYearId, Name, StartDate, EndDate, IsLocked |
| ACC_VoucherSequence | CompanyId, FinancialYearId, VoucherType, LastNumber |
| ACC_Account | Id, CompanyId, Code, NameEn, NameAr, AccountType, ParentId, IsGroup, IsActive, NormalBalance, IsControl, CashBankType, TaxTreatment |
| ACC_Currency | CompanyId, Code, NameEn, NameAr, Precision, IsActive |
| ACC_ExchangeRate | CompanyId, Code, RateDate, RateToKwd (base-currency dependence must be addressed explicitly) |
| ACC_CostCentre | Id, CompanyId, Code, NameEn, NameAr, IsActive |
| ACC_Journal | Id, CompanyId, PeriodId, JournalDate, VoucherType, VoucherNo, Narration, IsPosted, ReversesId, CreatedBy, CreatedUtc, PostedBy, PostedUtc, ManualReference |
| ACC_JournalLine | CompanyId, JournalId, LineNumber, AccountId, Debit, Credit |
| ACC_CustomerLedger | CompanyId, AccountId, CustomerId |
| ACC_CustomerProfile | CompanyId, AccountId, Phone, Email, CreditLimit, PaymentDays |
| ACC_SupplierAccount | CompanyId, SupplierId, AccountId |
| ACC_CreditInvoice | InvoiceId, CompanyId, AccountId, JournalId, InvoiceDate, DueDate, OriginalAmount |
| ACC_ReceiptAllocation | Id, CompanyId, InvoiceId, ReceiptJournalId, Amount, AllocationDate, RequestToken, CreatedBy, CreatedUtc |
| ACC_NoteAllocation | Id, CompanyId, InvoiceId, NoteJournalId, Amount, AllocationDate, RequestToken, CreatedBy, CreatedUtc |
| ACC_SalesPostingSetup | CompanyId, IsEnabled |
| ACC_SalesPostingAccount | CompanyId, PostingRole, AccountId |
| ACC_SalesPosting | InvoiceId, CompanyId, JournalId |
| ACC_InventoryPostingAccount | CompanyId, PostingRole, AccountId |
| ACC_InventoryPosting | CompanyId, StoreCode, DocumentType, DocumentNo, JournalId |
| ACC_TransferPosting | VoucherId, StoreCode, CompanyId, JournalId |
| ACC_PermissionMaster | Id, PermissionCode, ModuleName, ModuleNameAr, ActionName, ActionNameAr, IsActive, SortOrder |
| ACC_RolePermission | CompanyId, RoleId, PermissionId, IsAllowed |
| ACC_Audit | Id, CompanyId, Entity, EntityId, EventName, Actor, OccurredUtc, Details |

Reference reporting views (not tables): ACC_ActiveReceiptAllocation, ACC_ActiveNoteAllocation, ACC_CreditInvoiceBalance.

## Phase 1 schema and deliberate deviations
- ACC_Company and ACC_Branch: isolated host key mappings, base currency and precision. Needed because the reference relies on host company tables.
- ACC_FinancialYear, ACC_Period, ACC_Account, ACC_VoucherSequence, ACC_Journal, ACC_JournalLine, ACC_Audit: baseline columns established in initial migration. BranchId on journal allows scoped branch reporting; composite FKs prevent cross-company relationships.
- Amount columns are decimal(19,4), allowing configurable precision up to four, while maintaining column names. Enforce precision before persistence. INR uses 2, KWD 3. No floats.
- Host IDs and source references must be linked in host adapters; don't copy host customer, product, stock or invoice tables. Final allocation/source posting schema reviewed when implementing those features.
- Reports derive balances from posted journal lines. No duplicated balance tables or separate tables per voucher type.
- Initial migration is for a fresh module schema; never automatically replace existing ACC_ tables. It refuses partial/mismatched installs. Only tested disposable DBs until migration and rollback are reviewed.
- Cross-company foreign keys and one reversal constraints belong in SQL. Date range, non-overlap, open period, control ledger rules, source idempotency and posted immutability must be enforced in the posting transaction before any production write API is released.

## Physical design direction, not yet migrated beyond Phase 1

Existing names/columns above are the baseline, not a promise to reproduce missing DDL blindly. All new tables likewise use ACC_. SQL identity int for masters/documents; bigint for high-volume audit, fact/version records when capacity warrants. Date fields date, audit datetime2 UTC; amounts decimal(19,4), rates decimal(28,10), hashes binary(32), codes nvarchar trimmed with unique company-scoped constraints. Mandatory CompanyId on company-specific tables; FK (CompanyId,Id) composite to prevent cross-company relationships. No host-specific FK or copied host transaction table. Tenant separation via host database plus scoped company IDs.

| Entity family | New or expanded columns and key relationships |
|---|---|
| ACC_Company / ACC_Branch (implemented) | Id, ExternalKey, NameEn, NameAr, BaseCurrency, Precision, IsActive; branch CompanyId + ExternalKey unique. Host links validated server-side, never trust submitted company ID. |
| ACC_FinancialYear / ACC_Period (implemented schema) | CompanyId + Id unique, date range, year FK; non-overlap/containment/lock transaction enforced by Phase 2. |
| ACC_Account | same fields; parent composite FK, no cycle, group/leaf/normal/type validations. |
| ACC_VoucherSequence | PK CompanyId, FinancialYearId, VoucherType; LastNumber increment locked and rollback-safe. |
| ACC_Journal / ACC_JournalLine | original columns unchanged; BranchId, optional source event key/payload hash and rowversion added only when required; unique source claim per company + canonical event/purpose/leg and one reversal; display VoucherNo embeds fiscal year/type to match reset sequence. FK period, account and journal same company. LineNumber unique per journal; no direct posted changes. Optional currency/rate/original amount/cost centre fields by Phase 9. |
| ACC_CustomerLedger / ACC_SupplierAccount | CompanyId + host CustomerId/SupplierId mapping unique, AccountId unique within company; profile for accounting-specific credit terms only. Non-numeric host IDs mapped to stable external reference; no new copy of customer master. |
| ACC_CreditInvoice / ACC_ReceiptAllocation / ACC_NoteAllocation | OriginalAmount, InvoiceDate, DueDate, JournalId; internal InvoiceId plus unique company/branch/source document key even when host numbers repeat; original verified InvoiceId column retained. Allocations link invoice and posted receipt/note journal, date, amount, token, audit. Composite company foreign keys. Enforce <= available amount and <= invoice outstanding atomically; reversal tracked via linked journal and allocation reversal, preserve evidence. |
| ACC_PayableInvoice / ACC_PaymentAllocation / ACC_PayableNoteAllocation (extension) | InvoiceId, CompanyId, AccountId, JournalId, InvoiceDate, DueDate, OriginalAmount; allocations mirror AR fields, PaymentJournalId / NoteJournalId; AP balances not independent mutable totals. |
| Sales / Inventory / Transfer posting (named reference tables) | keep source identifiers and journal link; branch/store scope distinct; canonical event key includes recognition purpose and necessary leg and is unique on journal; no second copy of same event by another adapter. Source type mapping validated against posting roles. |
| ACC_Currency / ACC_ExchangeRate | code scoped to company; date and rate unique; reference RateToKwd is country-bound; new independent module uses RateToBase with explicit BaseCurrency, not two writable rate columns. Legacy migration maps RateToKwd for KWD only; naming exception recorded for semantic correctness. |
| ACC_CostCentre | CompanyId, Id, Code, NameEn, NameAr, IsActive; optional CostCentreId on lines only when enabled. |
| ACC_CompanySettings | CompanyId PK; legal, registration and tax identifiers, reporting basis/language; host profile remains host-owned. |
| ACC_PermissionMaster / ACC_RolePermission | permission Id and code, labels, sort/status; CompanyId, RoleId, PermissionId, IsAllowed; actual role identity provided by host, cross-company checked. |
| ACC_Audit | original columns plus correlation/evidence only when necessary; append-only. |
| ACC_BankStatement / ACC_BankStatementLine / ACC_BankMatch (optional) | CompanyId, statement/account/date/open/close/import hash; line date, amount, external ref; match to journal line with amount and audit, prevent double match. |
| ACC_FixedAsset / ACC_AssetMovement (optional) | company, stable asset code, cost, acquisition, useful life, method, ledger mapping, status; movement type/date/amount/journal link; depreciation schedule from movements. |
| ACC_Budget / ACC_BudgetLine (optional) | company/year/version/status, period, ledger, optional cost centre, amount, unique dimensions per version. |
| ACC_StatementMapping / ACC_StatementSnapshot / ACC_StatementLine (Phase 10) | company/basis/version, statement code+line code/account classification/effective dates; immutable approved snapshot period, basis, source cutoff/hash, mapping version, approval actor/time; values and source lineage frozen. |

### XBRL extension tables (Phase 11–13)
| Table | Primary fields and relationships |
|---|---|
| ACC_XbrlRegulatoryProfile | Id, CompanyId, Jurisdiction, Regulator, EntityIdentifier, IdentifierScheme, EntityCategory, IsActive |
| ACC_XbrlRulePack | Id, Jurisdiction, Regulator, Version, EffectiveFrom, EffectiveTo, EvidenceUrl, PackageHash, ApprovalStatus |
| ACC_XbrlObligation | Id, CompanyId, RegulatoryProfileId, RulePackId, ReportType, PeriodStart, PeriodEnd, DueDate, OwnerId, ApplicabilityStatus |
| ACC_XbrlTaxonomy | Id, Name, Namespace, Version, EntryPoint, EffectiveFrom, EffectiveTo, Publisher, PackageHash, FileReference, LicenseReference, Status |
| ACC_XbrlConcept | Small searchable index: Id, TaxonomyId, QName, DataType, PeriodType, BalanceType, IsAbstract, LabelEn, LabelAr; authoritative taxonomy package remains source |
| ACC_XbrlRelationship (conditional) | Do not persist full taxonomy graph by default; licensed processor reads authoritative linkbases. If proven reporting need, optional cache keyed by taxonomy version/hash, relationships/weights only as needed. |
| ACC_XbrlMapping | Id, CompanyId, TaxonomyId, MappingVersion, SourceType, SourceKey, ConceptId, Sign, AggregationRule, UnitCode, DimensionTemplate, Effective dates, approval |
| ACC_XbrlFiling | Id, CompanyId, ObligationId, Version, PreviousFilingId, StatementSnapshotId, TaxonomyId, MappingVersion, RulePackId, State, InputHash |
| ACC_XbrlContext | Id, FilingId, EntityIdentifier, Scheme, PeriodType, StartDate, EndDate, InstantDate, DimensionKey, ContextHash |
| ACC_XbrlUnit | Id, FilingId, UnitKey, Numerator, Denominator, UnitHash |
| ACC_XbrlFact | Id, FilingId, ConceptId, ContextId, UnitId nullable, Value, Decimals nullable, IsNil, NilReason, SourceReference, FactHash; uniqueness by validated aspect set |
| ACC_XbrlDisclosure | Id, FilingId, DisclosureKey, Value/AttachmentReference, SourceReference, Required, Status |
| ACC_XbrlValidation | Id, FilingId, InputHash, ValidatorVersion, RuleId, Severity, FactId optional, Message, Status, CreatedUtc |
| ACC_XbrlPackage | Id, FilingId, FileReference, Format, PackageHash, InputHash, CreatedBy, CreatedUtc; immutable bytes |
| ACC_XbrlApproval | Id, FilingId, PackageId, PackageHash, InputHash, ReviewerId, Decision, Date, Reason |
| ACC_XbrlSubmission | Id, FilingId, PackageId, IdempotencyKey, Channel, State, ExternalReference, ReceiptReference, SubmittedUtc, StatusUtc, RejectionReason |

Taxonomies/relationships can be shared reference data with version/hash; company facts, mappings, approvals and submissions never shared. File store uses validated private paths and content hashes, no arbitrary external fetch or public finance artifacts. XBRL records and all host-side links use scoped composite FKs where appropriate. A taxonomy package may remain on authorized storage rather than committed to source repository.

### Migration and invariants
Every migration numbered, reviewed, repeat-safe where appropriate, applies only on matching predecessor schema, tested on fresh & upgrade copies. Never silently create over a client's legacy ACC_ tables. Legacy column compatibility mapping signed off before migration. Source cost does not get re-derived from current product price. No ledger total tables until a proven performance need; any future cache must reconcile and invalidate against source version.

## Audit corrections prior to affected implementation
- Add small ACC_SchemaVersion (Version, ScriptName, SchemaHash, AppliedUtc) or one equivalently verified module-owned migration record; exact expected predecessor version, refuse unknown schemas and never drop client tables. No second host migration framework. Initial 001 signature check is insufficient for upgrade compatibility; Phase 2 migration adds explicit version contract.
- Widen ACC_Audit.EntityId to bigint before XBRL or other bigint entities. Name unchanged.
- Phase 4 migration removes Phase 1 40-line DB limit for system/opening imports, retains bounded manual form behavior. LineNumber remains smallint positive, one balanced journal unit; tests cover large entries.
- Align canonical source voucher codes to actual reference (OpeningStock, StockDamage, Purchase, PurchaseReturn, StockTransfer) in Phase 7 enum/check constraint; no duplicate names for same event.
- Party ledger: one leaf per party under group, no duplicate AR/AP control co-post. Separate advance account and allocation source detail; sum group and advances independently. Preserve all original reference columns unless documented portable semantic exception.
- Write-permission/posting boundary: draft edits allowed under controlled routine, posted rows immutable, only one SQL posting routine creates base-balanced journals in open period. Database security and transaction tests must prove bypass prevention.

### Implemented schema version 3
Three existing setup tables now include `RowVersion rowversion NOT NULL`: ACC_FinancialYear, ACC_Period and ACC_CompanySettings. This is a documented concurrency-only portability addition; no extra table or changed accounting column semantics. All eleven ACC_ tables retain existing data and names. Migration 003 applies after 001 and 002; previously applied predecessor scripts skip once their stamps are verified. Runtime binaries accept only their known schema version. Initial setup checks actual FK targets and column pairs, unique key columns and filter predicates, and trusted CHECK definitions in addition to column metadata. No automatic legacy schema conversion or destructive migration.
