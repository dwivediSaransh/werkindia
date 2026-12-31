using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E10;

public sealed class JobOfferLifecycleServiceTests
{
    private sealed class InMemoryJobOfferLifecycleRepository : IJobOfferLifecycleRepository
    {
        public readonly Dictionary<Guid, JobOffer> Offers = new();
        public readonly Dictionary<Guid, CandidateApplication> Applications = new();
        public readonly HashSet<(Guid OrgId, Guid UserId)> Memberships = new();

        public Task<JobOffer?> GetByIdAsync(Guid offerId, CancellationToken ct = default)
        {
            Offers.TryGetValue(offerId, out var offer);
            return Task.FromResult(offer);
        }

        public Task<IReadOnlyList<JobOffer>> GetByApplicationIdAsync(Guid applicationId, CancellationToken ct = default)
        {
            var list = Offers.Values
                .Where(o => o.CandidateApplicationId == applicationId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
            return Task.FromResult<IReadOnlyList<JobOffer>>(list);
        }

        public Task<IReadOnlyList<JobOffer>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken ct = default)
        {
            var list = Offers.Values
                .Where(o => o.OrganisationId == organisationId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
            return Task.FromResult<IReadOnlyList<JobOffer>>(list);
        }

        public Task<CandidateApplication?> GetApplicationWithJobAsync(Guid applicationId, CancellationToken ct = default)
        {
            Applications.TryGetValue(applicationId, out var app);
            return Task.FromResult(app);
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            return Task.FromResult(Memberships.Contains((organisationId, userAccountId)));
        }

        public Task AddAsync(JobOffer offer, CancellationToken ct = default)
        {
            Offers[offer.Id] = offer;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(JobOffer offer, CancellationToken ct = default)
        {
            Offers[offer.Id] = offer;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }

    private static CandidateApplication CreateMockApplication(Guid applicationId, Guid orgId)
    {
        var appCtor = typeof(CandidateApplication)
            .GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .First();
        var app = (CandidateApplication)appCtor.Invoke(null);

        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.Id))!
            .SetValue(app, applicationId);

        var jobCtor = typeof(JobPosting)
            .GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .First();
        var job = (JobPosting)jobCtor.Invoke(null);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!
            .SetValue(job, Guid.NewGuid());
        typeof(JobPosting).GetProperty(nameof(JobPosting.OrganisationId))!
            .SetValue(job, orgId);

        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.JobPosting))!
            .SetValue(app, job);

        return app;
    }

    [Fact]
    public async Task CreateOffer_AuthorizedAndValid_ReturnsSuccess()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();

        repo.Memberships.Add((orgId, userId));
        repo.Applications[appId] = CreateMockApplication(appId, orgId);

        var request = new CreateJobOfferRequest(
            OrganisationId: orgId,
            ApplicationId: appId,
            CreatedByUserAccountId: userId,
            OfferedCompensationJson: "{\"base\":500000,\"currency\":\"INR\"}",
            ProposedStartDate: new DateOnly(2026, 12, 1),
            Notes: "Welcome offer",
            Status: OfferStatus.Draft);

        var result = await service.CreateOfferAsync(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Offer);
        Assert.Equal(OfferStatus.Draft, result.Offer.Status);
        Assert.Equal(orgId, result.Offer.OrganisationId);
        Assert.Equal(appId, result.Offer.ApplicationId);
    }

    [Fact]
    public async Task CreateOffer_CallerNotMember_ReturnsForbidden()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();

        // Not added to memberships
        repo.Applications[appId] = CreateMockApplication(appId, orgId);

        var request = new CreateJobOfferRequest(
            orgId, appId, userId, "{\"base\":500000}");

        var result = await service.CreateOfferAsync(request);

        Assert.False(result.Success);
        Assert.Equal(JobOfferErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task SendOffer_WhenValid_SetsStatusToSent()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));

        var offer = JobOffer.Create(appId, orgId, userId, "{\"base\":500000}");
        repo.Offers[offer.Id] = offer;

        var result = await service.SendOfferAsync(new SendJobOfferRequest(orgId, offer.Id, userId, DateTime.UtcNow.AddDays(7)));

        Assert.True(result.Success);
        Assert.Equal(OfferStatus.Sent, result.Offer!.Status);
        Assert.NotNull(result.Offer.SentAt);
    }

    [Fact]
    public async Task AcceptOffer_WhenSent_SetsStatusToAccepted()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));

        var offer = JobOffer.Create(appId, orgId, userId, "{\"base\":500000}");
        offer.Send();
        repo.Offers[offer.Id] = offer;

        var result = await service.AcceptOfferAsync(new AcceptJobOfferRequest(orgId, offer.Id, userId, Notes: "Candidate accepted"));

        Assert.True(result.Success);
        Assert.Equal(OfferStatus.Accepted, result.Offer!.Status);
        Assert.NotNull(result.Offer.RespondedAt);
    }

    [Fact]
    public async Task DeclineOffer_WhenSent_SetsStatusToDeclined()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));

        var offer = JobOffer.Create(appId, orgId, userId, "{\"base\":500000}");
        offer.Send();
        repo.Offers[offer.Id] = offer;

        var result = await service.DeclineOfferAsync(new DeclineJobOfferRequest(orgId, offer.Id, userId, Reason: "Candidate declined"));

        Assert.True(result.Success);
        Assert.Equal(OfferStatus.Declined, result.Offer!.Status);
    }

    [Fact]
    public async Task RecordOfferResponse_RequiresOrganisationMembership()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);
        var orgId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var nonMemberId = Guid.NewGuid();
        repo.Memberships.Add((orgId, memberId));
        repo.Memberships.Add((Guid.NewGuid(), nonMemberId));
        var offer = JobOffer.Create(Guid.NewGuid(), orgId, memberId, "{\"base\":500000}");
        offer.Send();
        repo.Offers[offer.Id] = offer;

        var acceptance = await service.AcceptOfferAsync(new AcceptJobOfferRequest(orgId, offer.Id, nonMemberId));
        var decline = await service.DeclineOfferAsync(new DeclineJobOfferRequest(orgId, offer.Id, nonMemberId));

        Assert.Equal(JobOfferErrorCodes.Forbidden, acceptance.ErrorCode);
        Assert.Equal(JobOfferErrorCodes.Forbidden, decline.ErrorCode);
        Assert.Equal(OfferStatus.Sent, offer.Status);
    }

    [Fact]
    public async Task WithdrawOffer_WhenSent_SetsStatusToWithdrawn()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));

        var offer = JobOffer.Create(appId, orgId, userId, "{\"base\":500000}");
        offer.Send();
        repo.Offers[offer.Id] = offer;

        var result = await service.WithdrawOfferAsync(new WithdrawJobOfferRequest(orgId, offer.Id, userId, Reason: "Budget cancelled"));

        Assert.True(result.Success);
        Assert.Equal(OfferStatus.Withdrawn, result.Offer!.Status);
    }

    [Fact]
    public async Task GetOffersByApplication_ReturnsList()
    {
        var repo = new InMemoryJobOfferLifecycleRepository();
        var service = new JobOfferLifecycleService(repo, NullLogger<JobOfferLifecycleService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));
        repo.Applications[appId] = CreateMockApplication(appId, orgId);

        var offer1 = JobOffer.Create(appId, orgId, userId, "{\"base\":500000}");
        var offer2 = JobOffer.Create(appId, orgId, userId, "{\"base\":600000}");
        repo.Offers[offer1.Id] = offer1;
        repo.Offers[offer2.Id] = offer2;

        var result = await service.GetOffersByApplicationIdAsync(orgId, appId, userId);

        Assert.True(result.Success);
        Assert.Equal(2, result.Offers.Count);
    }
}
