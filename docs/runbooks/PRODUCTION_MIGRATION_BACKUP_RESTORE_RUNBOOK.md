# Production Database Migration, Backup & Restore Runbook

> **Story:** IW8-270 / DB-002 | **Epic:** EP-15 | **Architecture Level:** Production Operations
> **Authoritative Schema Authority:** EF Core Code-First Migrations (`AppDbContext`)

---

## 1. Overview & Operational Principles

1. **Schema Authority:** EF Core migrations in `src/backend/IndiaWorks.Infrastructure` are the sole authority for database schema. Raw SQL DDL scripts (`references/`) must never be applied ad-hoc in production.
2. **Backward Compatibility:** All migrations must support rolling deployment ("expand-contract" pattern). The preceding application release baseline must remain functional during migration rollout.
3. **Auditability & Zero PII Exposure:** Connection strings, passwords, OTPs, Aadhaar/PAN, and plaintext candidate contact data must never appear in migration scripts, log streams, or operational artifacts.

---

## 2. Pre-Deploy Backup Protocol

Before applying any migration to production SQL Server:

### 2.1 Full Pre-Deploy Snapshot Backup
Execute transactional backup with checksum and compression:
```sql
BACKUP DATABASE [IndiaWorksDb]
TO DISK = N'/var/opt/mssql/backups/IndiaWorksDb_pre_deploy_<YYYYMMDD_HHMMSS>.bak'
WITH FORMAT, INIT, COMPRESSION, CHECKSUM, STATS = 10;
GO

RESTORE VERIFYONLY
FROM DISK = N'/var/opt/mssql/backups/IndiaWorksDb_pre_deploy_<YYYYMMDD_HHMMSS>.bak'
WITH CHECKSUM;
GO
```

### 2.2 Point-in-Time Recovery Preparation
Ensure database recovery model is `FULL` and transaction log is backed up immediately prior to execution:
```sql
BACKUP LOG [IndiaWorksDb]
TO DISK = N'/var/opt/mssql/backups/IndiaWorksDb_pre_migration_log_<YYYYMMDD_HHMMSS>.trn'
WITH NOFORMAT, NOINIT, CHECKSUM;
GO
```

---

## 3. Migration Locking & Concurrency Control

To prevent multiple API instances or worker nodes from concurrently executing migrations:

### 3.1 Distributed Migration Application Lock
Use SQL Server application locks (`sp_getapplock`) at session scope:
```sql
DECLARE @LockResult INT;
EXEC @LockResult = sp_getapplock
    @Resource = 'IndiaWorks_EfCore_Migration_Lock',
    @LockMode = 'Exclusive',
    @LockOwner = 'Session',
    @LockTimeout = 60000; -- 60s timeout

IF @LockResult < 0
BEGIN
    THROW 51000, 'ERR_MIGRATION_LOCK_TIMEOUT: Another deployment runner holds the migration lock.', 1;
END;
GO
```

### 3.2 Lock Release Protocol
```sql
EXEC sp_releaseapplock
    @Resource = 'IndiaWorks_EfCore_Migration_Lock',
    @LockOwner = 'Session';
GO
```

---

## 4. Migration Execution Procedure

### 4.1 Idempotent Migration Script Generation (CI/CD Pipeline)
```bash
dotnet ef migrations script \
    --idempotent \
    --project src/backend/IndiaWorks.Infrastructure \
    --startup-project src/backend/IndiaWorks.Api \
    --output /artifacts/migrations/idempotent_bundle.sql
```

### 4.2 Script Application
Apply via pipeline runner authenticated with managed identity / least-privilege DDL credentials:
```bash
sqlcmd -S ${SQLSERVER_HOST} -d IndiaWorksDb -U ${MIGRATION_USER} -P ${MIGRATION_PASSWORD} -i /artifacts/migrations/idempotent_bundle.sql -b
```

---

## 5. Post-Migration Verification Queries

Execute the following verification queries to confirm structural and data integrity:

### 5.1 Migration Ledger Verification
Confirm the latest expected migration exists in `__EFMigrationsHistory`:
```sql
SELECT TOP 5 [MigrationId], [ProductVersion]
FROM [__EFMigrationsHistory]
ORDER BY [MigrationId] DESC;
```

### 5.2 Critical Domain Tables Presence & Row Counts
```sql
SELECT 
    t.name AS TableName,
    p.rows AS ApproxRowCount
FROM sys.tables t
JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0, 1)
WHERE t.name IN (
    'JobPostings', 
    'CandidateProfiles', 
    'Organisations', 
    'CandidateSearchProjections', 
    'CandidatePaywallEvents', 
    'MarketplaceReports', 
    'QueryPlanReviewLogs'
)
ORDER BY t.name;
```

### 5.3 Foreign Key & Constraint Integrity
```sql
SELECT 
    name AS BrokenConstraintName,
    OBJECT_NAME(parent_object_id) AS TableName
FROM sys.foreign_keys
WHERE is_disabled = 1 OR is_not_trusted = 1;
```

---

## 6. Rollback vs Forward-Fix Decision Matrix

| Failure Scenario | Severity | Recommended Action | Runbook Procedure |
| :--- | :--- | :--- | :--- |
| **Pre-migration lock timeout** | High | Abort deployment | Terminate zombie runner session, wait 2m, retry. |
| **Additive migration fails mid-script** | Critical | Rollback transaction | Idempotent transaction rolled back automatically; investigate DDL error. |
| **Non-breaking defect in new column/index** | Low / Medium | **Forward-Fix** | Keep database at current migration; deploy patch migration `IW8-xxx_Fix...`. Do not rollback. |
| **Severe regression / API downtime** | Critical | **Controlled Rollback** | Execute down-script to `PreviousBaselineMigration`; restore pre-migration application containers. |
| **Data corruption during migration** | Disaster | **Point-in-Time Restore** | Restore pre-deploy `.bak` and `.trn` logs to target point-in-time timestamp. |

### 6.1 Down-Script Generation Protocol
If down-migration is approved by Tech Lead:
```bash
dotnet ef migrations script <TargetMigrationId> <BaselineMigrationId> \
    --project src/backend/IndiaWorks.Infrastructure \
    --startup-project src/backend/IndiaWorks.Api \
    --output /artifacts/migrations/rollback_to_baseline.sql
```

---

## 7. Emergency Restore Procedure

If point-in-time restoration is required:
```sql
USE master;
ALTER DATABASE [IndiaWorksDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

RESTORE DATABASE [IndiaWorksDb]
FROM DISK = N'/var/opt/mssql/backups/IndiaWorksDb_pre_deploy_<TIMESTAMP>.bak'
WITH NORECOVERY, REPLACE;

RESTORE LOG [IndiaWorksDb]
FROM DISK = N'/var/opt/mssql/backups/IndiaWorksDb_pre_migration_log_<TIMESTAMP>.trn'
WITH RECOVERY, STOPAT = '<TARGET_ISO_UTC_TIME>';

ALTER DATABASE [IndiaWorksDb] SET MULTI_USER;
GO
```
