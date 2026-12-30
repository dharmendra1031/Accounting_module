# 08 — Permissions, security and audit

Same host authentication. No new user system, shared default passwords or client credentials in source. Explicit company/branch checks on every read, write, print and export. Role lookup uses trusted server identity, not role values supplied by the browser. Default deny module access; a hidden menu is not authorization.

| Role | Setup/master | Vouchers | Reports | XBRL |
|---|---|---|---|---|
| Host admin/accounting admin | configuration, role assignment, fiscal lock subject to policy | permitted actions | scoped reports | regulator/profile/permission setup |
| Accountant | allowed masters | create/edit draft, post/reverse if granted | assigned company | prepare mapping/facts |
| Finance reviewer | approval/close/reopen permissions | review exceptions, authorized postings | financial snapshots | approve exact candidate, independent of preparer |
| Auditor | read only, scoped | read/audit | reports | assigned evidence/comments, authorized review only |
| Filing officer | no unrelated write | none unless separately allowed | approved reports only | manual export/archive/submission evidence only |
| Operational cashier | existing host POS rights | automated source entry only; no arbitrary GL | own permitted operational reports | none |

Permissions granular View, Create/Edit, Post, Reverse, Print/Export, Lock/Reopen, Configure/Enable, Approve/Finalize and Submit. Module integrations require actual host transaction write rights; no blanket accountant override. Ordinary voucher workflow remains simple, with company-configured review rules where needed. Filing approval is independent and binds exact hash. Reopening requires reason and finance authority; posted histories immutable.

Audit records actor, timestamp UTC, entity/id, event, request/source reference and before/after where relevant; audit rows append-only. Avoid logging private narrative, contact/payment details or secrets beyond required scope. SQL parameterization, constraints and explicit transaction; rowversion optimistic draft edits; CSRF for MVC, host authorization on APIs. Restrict report exports and file storage; uploaded taxonomy/archive validation against unsafe paths/external entities. Backup, retention, access log and regulator-required evidence retention governed per deployment. No public data or real credentials in repository or CI.

The canonical SQL posting boundary owns all financial writes, including period checks and immutability; deny direct posted-row writes to ordinary application roles. Shared .NET wrapper/legacy SQL host use one routine, not duplicate security or finance logic. Ordinary voucher auth is granular and simple, not a compulsory multi-review workflow.
