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
