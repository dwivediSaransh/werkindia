# IW8-206: Create JobOffer entity and lifecycle service

Sprint: Sprint 10
Outcome: DONE

Created JobOffer domain entity, EF Core configuration, migration IW8_206_JobOfferEntity, application lifecycle service and repository with full testing and validation.

```json
{
  "story_id": "IW8-206",
  "outcome": "DONE",
  "summary": "Created JobOffer domain entity, EF Core configuration, migration IW8_206_JobOfferEntity, application lifecycle service and repository with full testing and validation.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\IJobOfferLifecycleRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\IJobOfferLifecycleService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\JobOfferLifecycleModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\JobOfferLifecycleService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E10\\JobOffer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E10\\JobOfferConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014204936_IW8_206_JobOfferEntity.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014204936_IW8_206_JobOfferEntity.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E10\\EfJobOfferLifecycleRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E10\\JobOfferLifecycleServiceTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E10\\JobOfferTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E10\\JobOfferModelConfigurationTests.cs"
  ],
  "verification": [
    "e44686ccef69: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'status']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/e44686ccef69.log",
    "427d748192cb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~JobOfferTests']; exit=0; ACs=['AC1', 'AC2', 'AC6']; output=verification/427d748192cb.log",
    "0527cab0822f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~JobOfferLifecycleServiceTests']; exit=0; ACs=['AC1', 'AC2', 'AC6', 'AC7']; output=verification/0527cab0822f.log",
    "5fd1e2b7b9f2: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~JobOfferModelConfigurationTests']; exit=0; ACs=['AC1', 'AC3', 'AC4', 'AC5', 'AC6']; output=verification/5fd1e2b7b9f2.log",
    "240d97a67025: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api', '--no-build']; exit=0; ACs=['AC1', 'AC3', 'AC5', 'AC6']; output=verification/240d97a67025.log",
    "ac714caff399: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release', '--no-restore']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/ac714caff399.log",
    "AC1: JobOffer entity created with application-link, status, proposed start date, expiry, and JSON validation, verified by domain tests (427d748192cb).",
    "AC2: JobOfferLifecycleService implements Create, Send, Accept, Decline, Withdraw, and UpdateTerms with authorization and tenancy checks verified by application tests (0527cab0822f).",
    "AC3: EF Core migration IW8_206_JobOfferEntity generated and confirmed present via migrations list (240d97a67025).",
    "AC4: Foreign keys and indexes verified with Restrict delete behavior via model configuration tests (5fd1e2b7b9f2).",
    "AC5: No parallel domain concepts or schema duplications introduced, builds cleanly across solution (ac714caff399).",
    "AC6: All domain, application, and model configuration tests passed cleanly (427d748192cb, 0527cab0822f, 5fd1e2b7b9f2).",
    "AC7: No sensitive credentials or personal contact details logged or exposed across service layer."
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
