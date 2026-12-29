# Sprint 15 — Jobleu India revenue and acquisition pilot

## Scope

Source candidates for selected Malad, Mumbai driver and domestic-helper jobs through Meta click-to-WhatsApp ads, Meta Instant Forms and Google Search ads. Collect employer hiring enquiries through a dedicated entry point. Use the existing Jobleu SQL Server model for verified accounts, organisations, jobs and applications. The acquisition store records leads, consent and attribution and links to those records after verification.

Initial revenue comes from verified employers using the existing paid Starter path. The team assists an employer from a real hiring need through the approved INR quote, captured payment, entitlement and first paid job action. Candidate acquisition helps fill those jobs. New countries and partner integrations qualify on their own milestones.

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
| [IW8-292](agent-packages/IW8-292.md) | Controlled campaign rehearsal and paid-employer performance readback. |
| [IW8-293](agent-packages/IW8-293.md) | First paid India employer activation using the current Starter checkout. |
| [IW8-294](agent-packages/IW8-294.md) | Shared market contracts and a synthetic second-country SQL and currency rehearsal. |
| [IW8-295](agent-packages/IW8-295.md) | Read-only, versioned vendor API pilot with explicit access and job scopes. |

## Ownership and pilot order

- Product confirms the active jobs, accurate pay and requirements, and who can handle employer enquiries.
- Privacy and Support approve the intake notices, separate marketing preferences, retention period, approved CRM roles and first-response target.
- The growth owner supplies approved Meta, WhatsApp and Google access through protected configuration. The growth owner reviews applicable employment advertising rules and approves promotion copy, destination, spend, pause conditions and duration before paid traffic.
- Before increasing paid traffic, demonstrate the current Starter quote, verified capture, one durable entitlement and the first paid employer action. Reuse the existing plan and Razorpay implementation.
- Verify a job-specific WhatsApp pilot first, then enable Meta Instant Form and Google traffic as their individual stories qualify. Track enquiry → verified employer → checkout → activated paid employer → first paid posting separately from candidate lead → verified candidate → application → interview or offer.
- Evaluate actual campaign cost per qualified lead and by activated employer where spend is recorded. Reconcile gross captured receipts and refunds by currency. Use those results and support capacity to decide whether to increase spend.
- Candidate interest, a verified candidate account and an application have separate records. Employer enquiries lead through normal verified onboarding and permissions. Use aggregated analytics by default and keep personal data out of ad and analytics payloads.

## Expansion boundaries

- India is the only enabled launch market. Associate durable facts with canonical Geography and the appropriate job or billing market. Qualify country-specific identity, currency, provider, consent and regional rules before enabling another market.
- Preserve the typed product GraphQL and session contracts for future Android and iOS apps. Keep a working canonical HTTPS share link and browser fallback.
- Restrict the first vendor integration to scoped published-job metadata. Version the contract, share the same application rules, revoke vendor access independently and keep contacts and billing out of the response.
- Apply SOLID, DRY and KISS in the modular monolith. Prefer existing use cases and provider ports, typed configuration, bounded queries and measured changes.

## Exit evidence

Record reproducible UI, API and SQL checks for each enabled channel, including source mapping, repeated delivery, closed jobs, scope denial, recovery and opt-out. Attach only redacted results to the owning story and any release or campaign decision. Paid traffic starts with a verified production target, current job links, approved spend and staffed follow-up.
