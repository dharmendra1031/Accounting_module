# Accounting + XBRL development specification

**Status:** revised engineering specification v1.1 (2026-12-30), incorporating deep business logic and simplicity audit. Phase 1 foundation is tested; later features are specified, not shipped. Finance/regulator decisions in DECISIONS.md are gates, not invented defaults. Public documentation contains only generic requirements and synthetic examples.

Read in this order:
1. [Scope and functional requirements](SRS.md)
2. [Feature coverage](FEATURES.md)
3. [Database contract and relational design](DATABASE.md)
4. [Accounting posting and workflows](WORKFLOWS.md)
5. [Screen and UX contracts](UI-UX.md)
6. [Financial and regulatory report contracts](REPORTS.md)
7. [XBRL specification](XBRL.md)
8. [Integration and API contracts](INTEGRATION.md)
9. [Security and audit](SECURITY.md)
10. [Test catalogue and acceptance](TESTING.md)
11. [Packaging, migration and operations](DEPLOYMENT.md)
12. [Phase plan](ROADMAP.md)
13. [Decisions and readiness gates](DECISIONS.md)
14. [Scope-to-test traceability](TRACEABILITY.md)
15. [Developer implementation algorithms](CODING.md)
16. [Business gap audit and resolution](GAP-AUDIT.md)

Design rule: one shared accounting implementation, no second host login, no duplicate sale/purchase/stock screens, no client source or credentials. Every host integration is a mapping and deployment exercise, not another accounting product. All accounting and XBRL tables have ACC_ prefix; retain reference columns where their semantics remain valid.
