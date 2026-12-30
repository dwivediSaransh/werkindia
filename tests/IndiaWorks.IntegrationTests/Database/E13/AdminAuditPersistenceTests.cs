using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Domain.E01;
using IndiaWorks.Infrastructure;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.Database.E13;

public sealed class AdminAuditPersistenceTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task Recording_a_failed_action_does_not_commit_pending_business_changes()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString })
            .Build();
        await using var services = new ServiceCollection().AddIndiaWorksInfrastructure(configuration).BuildServiceProvider();
        await using var requestScope = services.CreateAsyncScope();
        var requestDb = requestScope.ServiceProvider.GetRequiredService<AppDbContext>();
        await requestDb.Database.MigrateAsync();

        var pendingAccount = UserAccount.Create("Synthetic pending account");
        requestDb.UserAccounts.Add(pendingAccount);
        var audit = AdminAuditRecord.FailAttempt(
            "graphql.approveJobModeration", Guid.NewGuid(), Guid.NewGuid(),
            "Review could not complete", "synthetic-correlation", "Failed", "ACTION_FAILED", null);
        var store = requestScope.ServiceProvider.GetRequiredService<IAdminAuditStore>();
        await store.RecordAsync(audit);

        await using var verificationScope = services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entry = await verificationDb.Set<AdminAuditEntry>().SingleAsync(record => record.Id == audit.Id);
        Assert.Equal(audit.ActorUserAccountId, entry.ActorUserAccountId);
        Assert.Equal(audit.OrganisationId, entry.OrganisationId);
        Assert.Equal(audit.Reason, entry.Reason);
        Assert.Equal(audit.CorrelationId, entry.CorrelationId);
        Assert.Equal(audit.Outcome, entry.Outcome);
        Assert.Equal(audit.ErrorCode, entry.ErrorCode);
        Assert.False(await verificationDb.UserAccounts.AnyAsync(account => account.Id == pendingAccount.Id));
        Assert.Equal(EntityState.Added, requestDb.Entry(pendingAccount).State);
    }
}
