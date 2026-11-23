using System.Security.Claims;
using HotChocolate;
using IndiaWorks.Api.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace IndiaWorks.IntegrationTests.Security;
public sealed class AuthenticatedCallerTests
{
    [Theory]
    [InlineData("Admin", true, true)]
    [InlineData("Admin", false, false)]
    [InlineData("Employer", true, false)]
    [InlineData("Candidate", true, false)]
    public void RequiresBothSignedAdminPersonaAndExplicitOperatorProvisioning(string persona, bool provisioned, bool allowed)
    {
        var id = Guid.NewGuid();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["IndiaWorks:Security:PlatformAdminUserIds:0"] = (provisioned ? id : Guid.NewGuid()).ToString() }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", id.ToString()), new Claim("persona", persona)], "validated-test-token")) };
        var accessor = new HttpContextAccessor { HttpContext = context };
        if (allowed) Assert.Equal(id, AuthenticatedCaller.RequireAdmin(accessor));
        else Assert.Throws<GraphQLException>(() => AuthenticatedCaller.RequireAdmin(accessor));
    }
    [Fact]
    public void DurableAuditProjectionExcludesContactAndProviderErrorDetails()
    {
        var record = IndiaWorks.Application.Features.E13.Create.AdminAuditRecord.FailAttempt("VerifyOrganisation", Guid.NewGuid(), Guid.NewGuid(), "Contact operator@example.invalid or 0000000000", "synthetic-correlation", "Failure", "TEST_FAILURE", "Sensitive provider detail");
        var entry = IndiaWorks.Infrastructure.Persistence.Models.AdminAuditEntry.From(record);
        Assert.DoesNotContain("operator@example.invalid", entry.Reason);
        Assert.DoesNotContain("0000000000", entry.Reason);
        Assert.Equal(record.ActorUserAccountId, entry.ActorUserAccountId);
    }

}
