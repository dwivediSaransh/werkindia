# Deployment and Rollback Operations Guide

## 1. Scope and Architecture Alignment

This guide documents operational practices for deploying the IndiaWorks modular monolith (.NET 10, HotChocolate GraphQL, EF Core, Angular standalone web).

### 2. Deployment Order Authority
1. Database schema migrations (EF Core code-first).
2. Backend API service (`IndiaWorks.Api`).
3. Frontend web assets (`src/web`).
4. Background asynchronous workers (`IndiaWorks.Workers`).

### 3. Secret Management Principles
- Strictly zero credentials, passwords, or connection strings checked into source control.
- Configuration injected via Azure Key Vault, AWS Secrets Manager, or strongly typed environment variables.
- Application logs must never write raw OTPs, JWT tokens, Aadhaar, PAN, or unmasked candidate contact details.

### 4. Zero-Downtime Deployment
- All database migrations must be non-destructive and backward-compatible.
- Blue/green or rolling restart slot swaps are required for API and Worker containers.
- Rollback triggers (HTTP 5xx > 2%, P95 latency > 1500ms) mandate immediate fallback to the previous slot.
