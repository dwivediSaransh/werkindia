# Sprint 15 — Jobleu acquisition pilot

## Scope

Source candidates for selected Malad, Mumbai driver and domestic-helper jobs through Meta click-to-WhatsApp ads, Meta Instant Forms and Google Search ads. Collect employer hiring enquiries through a dedicated entry point. Use the existing Jobleu SQL Server model for verified accounts, organisations, jobs and applications. The acquisition store records leads, consent and attribution and links to those records after verification.

The [canonical backlog](../../backlog/IndiaWorks_Master_Backlog.csv) owns statuses and dependency readiness. The [sprint view](backlog.csv) is generated from it. Hermes follows the repo-wide ordering and processes one ready story per run. The existing release, provider and spend approvals govern activation.

## Stories

| Story | Junior deliverable |
| --- | --- |
| [IW8-285](agent-packages/IW8-285.md) | Shared SQL lead, consent and attribution contract with idempotent receipts. |
| [IW8-286](agent-packages/IW8-286.md) | Job-specific mobile landing, interest capture and canonical application path. |
| [IW8-287](agent-packages/IW8-287.md) | Employer enquiry intake, support ownership and verified onboarding. |
| [IW8-288](agent-packages/IW8-288.md) | Click-to-WhatsApp inbound lead routing and official webhook integration. |
| [IW8-289](agent-packages/IW8-289.md) | Meta Instant Form intake with signed delivery, deduplication and consent checks. |
| [IW8-290](agent-packages/IW8-290.md) | Google Search campaign entry and conversion tracking from durable intake. |
| [IW8-291](agent-packages/IW8-291.md) | Growth funnel, first-response queue, retry and opt-out handling. |
| [IW8-292](agent-packages/IW8-292.md) | Controlled pilot rehearsal, campaign approval and performance readback. |

## Ownership and pilot order

- Product confirms the active jobs, accurate pay and requirements, and who can handle employer enquiries.
- Privacy and Support approve the intake notices, separate marketing preferences, retention period, approved CRM roles and first-response target.
- The growth owner supplies approved Meta, WhatsApp and Google access through protected configuration. The growth owner reviews applicable employment advertising rules and approves promotion copy, destination, spend, pause conditions and duration before paid traffic.
- Verify a job-specific WhatsApp pilot first, then enable Meta Instant Form and Google traffic as their individual stories qualify. Count persisted eligible leads and linked applications, with separate reporting for employer enquiries.
- Candidate interest, a verified candidate account and an application have separate records. Employer enquiries lead through normal verified onboarding and permissions. Use aggregated analytics by default and keep personal data out of ad and analytics payloads.

## Exit evidence

Record reproducible UI, API and SQL checks for each enabled channel, including source mapping, repeated delivery, closed jobs, scope denial, recovery and opt-out. Attach only redacted results to the owning story and any release or campaign decision. Paid traffic starts with a verified production target, current job links, approved spend and staffed follow-up.
