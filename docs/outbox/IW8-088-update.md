# IW8-088: Create JobInterviewWindow entity

Sprint: Sprint 4
Outcome: DONE

IW8-088 JobInterviewWindow entity implemented: InterviewType enum (InPerson/Virtual/Phone/Hybrid), time window (DateOnly + TimeOnly), geography/address (GeographyId FK + address lines + postal code), instructions text, AddressVisibility enum (Public/OrganisationOnly/Hidden). Build 0w/0e. 4/4 new tests pass, 274/275 domain tests pass (1 pre-existing unrelated failure). Migration 20261007123036_IW8-088_JobInterviewWindow generated as Pending.

```json
{
  "story_id": "IW8-088",
  "outcome": "DONE",
  "summary": "IW8-088 JobInterviewWindow entity implemented: InterviewType enum (InPerson/Virtual/Phone/Hybrid), time window (DateOnly + TimeOnly), geography/address (GeographyId FK + address lines + postal code), instructions text, AddressVisibility enum (Public/OrganisationOnly/Hidden). Build 0w/0e. 4/4 new tests pass, 274/275 domain tests pass (1 pre-existing unrelated failure). Migration 20261007123036_IW8-088_JobInterviewWindow generated as Pending.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\AddressVisibility.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\InterviewType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobInterviewWindow.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobInterviewWindowConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007123036_IW8-088_JobInterviewWindow.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007123036_IW8-088_JobInterviewWindow.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E05\\JobInterviewWindowTests.cs"
  ],
  "verification": [
    "7167a42f33c7: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~JobInterviewWindow']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/7167a42f33c7.log",
    "687fc8c0cc68: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~JobInterviewWindow']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/687fc8c0cc68.log",
    "8d5197e1bb6e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~JobInterviewWindow']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/8d5197e1bb6e.log",
    "AC1: JobInterviewWindow entity created with InterviewType enum, DateOnly interview date, TimeOnly window start/end, GeographyId FK + address lines + postal code, Instructions string, AddressVisibility enum",
    "AC2: Create factory method with all parameters tested; 4/4 JobInterviewWindow tests pass (Create_SetsProperties, Create_DefaultsAddressVisibility, Update_SetsProperties, Create_TrimsWhitespace)",
    "AC3: Migration 20261007123036_IW8-088_JobInterviewWindow generated and listed via 'dotnet ef migrations list' as Pending; creates JobInterviewWindows table with FK to JobPostings (Cascade) and Geographies (Restrict)",
    "AC4: Migration defines FK constraints with appropriate delete behaviors: JobPostingId Cascade, GeographyId Restrict; AddressVisibility defaults to OrganisationOnly",
    "AC5: Uses existing E05 domain slice pattern; no parallel concepts - InterviewType and AddressVisibility are new enums scoped to this entity only",
    "AC6: dotnet build IndiaWorks.slnx -c Release: 0w/0e; dotnet test JobInterviewWindow filter: 4/4 passed; full domain suite: 274/275 pass (1 pre-existing ApiCompositionRootTests failure)",
    "AC7: Entity contains no OTP/token/contact/identity fields; tests use only Guids and value types; no sensitive data in logs"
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
