using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E10;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly Guid actor = Guid.NewGuid();
    private readonly TestMemberships memberships = new();
    private static readonly FakeJobApplicantsQueryRepository _fakeRepo = new();
    private static readonly FakeAccessStateRepository _fakeAccessRepo = new();
    private static readonly FakeRecruitingCrmRepository _fakeCrmRepo = new();

    public ExposeGraphQLTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;"
                });
            });
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IndiaWorks.Application.Features.E02.Implement.IOrganisationMembershipRepository>(memberships);
                services.AddScoped<IJobApplicantsQueryRepository>(_ => _fakeRepo);
                services.AddScoped<IOrganisationCommercialAccessStateRepository>(_ => _fakeAccessRepo);
                services.AddScoped<IRecruitingRelationshipStageRepository>(_ => _fakeCrmRepo);
                services.AddScoped<IRecruiterOwnerAssignmentRepository>(_ => _fakeCrmRepo);
                services.AddScoped<IEmployerCandidateNotesRepository>(_ => _fakeCrmRepo);
                services.AddScoped<IEmployerCandidateTagsRepository>(_ => _fakeCrmRepo);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, actor);
    }

    [Fact]
    public async Task JobApplicantsV7_HappyPath_ReturnsConnectionWithEdgesPageInfoAndAccessStatus()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        memberships.Allow(orgId, actor);
        _fakeCrmRepo.Memberships[(orgId, actor)] = OrganisationMembership.Create(orgId, actor, OrganisationRole.Recruiter);
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgId, "Security Guard", "Security Guard Description", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _fakeRepo.JobPostings[jobId] = job;

        var candidateId = Guid.NewGuid();
        var userAccountId = Guid.NewGuid();
        var candidate = CandidateProfile.Create(userAccountId, "Ramesh Kumar");
        typeof(CandidateProfile).GetProperty(nameof(CandidateProfile.Id))?.SetValue(candidate, candidateId);

        var app = CandidateApplication.Create(candidateId, jobId);
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.CandidateProfile))?.SetValue(app, candidate);
        _fakeRepo.Applications.Add(app);

        // Access state: 5 free, 1 used => 4 remaining
        var accessState = OrganisationCommercialAccessState.Create(orgId, 5, ResetCadence.Monthly);
        accessState.IncrementUsed();
        _fakeAccessRepo.AccessStates[orgId] = accessState;

        var query = new
        {
            query = $@"query {{
                jobApplicantsV7(
                    organisationId: ""{orgId}"",
                    jobPostingId: ""{jobId}"",
                    first: 10
                ) {{
                    totalCount
                    pageInfo {{
                        hasNextPage
                        hasPreviousPage
                        startCursor
                        endCursor
                    }}
                    accessStatus {{
                        freeLimit
                        freeUsed
                        freeRemaining
                        paywallActive
                        paidAccessActive
                    }}
                    edges {{
                        cursor
                        applicationId
                        status
                        candidate {{
                            id
                            displayName
                            alreadyUnlocked
                            contactPhone
                            contactEmail
                            relationshipStage
                            notesCount
                            tags
                        }}
                    }}
                }}
            }}"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", query);

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out var errors), errors.ToString());

        var data = content.GetProperty("data").GetProperty("jobApplicantsV7");
        Assert.Equal(1, data.GetProperty("totalCount").GetInt32());

        var accessStatus = data.GetProperty("accessStatus");
        Assert.Equal(5, accessStatus.GetProperty("freeLimit").GetInt32());
        Assert.Equal(1, accessStatus.GetProperty("freeUsed").GetInt32());
        Assert.Equal(4, accessStatus.GetProperty("freeRemaining").GetInt32());
        Assert.False(accessStatus.GetProperty("paywallActive").GetBoolean());

        var edges = data.GetProperty("edges");
        Assert.Equal(1, edges.GetArrayLength());

        var firstEdge = edges[0];
        Assert.Equal(app.Id.ToString(), firstEdge.GetProperty("applicationId").GetString());

        var candidateObj = firstEdge.GetProperty("candidate");
        Assert.Equal(candidateId.ToString(), candidateObj.GetProperty("id").GetString());
        // Unlocked is false => contact info masked
        Assert.False(candidateObj.GetProperty("alreadyUnlocked").GetBoolean());
        Assert.StartsWith("Candidate ", candidateObj.GetProperty("displayName").GetString());
        Assert.Equal(JsonValueKind.Null, candidateObj.GetProperty("contactPhone").ValueKind);
    }

    [Fact]
    public async Task JobApplicantsV7_EmptyOrganisationId_ReturnsForbidden()
    {
        // Arrange
        var query = new
        {
            query = @"query {
                jobApplicantsV7(
                    organisationId: ""00000000-0000-0000-0000-000000000000"",
                    jobPostingId: ""00000000-0000-0000-0000-000000000001""
                ) {
                    totalCount
                }
            }"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", query);

        // Assert
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out var errors));
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("FORBIDDEN", code);
    }

    [Fact]
    public async Task JobApplicantsV7_JobNotFound_ReturnsErrorCode()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        memberships.Allow(orgId, actor);
        _fakeCrmRepo.Memberships[(orgId, actor)] = OrganisationMembership.Create(orgId, actor, OrganisationRole.Recruiter);
        var missingJobId = Guid.NewGuid();
        var query = new
        {
            query = $@"query {{
                jobApplicantsV7(
                    organisationId: ""{orgId}"",
                    jobPostingId: ""{missingJobId}""
                ) {{
                    totalCount
                }}
            }}"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", query);

        // Assert
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out var errors));
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("JOB_NOT_FOUND", code);
    }

    [Fact]
    public async Task JobApplicantsV7_TenancyIsolation_ForbiddenWhenOrgMismatch()
    {
        // Arrange
        var orgOwner = Guid.NewGuid();
        memberships.Allow(orgOwner, actor);
        var otherOrg = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgOwner, "Forklift Driver", "Warehouse", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _fakeRepo.JobPostings[jobId] = job;

        var query = new
        {
            query = $@"query {{
                jobApplicantsV7(
                    organisationId: ""{otherOrg}"",
                    jobPostingId: ""{jobId}""
                ) {{
                    totalCount
                }}
            }}"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", query);

        // Assert
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out var errors));
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("FORBIDDEN", code);
    }

    [Fact]
    public async Task UpsertEmployerCandidateStage_Mutation_UpdatesStageAndReturnsPayload()
    {
        var orgId = Guid.NewGuid();
        memberships.Allow(orgId, actor);
        _fakeCrmRepo.Memberships[(orgId, actor)] = OrganisationMembership.Create(orgId, actor, OrganisationRole.Recruiter);
        var candidateId = Guid.NewGuid();
        _fakeCrmRepo.ExistingCandidates.Add(candidateId);

        var mutation = new
        {
            query = $@"mutation {{
                upsertEmployerCandidateStage(input: {{
                    organisationId: ""{orgId}"",
                    candidateProfileId: ""{candidateId}"",
                    stage: ""SCREENING"",
                    source: ""SEARCH""
                }}) {{
                    organisationId
                    candidateProfileId
                    stage
                    source
                }}
            }}"
        };

        var response = await _client.PostAsJsonAsync("/graphql", mutation);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out var errors), errors.ToString());

        var data = content.GetProperty("data").GetProperty("upsertEmployerCandidateStage");
        Assert.Equal(orgId.ToString(), data.GetProperty("organisationId").GetString());
        Assert.Equal(candidateId.ToString(), data.GetProperty("candidateProfileId").GetString());
        Assert.Equal("SCREENING", data.GetProperty("stage").GetString());
        Assert.Equal("SEARCH", data.GetProperty("source").GetString());
    }

    [Fact]
    public async Task AssignEmployerCandidateOwner_Mutation_SetsOwner()
    {
        var orgId = Guid.NewGuid();
        memberships.Allow(orgId, actor);
        _fakeCrmRepo.Memberships[(orgId, actor)] = OrganisationMembership.Create(orgId, actor, OrganisationRole.Recruiter);
        var candidateId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        _fakeCrmRepo.ExistingCandidates.Add(candidateId);
        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.New, RelationshipSource.Application);
        _fakeCrmRepo.AddRelationship(rel);
        _fakeCrmRepo.Memberships[(orgId, ownerId)] = OrganisationMembership.Create(orgId, ownerId, OrganisationRole.Recruiter);

        var mutation = new
        {
            query = $@"mutation {{
                assignEmployerCandidateOwner(
                    organisationId: ""{orgId}"",
                    candidateProfileId: ""{candidateId}"",
                    ownerUserAccountId: ""{ownerId}""
                ) {{
                    organisationId
                    candidateProfileId
                    ownerUserAccountId
                }}
            }}"
        };

        var response = await _client.PostAsJsonAsync("/graphql", mutation);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out var errors), errors.ToString());

        var data = content.GetProperty("data").GetProperty("assignEmployerCandidateOwner");
        Assert.Equal(ownerId.ToString(), data.GetProperty("ownerUserAccountId").GetString());
    }

    [Fact]
    public async Task AddEmployerCandidateNote_Mutation_AddsNote()
    {
        var orgId = Guid.NewGuid();
        memberships.Allow(orgId, actor);
        _fakeCrmRepo.Memberships[(orgId, actor)] = OrganisationMembership.Create(orgId, actor, OrganisationRole.Recruiter);
        var candidateId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.New, RelationshipSource.Application);
        _fakeCrmRepo.AddRelationship(rel);
        _fakeCrmRepo.Memberships[(orgId, authorId)] = OrganisationMembership.Create(orgId, authorId, OrganisationRole.Recruiter);

        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        memberships.Allow(orgId, authorId);
        request.Headers.Authorization = TestIdentity.Authorization(_factory, authorId);
        request.Content = JsonContent.Create(new
        {
            query = $@"mutation {{
                addEmployerCandidateNote(
                    relationshipId: ""{rel.Id}"",
                    note: ""Great candidate for senior role""
                ) {{
                    id
                    relationshipId
                    note
                    authorUserAccountId
                }}
            }}"
        });

        var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out var errors), errors.ToString());

        var data = content.GetProperty("data").GetProperty("addEmployerCandidateNote");
        Assert.Equal(rel.Id.ToString(), data.GetProperty("relationshipId").GetString());
        Assert.Equal("Great candidate for senior role", data.GetProperty("note").GetString());
        Assert.Equal(authorId.ToString(), data.GetProperty("authorUserAccountId").GetString());
    }

    [Fact]
    public async Task TagsAndRelationship_LifecycleMutationsAndQueries_WorkSuccessfully()
    {
        var orgId = Guid.NewGuid();
        memberships.Allow(orgId, actor);
        _fakeCrmRepo.Memberships[(orgId, actor)] = OrganisationMembership.Create(orgId, actor, OrganisationRole.Recruiter);
        var candidateId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening, RelationshipSource.Search);
        _fakeCrmRepo.AddRelationship(rel);
        _fakeCrmRepo.Memberships[(orgId, userId)] = OrganisationMembership.Create(orgId, userId, OrganisationRole.Recruiter);

        // 1. Add tag
        var addTagMsg = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        memberships.Allow(orgId, userId);
        addTagMsg.Headers.Authorization = TestIdentity.Authorization(_factory, userId);
        addTagMsg.Content = JsonContent.Create(new
        {
            query = $@"mutation {{
                addEmployerCandidateTag(
                    organisationId: ""{orgId}"",
                    name: ""TopTalent""
                ) {{
                    id
                    name
                    organisationId
                }}
            }}"
        });

        var addTagRes = await _client.SendAsync(addTagMsg);
        addTagRes.EnsureSuccessStatusCode();
        var addTagJson = await addTagRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(addTagJson.TryGetProperty("errors", out var tagErrors), tagErrors.ToString());

        var tagId = addTagJson.GetProperty("data").GetProperty("addEmployerCandidateTag").GetProperty("id").GetString()!;

        // 2. Query tags
        var listTagsQuery = new
        {
            query = $@"query {{
                employerCandidateTags(organisationId: ""{orgId}"") {{
                    id
                    name
                }}
            }}"
        };
        var listTagsRes = await _client.PostAsJsonAsync("/graphql", listTagsQuery);
        listTagsRes.EnsureSuccessStatusCode();
        var listTagsJson = await listTagsRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(listTagsJson.TryGetProperty("errors", out var listErrors), listErrors.ToString());
        var tagsArray = listTagsJson.GetProperty("data").GetProperty("employerCandidateTags");
        Assert.True(tagsArray.GetArrayLength() >= 1);

        // 3. Tag candidate
        var tagCandidateMsg = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        memberships.Allow(orgId, userId);
        tagCandidateMsg.Headers.Authorization = TestIdentity.Authorization(_factory, userId);
        tagCandidateMsg.Content = JsonContent.Create(new
        {
            query = $@"mutation {{
                tagEmployerCandidate(
                    relationshipId: ""{rel.Id}"",
                    tagId: ""{tagId}""
                ) {{
                    id
                    tags {{
                        id
                        name
                    }}
                }}
            }}"
        });
        var tagCandidateRes = await _client.SendAsync(tagCandidateMsg);
        tagCandidateRes.EnsureSuccessStatusCode();
        var tagCandidateJson = await tagCandidateRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(tagCandidateJson.TryGetProperty("errors", out var tagCandErrors), tagCandErrors.ToString());
        var assignedTags = tagCandidateJson.GetProperty("data").GetProperty("tagEmployerCandidate").GetProperty("tags");
        Assert.Equal(1, assignedTags.GetArrayLength());
        Assert.Equal("TopTalent", assignedTags[0].GetProperty("name").GetString());

        // 4. Query relationship
        var relQuery = new
        {
            query = $@"query {{
                employerCandidateRelationship(
                    organisationId: ""{orgId}"",
                    candidateProfileId: ""{candidateId}""
                ) {{
                    id
                    stage
                    source
                    tags {{
                        name
                    }}
                }}
            }}"
        };
        var relRes = await _client.PostAsJsonAsync("/graphql", relQuery);
        relRes.EnsureSuccessStatusCode();
        var relJson = await relRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(relJson.TryGetProperty("errors", out var relErrors), relErrors.ToString());
        var relData = relJson.GetProperty("data").GetProperty("employerCandidateRelationship");
        Assert.Equal("SCREENING", relData.GetProperty("stage").GetString());
        Assert.Equal(1, relData.GetProperty("tags").GetArrayLength());

        // 5. Untag candidate
        var untagMsg = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        memberships.Allow(orgId, userId);
        untagMsg.Headers.Authorization = TestIdentity.Authorization(_factory, userId);
        untagMsg.Content = JsonContent.Create(new
        {
            query = $@"mutation {{
                untagEmployerCandidate(
                    relationshipId: ""{rel.Id}"",
                    tagId: ""{tagId}""
                ) {{
                    id
                    tags {{
                        id
                    }}
                }}
            }}"
        });
        var untagRes = await _client.SendAsync(untagMsg);
        untagRes.EnsureSuccessStatusCode();
        var untagJson = await untagRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(untagJson.TryGetProperty("errors", out var untagErrors), untagErrors.ToString());
        var remainingTags = untagJson.GetProperty("data").GetProperty("untagEmployerCandidate").GetProperty("tags");
        Assert.Equal(0, remainingTags.GetArrayLength());
    }

    private sealed class FakeJobApplicantsQueryRepository : IJobApplicantsQueryRepository
    {
        public readonly Dictionary<Guid, JobPosting> JobPostings = new();
        public readonly List<CandidateApplication> Applications = new();
        public readonly HashSet<(Guid OrgId, Guid CandidateId)> Unlocks = new();
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> Relationships = new();
        public readonly Dictionary<Guid, (string? Phone, string? Email)> UserContacts = new();

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            JobPostings.TryGetValue(jobPostingId, out var job);
            return Task.FromResult(job);
        }

        public Task<int> CountApplicationsByJobAsync(
            Guid jobPostingId,
            string? status = null,
            string? stage = null,
            Guid? organisationId = null,
            CancellationToken ct = default)
        {
            var apps = Applications.Where(a => a.JobPostingId == jobPostingId);
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApplicationStatus>(status, true, out var appStatus))
            {
                apps = apps.Where(a => a.Status == appStatus);
            }
            if (!string.IsNullOrWhiteSpace(stage) && organisationId.HasValue)
            {
                apps = apps.Where(a =>
                {
                    Relationships.TryGetValue((organisationId.Value, a.CandidateProfileId), out var rel);
                    var relStage = rel?.Stage ?? RelationshipStage.New;
                    return string.Equals(relStage, stage, StringComparison.OrdinalIgnoreCase);
                });
            }
            return Task.FromResult(apps.Count());
        }

        public Task<IReadOnlyList<CandidateApplication>> GetApplicationsByJobAsync(
            Guid jobPostingId,
            int skip,
            int take,
            string? status = null,
            string? stage = null,
            Guid? organisationId = null,
            CancellationToken ct = default)
        {
            var apps = Applications.Where(a => a.JobPostingId == jobPostingId);
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApplicationStatus>(status, true, out var appStatus))
            {
                apps = apps.Where(a => a.Status == appStatus);
            }
            if (!string.IsNullOrWhiteSpace(stage) && organisationId.HasValue)
            {
                apps = apps.Where(a =>
                {
                    Relationships.TryGetValue((organisationId.Value, a.CandidateProfileId), out var rel);
                    var relStage = rel?.Stage ?? RelationshipStage.New;
                    return string.Equals(relStage, stage, StringComparison.OrdinalIgnoreCase);
                });
            }

            IReadOnlyList<CandidateApplication> list = apps
                .OrderByDescending(a => a.AppliedAt)
                .Skip(skip)
                .Take(take)
                .ToList();

            return Task.FromResult(list);
        }

        public Task<IReadOnlySet<Guid>> GetUnlockedCandidateIdsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default)
        {
            var set = new HashSet<Guid>();
            foreach (var cid in candidateProfileIds)
            {
                if (Unlocks.Contains((organisationId, cid)))
                {
                    set.Add(cid);
                }
            }
            return Task.FromResult<IReadOnlySet<Guid>>(set);
        }

        public Task<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>> GetRelationshipsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default)
        {
            var dict = new Dictionary<Guid, EmployerCandidateRelationship>();
            foreach (var cid in candidateProfileIds)
            {
                if (Relationships.TryGetValue((organisationId, cid), out var rel))
                {
                    dict[cid] = rel;
                }
            }
            return Task.FromResult<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>>(dict);
        }

        public Task<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>> GetUserContactDetailsAsync(IEnumerable<Guid> userAccountIds, CancellationToken ct = default)
        {
            var dict = new Dictionary<Guid, (string? Phone, string? Email)>();
            foreach (var uid in userAccountIds)
            {
                if (UserContacts.TryGetValue(uid, out var contact))
                {
                    dict[uid] = contact;
                }
            }
            return Task.FromResult<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>>(dict);
        }
    }

    private sealed class FakeAccessStateRepository : IOrganisationCommercialAccessStateRepository
    {
        public Task<OrganisationCommercialAccessState> InitializeLifetimeAllowanceAsync(Guid organisationId, CancellationToken ct)
            => throw new NotSupportedException();

        public readonly Dictionary<Guid, OrganisationCommercialAccessState> AccessStates = new();

        public Task<OrganisationCommercialAccessState?> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            AccessStates.TryGetValue(organisationId, out var state);
            return Task.FromResult(state);
        }

        public Task AddAsync(OrganisationCommercialAccessState accessState, CancellationToken cancellationToken = default)
        {
            AccessStates[accessState.OrganisationId] = accessState;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(OrganisationCommercialAccessState accessState, CancellationToken cancellationToken = default)
        {
            AccessStates[accessState.OrganisationId] = accessState;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRecruitingCrmRepository :
        IRecruitingRelationshipStageRepository,
        IRecruiterOwnerAssignmentRepository,
        IEmployerCandidateNotesRepository,
        IEmployerCandidateTagsRepository
    {
        public readonly Dictionary<Guid, EmployerCandidateRelationship> RelationshipsById = new();
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> Relationships = new();
        public readonly HashSet<Guid> ExistingCandidates = new();
        public readonly Dictionary<Guid, JobPosting> JobPostings = new();
        public readonly Dictionary<(Guid OrgId, Guid UserId), OrganisationMembership> Memberships = new();
        public readonly Dictionary<Guid, EmployerCandidateTag> Tags = new();
        public readonly List<EmployerCandidateNote> Notes = new();
        public readonly List<EmployerCandidateTagAssignment> TagAssignments = new();

        public void AddRelationship(EmployerCandidateRelationship rel)
        {
            RelationshipsById[rel.Id] = rel;
            Relationships[(rel.OrganisationId, rel.CandidateProfileId)] = rel;
        }

        // IRecruitingRelationshipStageRepository
        public Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
        {
            Relationships.TryGetValue((organisationId, candidateProfileId), out var rel);
            return Task.FromResult(rel);
        }

        public Task<bool> CandidateExistsAsync(Guid candidateProfileId, CancellationToken ct = default)
        {
            return Task.FromResult(ExistingCandidates.Contains(candidateProfileId) || Relationships.Any(r => r.Key.CandidateId == candidateProfileId));
        }

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            JobPostings.TryGetValue(jobPostingId, out var job);
            return Task.FromResult(job);
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            return Task.FromResult(Memberships.ContainsKey((organisationId, userAccountId)));
        }

        public Task SaveRelationshipAsync(EmployerCandidateRelationship relationship, bool isNew, CancellationToken ct = default)
        {
            AddRelationship(relationship);
            return Task.CompletedTask;
        }

        // IRecruiterOwnerAssignmentRepository
        public Task<OrganisationMembership?> GetMembershipAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            Memberships.TryGetValue((organisationId, userAccountId), out var m);
            return Task.FromResult(m);
        }

        public Task<IReadOnlyList<EmployerCandidateRelationship>> GetRelationshipsByOwnerAsync(Guid organisationId, Guid ownerUserAccountId, CancellationToken ct = default)
        {
            IReadOnlyList<EmployerCandidateRelationship> list = Relationships.Values
                .Where(r => r.OrganisationId == organisationId && r.OwnerUserAccountId == ownerUserAccountId)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveRelationshipAsync(EmployerCandidateRelationship relationship, CancellationToken ct = default)
        {
            AddRelationship(relationship);
            return Task.CompletedTask;
        }

        public Task SaveRelationshipsAsync(IEnumerable<EmployerCandidateRelationship> relationships, CancellationToken ct = default)
        {
            foreach (var r in relationships)
            {
                AddRelationship(r);
            }
            return Task.CompletedTask;
        }

        // IEmployerCandidateNotesRepository
        public Task<EmployerCandidateRelationship?> GetRelationshipByIdAsync(Guid relationshipId, CancellationToken ct = default)
        {
            RelationshipsById.TryGetValue(relationshipId, out var rel);
            return Task.FromResult(rel);
        }

        public Task<IReadOnlyList<EmployerCandidateNote>> GetNotesAsync(Guid relationshipId, CancellationToken ct = default)
        {
            IReadOnlyList<EmployerCandidateNote> list = Notes
                .Where(n => n.EmployerCandidateRelationshipId == relationshipId)
                .OrderBy(n => n.CreatedAt)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveNoteAsync(EmployerCandidateRelationship relationship, EmployerCandidateNote note, CancellationToken ct = default)
        {
            Notes.Add(note);
            AddRelationship(relationship);
            return Task.CompletedTask;
        }

        // IEmployerCandidateTagsRepository
        public Task<EmployerCandidateTag?> GetTagByIdAsync(Guid tagId, CancellationToken ct = default)
        {
            Tags.TryGetValue(tagId, out var tag);
            return Task.FromResult(tag);
        }

        public Task<EmployerCandidateTag?> GetTagByNameAsync(Guid organisationId, string name, CancellationToken ct = default)
        {
            var tag = Tags.Values.FirstOrDefault(t =>
                t.OrganisationId == organisationId &&
                string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(tag);
        }

        public Task<IReadOnlyList<EmployerCandidateTag>> GetTagsByOrganisationAsync(Guid organisationId, CancellationToken ct = default)
        {
            IReadOnlyList<EmployerCandidateTag> list = Tags.Values
                .Where(t => t.OrganisationId == organisationId)
                .OrderBy(t => t.Name)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveTagAsync(EmployerCandidateTag tag, CancellationToken ct = default)
        {
            Tags[tag.Id] = tag;
            return Task.CompletedTask;
        }

        public Task SaveRelationshipAssignmentAsync(EmployerCandidateRelationship relationship, EmployerCandidateTagAssignment assignment, CancellationToken ct = default)
        {
            if (!TagAssignments.Any(a => a.EmployerCandidateRelationshipId == assignment.EmployerCandidateRelationshipId &&
                                         a.EmployerCandidateTagId == assignment.EmployerCandidateTagId))
            {
                TagAssignments.Add(assignment);
            }
            AddRelationship(relationship);
            return Task.CompletedTask;
        }

        public Task RemoveRelationshipAssignmentAsync(EmployerCandidateRelationship relationship, Guid tagId, CancellationToken ct = default)
        {
            TagAssignments.RemoveAll(a => a.EmployerCandidateRelationshipId == relationship.Id &&
                                          a.EmployerCandidateTagId == tagId);
            AddRelationship(relationship);
            return Task.CompletedTask;
        }
    }
}

