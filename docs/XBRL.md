# 06 — XBRL development and filing specification

## Purpose and limits
Implement standards-conformant XBRL reporting on top of the accounting module. XBRL is optional per host, company, jurisdiction and obligation; it is not a requirement for every business. Implement generic XBRL instance generation, and iXBRL or report packages only when the selected regulator/form requires them. Do not call an XML document regulator-approved because it is well formed.

Official references verified 2026-12-30:
- [XBRL International essentials](https://specifications.xbrl.org/xbrl-essentials.html), [validation](https://specifications.xbrl.org/validation.html), [taxonomy and report packages](https://specifications.xbrl.org/spec-group-index-taxonomy-packages.html), [Inline XBRL](https://specifications.xbrl.org/spec-group-index-inline-xbrl.html).
- [IFRS Accounting Taxonomy](https://www.ifrs.org/issued-standards/ifrs-taxonomy/). The Foundation requires a commercial licence for embedding its IP/taxonomies in products; obtain rights before distributing. [2026 taxonomy guidance](https://www.ifrs.org/news-and-events/news/2026/02/ifrs-accounting-taxonomy-2025-to-remain-current-for-2026/) states that the 2025 taxonomy remains current for 2026 reporting, subject to jurisdiction-specific rules. Never hard-code a year.
- [Kuwait CMA iFSAH](https://www.cma.gov.kw/en/web/ifsah), [official resources](https://www.cma.gov.kw/en/web/ifsah/resources). The applicable entity category, exact domain/form, dates, taxonomy, attachments and authorized upload procedure must be verified before enabling. Financial Statements, Capital Adequacy, Exchange Disclosures, General Assembly workflows are separate applicable packs. No claim that all Kuwait companies must file through CMA.

## Functional and coding contract
| Step | Service operation | Required result |
|---|---|---|
| Profile | ResolveObligations(company, jurisdiction, entity category, asOf) | only applicable verified rule versions; show due/overdue separately |
| Taxonomy | ImportTaxonomy(licensed package, entryPoint, version) | validate archive/hash, schema/linkbases, QName, labels, concepts/data types/period/balance/abstract/dimensions and calculation/presentation relationships; immutable version |
| Mapping | SaveMapping / ApproveMapping | approved statement-line ID → concept QName by default; account ID only for approved supporting schedule or explicit one-source rule. Compatible aspects, aggregation/sign/unit, dates/version; reject double mapping of same source/fact |
| Snapshot | FreezeStatement | approved entity/period/basis/comparative values, mappings, source cutoffs, reviewer/hash; standalone external import must be reconciled and approved |
| Facts | BuildFacts / SaveDisclosure | typed values, source IDs, all required contexts and unit, decimals/nil reason; approved overrides only with evidence, never turn blanks into zero |
| Validate | ValidateFiling(versionId) | schema, concept/data type, instance context, period, dimensions, units, calculation relationships, mandatory/conditional regulator rules; errors/warnings/info with rule version and fact IDs |
| Candidate | GenerateCandidate | versioned exact bytes and hash, human rendering, all validation outputs tied to input hash; distinguish diagnostic draft |
| Review | ApproveCandidate | independent authorized reviewer confirms immutable exact package hash + input hash; source/mapping/taxonomy/rules/bytes changed = new version and revalidation |
| Export | DownloadApprovedPackage | returns exact approved bytes; no regeneration after approval |
| Submit | RecordManualSubmission / ReconcileStatus | external reference, authorized user, timestamp, portal receipt; acknowledge separately from accepted/rejected; unknown outcome reconcile before retry |
| Archive | ObtainHistory | prior versions, approvals/validation/receipt and hashes, access-controlled |

## Rules
Concept uses expanded QName not label alone. Numeric facts use appropriate monetary ISO 4217 units, shares or pure/compound unit per taxonomy; ratios represented according to concept type. Instant facts carry as-of date; duration facts carry start/end dates. Context joins entity ID/scheme and permitted dimensions. Fact identity = concept + context aspects + unit where numeric + language where applicable; detect duplicate inconsistent values. Preserve nil (only permitted), zero, omission and not-applicable distinct. Non-numeric types validated correctly. Calculation arithmetic respects taxonomy relationship weights and decimals rules; cross-context aggregation not silently assumed.

Use a maintained standards-conformant XBRL validator rather than hand-writing a partial XML checker and representing it as full conformance. Choose licence-compatible processor with verified support for required specifications/conformance suites before implementation; do not bundle unlicensed IFRS or regulator taxonomy files in public repo. Only trusted packages uploaded/admin-approved, reject path traversal, zip bombs, XXE, unapproved remote resource resolution; no arbitrary URL fetches. Archive exact authorized input packages and hashes. Store input and package hashes with validator/version and warnings. Full regulator-specific checks require official rule pack and official accepted fixture.

## State machine
NotApplicable / NotStarted → InPreparation → ValidationFailed OR ReadyForReview → InReview → ChangesRequested OR Approved → Finalized/Exported → Submitted → Acknowledged → Accepted OR Rejected.
Diagnostic preview can be generated while incomplete but is visibly NOT FOR FILING. Blocking error or missing mandatory source excludes approval and filing-ready export. UnknownOutcome is distinct from rejection/acceptance; reconcile before retry. Rejected creates new linked version. Accepted package never edited. Reopening accounting period creates a new financial statement version; affected unfiled versions invalidated; prior filed evidence retained.

Manual portal export is default. Automatic submission is a separately enabled adapter only if official API credentials/authorization, interface and filing controls have been verified. No automated filing, credentials or live submission in development/CI. Exact package idempotency key includes company, obligation, period, version and hash.

## Acceptance
Use synthetic licensed test taxonomy first and public XBRL conformance fixtures whose rights permit testing. Test correct duration/instant and currency, bad concept/type/context/dimension/unit, duplicate/conflicting facts, missing required facts, calculation inconsistency, nil vs zero, unapproved overrides, mapping changes invalidating approval, stale hash, timestamp and receipt status, rejected new version and retry protection. Require independent review and applicable regulator acceptance evidence before a production filing claim.

### Keep XBRL implementation small
The licensed taxonomy package and conformant processor are authoritative. Store immutable package/hash plus only useful searchable concept metadata; do not duplicate the whole parsed linkbase graph if the processor already reads it. Mapping uses approved statement-line source by default; account-level mapping is only for distinct supporting disclosures or explicitly approved exclusive source rule. Reject ambiguous or duplicate facts for the same aspect set. Do not add another portal, identity system, workflow scheduler or duplicate validator for ordinary accounting. Independent exact-package approval and versioning are necessary compliance safeguards, not a requirement for routine vouchers.
