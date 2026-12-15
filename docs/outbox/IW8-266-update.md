# IW8-266: Configure production CORS, security headers and HTTPS/HSTS

Sprint: Sprint 14
Outcome: DONE

Configured production CORS with explicit origins and no wildcard credentials, baseline Content-Security-Policy and security headers middleware, and HSTS outside local development with full test suite coverage.

```json
{
  "story_id": "IW8-266",
  "outcome": "DONE",
  "summary": "Configured production CORS with explicit origins and no wildcard credentials, baseline Content-Security-Policy and security headers middleware, and HSTS outside local development with full test suite coverage.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\cron\\tests\\inspect_story.py",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Security\\SecurityHeadersMiddleware.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Security\\SecurityServiceCollectionExtensions.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Security\\ProductionSecurityIntegrationTests.cs"
  ],
  "verification": [
    "a150f718bcf6: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '--filter', 'FullyQualifiedName~ProductionSecurityIntegrationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/a150f718bcf6.log",
    "AC1: Configured explicit origins, credentials allowed, wildcard prohibited, baseline CSP, security headers, and HSTS enabled outside Development.",
    "AC2: Integrated cleanly into ASP.NET Core DI and middleware pipeline in Program.cs without introducing parallel architecture.",
    "AC3: Follows standard HTTP status codes and CORS error rejection for unauthorized origins.",
    "AC4: Added 5 automated integration tests in ProductionSecurityIntegrationTests covering CSP baseline, explicit CORS origins, wildcard prevention, unauthorized origin rejection, and HSTS in production.",
    "AC5: No sensitive tokens, OTPs, or PII are logged; server and X-Powered-By headers are stripped."
  ],
  "known_gaps": [],
  "blocker": null,
  "notes": [
    "Host-generated inventory, proof records and outbox handoff."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": false
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
