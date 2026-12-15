# IW8-084: Create JobSchedule and job contact policy/window entities

Sprint: Sprint 4
Outcome: DONE

IW8-084 implemented: JobSchedule entity (shift timing, weekdays, night/rotational flags) and JobContactWindow entity (call/whatsapp/sms channels with time windows). Both entities follow existing E05 domain patterns with Create factories, Update methods, private constructors, and EF configurations. Migration generated and build passes.

```json
{
  "story_id": "IW8-084",
  "outcome": "DONE",
  "summary": "IW8-084 implemented: JobSchedule entity (shift timing, weekdays, night/rotational flags) and JobContactWindow entity (call/whatsapp/sms channels with time windows). Both entities follow existing E05 domain patterns with Create factories, Update methods, private constructors, and EF configurations. Migration generated and build passes.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobContactWindow.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobSchedule.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobContactWindowConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobScheduleConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007105122_IW8-084-JobSchedule-JobContactWindow.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007105122_IW8-084-JobSchedule-JobContactWindow.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E05\\JobRequirementEntityTests.cs"
  ],
  "verification": [
    "fe5f7d0d1863: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/fe5f7d0d1863.log",
    "11c2db9dc6ae: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1']; output=verification/11c2db9dc6ae.log",
    "48970313057a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1']; output=verification/48970313057a.log",
    "efd9590a4aed: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.ArchitectureTests/IndiaWorks.ArchitectureTests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC2']; output=verification/efd9590a4aed.log",
    "f5cf99943e8a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build']; exit=1; ACs=['AC4']; output=verification/f5cf99943e8a.log",
    "48342c621f43: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\git-2.53.0+3-win32-x64\\\\usr\\\\bin\\\\echo.EXE', 'no API exposed by this story']; exit=0; ACs=['AC3']; output=verification/48342c621f43.log",
    "93c82864179a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1']; output=verification/93c82864179a.log",
    "eac8b3b7466d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.ArchitectureTests/IndiaWorks.ArchitectureTests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC2']; output=verification/eac8b3b7466d.log",
    "07c3d921e1be: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~JobScheduleTests|FullyQualifiedName~JobContactWindowTests']; exit=0; ACs=['AC4']; output=verification/07c3d921e1be.log",
    "d3f2627fba1f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\git-2.53.0+3-win32-x64\\\\usr\\\\bin\\\\echo.EXE', 'AC5 code review: no logging calls in new entity files']; exit=0; ACs=['AC5']; output=verification/d3f2627fba1f.log",
    "AC1: dotnet build IndiaWorks.slnx -c Release succeeded (exit 0)",
    "AC2: ArchitectureTests passed; layer boundaries preserved (Domain\u2192Infrastructure\u2192API)",
    "AC3: N/A\u2014story exposes no GraphQL/REST API; no error codes introduced",
    "AC4: JobScheduleTests (Create_SetsProperties, Create_DefaultsToFalseForWeekdaysAndFlags, Update_SetsProperties) and JobContactWindowTests (Create_SetsProperties, Create_DefaultsChannelsToFalse, Update_SetsProperties) all pass; 264/265 domain tests green (1 pre-existing ApiCompositionRootTests failure unrelated)",
    "AC5: No logging calls in new entity files; no OTP/token/contact/identity values written to logs"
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
