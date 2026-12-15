# IndiaWorks Database Operations & Maintenance Guide

> **Module:** Database & Storage Operations | **Scope:** Production & Staging Operations
> **Reference:** `docs/runbooks/PRODUCTION_MIGRATION_BACKUP_RESTORE_RUNBOOK.md`

---

## 1. Architecture & Storage Overview

The IndiaWorks relational tier runs on Microsoft SQL Server with schema managed strictly through Entity Framework Core Code-First migrations.

- **Primary Schema Authority:** `src/backend/IndiaWorks.Infrastructure/Persistence/AppDbContext.cs`
- **Migration History Table:** `[__EFMigrationsHistory]`
- **Key Schemas:** `dbo` (core transactional tables), `analytics` (reporting & aggregation events)
- **High Sensitivity PII:** Encrypted via key provider / HMAC masked; never stored in raw plaintext search projection tables.

---

## 2. Standard Maintenance Operations

### 2.1 Index Defragmentation & Statistics Update
Weekly maintenance window tasks:
```sql
-- Update statistics on high-velocity search projection & event tables
UPDATE STATISTICS [CandidateSearchProjections] WITH FULLSCAN;
UPDATE STATISTICS [JobSearchFacetBridges] WITH FULLSCAN;
UPDATE STATISTICS [CandidatePaywallEvents] WITH FULLSCAN;
```

### 2.2 Backup Verification Schedule
- **Full Backups:** Daily at 01:00 UTC (retained for 30 days)
- **Differential Backups:** Every 6 hours (retained for 7 days)
- **Transaction Log Backups:** Every 15 minutes (retained for 48 hours)
- **Test Restores:** Automated weekly restore to non-production verification instance (`RESTORE VERIFYONLY`).

---

## 3. Migration Runbook Execution Workflow

For step-by-step pre-deploy backup, distributed migration application lock acquisition, post-deploy verification queries, and forward-fix vs rollback decision trees, refer to:
`docs/runbooks/PRODUCTION_MIGRATION_BACKUP_RESTORE_RUNBOOK.md`.
