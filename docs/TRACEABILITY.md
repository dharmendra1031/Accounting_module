# 13 — Coding ownership and traceability

| Feature IDs | Implementation area | Table family | Required tests |
|---|---|---|---|
| F01/F24 | SetupService + Setup controller/views | ACC_Company, ACC_Branch, ACC_FinancialYear, ACC_Period, ACC_CompanySettings, ACC_Audit | T11–20 |
| F02–05 | Chart/Currency/CostCentre services + shared masters | ACC_Account, ACC_Currency, ACC_ExchangeRate, ACC_CostCentre | T21–30 |
| F06–11 | VoucherService + shared voucher form, source and print helpers | ACC_Journal, ACC_JournalLine, ACC_VoucherSequence, ACC_Audit | T31–36 |
| F14–20 | Party/Allocation services + linked party forms | ACC_CustomerLedger/Profile, ACC_CreditInvoice, ACC_ReceiptAllocation, ACC_NoteAllocation | T37–42/T61–66 |
| F12–13/F21–22 | FinancialReportService + reusable report grid/print | posted ACC_Journal/Line + related ledgers | T61–66 |
| F23/F25 | audit/permission adapter | ACC_Audit, ACC_PermissionMaster, ACC_RolePermission | scope/audit across all |
| F26–27 | SourcePostingService + mapping UI | ACC_SalesPostingSetup/Account/Posting, ACC_InventoryPostingAccount/Posting, ACC_TransferPosting | T49–60 |
| E01 | supplier ledger/allocations | ACC_SupplierAccount + payable extensions | T43–48 |
| E02 | banking/assets/budget/FX | optional accounting tables, common journal lines | T67–71 |
| E03 | statements/close | ACC_StatementMapping/Snapshot/Line | T61–71 |
| X01–02 | XBRL setup/taxonomy/mapping | ACC_XbrlRegulatoryProfile, RulePack, Obligation, Taxonomy, Concept, Relationship, Mapping | T72–77 |
| X03 | fact/disclosure/validation | ACC_XbrlFiling/Context/Unit/Fact/Disclosure/Validation | T72–83 |
| X04–05 | package approval and filing archive | ACC_XbrlPackage/Approval/Submission | T84–89 |
| E04 | report assets, packaging/publish, host adapter | no duplicate operational tables | T90–102 |

## Implementation checklist per commit
1. Confirm feature IDs/field contract, required business decisions and scope. Update docs first, no guessing.
2. Add additive SQL migration and schema test only if needed. Existing naming conventions and no host-specific dependencies.
3. Implement one service and DB method with explicit scope/roles, typed inputs, parameterized SQL, correct atomic writes. Add fixtures for normal/edge/failure/retry.
4. Controller and view call same service; minimal UI, reuse shared CSS/forms/lookup. No copy of business rules in JavaScript or controllers.
5. Verify actual entry point, database invariant, browser and report as relevant; generate test evidence, review changes and run CI.
6. Commit/push development only, record last passing commit. Do not merge main or integrate client until approved.

Planned project layers in INTEGRATION.md. Feature files by functional area, no massive all-in-one controller/one view for every screen; no compulsory abstraction for each class. New package/project only if code reuse or compatibility demonstrably needs it.

Before each affected phase, satisfy the resolved design corrections in GAP-AUDIT.md. Shared UI mount and one SQL posting routine are mandatory; any new mandatory screen/table requires demonstrated business need. Real policy/license/regulator gates remain tracked in DECISIONS.md.
