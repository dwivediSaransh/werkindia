using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IndiaWorks.Infrastructure.Persistence;
using Xunit;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E01;
using System.Net.Http;
using System.Net.Http.Headers;

namespace IndiaWorks.IntegrationTests.GraphQL.E04;

public sealed class CreateGraphQLTests : IClassFixture<IndiaWorks.IntegrationTests.Database.SqlServerContainerFixture>, IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CreateGraphQLTests(IndiaWorks.IntegrationTests.Database.SqlServerContainerFixture database)
    {
        database.ResetDatabase();
        using (var db = new AppDbContext(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options)) db.Database.Migrate();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:IndiaWorksDb", database.ConnectionString);
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString
                });
            });
            builder.ConfigureServices(services =>
            {
                // We need to seed some data for testing.
                // We'll add a fake organisation membership repository or directly seed the database?
                // For simplicity, we can use the actual database and seed in the test.
                // However, to keep the test isolated, we can use a transient service to seed.
                // Alternatively, we can use the existing DbContext and add data in the test setup.
                // Let's do: add a transient service that seeds the database when the DbContext is created.
                // But note: we are already using the real DbContext in the application.
                // We'll instead use the real DbContext and seed data in each test.
                // We can resolve the DbContext from the service provider and add data.
                // We'll do that in the test methods.
            });
        });
        _client = _factory.CreateClient();
    }
    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<Guid> SeedDatabaseAsync(AppDbContext db, Guid userId)
    {
        // Clear existing data
        db.PaymentTransactions.RemoveRange(db.PaymentTransactions);
        db.OrganisationMemberships.RemoveRange(db.OrganisationMemberships);
        db.Organisations.RemoveRange(db.Organisations);
        db.UserAccounts.RemoveRange(db.UserAccounts);
        await db.SaveChangesAsync();

        // Create the user account with the specified userId
        var userType = Type.GetType("IndiaWorks.Domain.E01.UserAccount, IndiaWorks.Domain");
        if (userType == null)
        {
            throw new InvalidOperationException("Could not find UserAccount type.");
        }
        var userConstructor = userType.GetConstructor(
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
            null,
            System.Type.EmptyTypes,
            null);
        if (userConstructor == null)
        {
            throw new InvalidOperationException("Could not find UserAccount constructor.");
        }
        var user = userConstructor.Invoke(null) as UserAccount;
        if (user == null)
        {
            throw new InvalidOperationException("Could not create UserAccount instance.");
        }
        user.GetType().GetProperty("Id")!.SetValue(user, userId);
        user.GetType().GetProperty("DisplayName")!.SetValue(user, "Test User");
        user.GetType().GetProperty("CreatedOn")!.SetValue(user, DateTime.UtcNow);
        db.UserAccounts.Add(user);

        // Create the organisation
        var organisation = Organisation.Create(
            legalName: "Test Organisation",
            tradeName: null,
            sector: null,
            employeeBand: null,
            organisationType: null,
            nic2025Code: null);

        // Add the organisation to the context
        db.Organisations.Add(organisation);

        // Make the user a member of the organisation
        db.OrganisationMemberships.Add(OrganisationMembership.Create(organisation.Id, userId));

        // Create some payment transactions
        var transactions = new List<PaymentTransaction>
        {
            PaymentTransaction.Create(
                organisation.Id,
                1, // BillingInvoiceId
                "stripe",
                "ptr_123",
                "payment",
                "Succeeded",
                "USD",
                1000,
                null,
                null,
                DateTime.UtcNow.AddDays(-2)),
            PaymentTransaction.Create(
                organisation.Id,
                1, // Same invoice
                "stripe",
                "ptr_124",
                "payment",
                "Succeeded",
                "USD",
                500,
                null,
                null,
                DateTime.UtcNow.AddDays(-1)),
            PaymentTransaction.Create(
                organisation.Id,
                null, // No invoice
                "paypal",
                "pptr_999",
                "refund",
                "Succeeded",
                "USD",
                200,
                null,
                null,
                DateTime.UtcNow.AddDays(-3))
        };

        db.PaymentTransactions.AddRange(transactions);
        await db.SaveChangesAsync();

        return organisation.Id;
    }
    [Fact]
    public async Task GetPaymentTransactions_ReturnsTransactionsForOrganisation()
    {
        // Arrange
        Guid orgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var actualOrgId = await SeedDatabaseAsync(db, userId);

        var query = new
        {
            query = @"query GetPaymentTransactions($organisationId: UUID!) {
                getPaymentTransactions(organisationId: $organisationId) {
                    id
                    organisationId
                    billingInvoiceId
                    currency
                    amount
                    status
                    transactionType
                    occurredAt
                }
            }",
            variables = new
            {
                organisationId = actualOrgId
            }
        };

        // Act
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        request.Headers.Authorization = TestIdentity.Authorization(_factory, userId);
        request.Content = JsonContent.Create(query);
        var response = await _client.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Error: {response.StatusCode} - {errorContent}");
        }

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var data = content.GetProperty("data");
        var transactions = data.GetProperty("getPaymentTransactions");

        // We expect 3 transactions (two with invoiceId=1 and one without)
        Assert.Equal(3, transactions.GetArrayLength());

        // Results are ordered newest-first by OccurredAt: 500 (day -1), 1000 (day -2), 200 refund (day -3)
        var first = transactions[0];
        Assert.Equal("USD", first.GetProperty("currency").GetString());
        Assert.Equal(500, first.GetProperty("amount").GetDecimal());
        Assert.Equal("Succeeded", first.GetProperty("status").GetString());
        Assert.Equal("payment", first.GetProperty("transactionType").GetString());
        Assert.Equal(1000, transactions[1].GetProperty("amount").GetDecimal());
        Assert.Equal("refund", transactions[2].GetProperty("transactionType").GetString());
    }
    [Fact]
    public async Task GetPaymentTransactions_RejectsAnonymousCaller_WhenOrganisationIdIsEmpty()
    {
        // Arrange
        var query = new
        {
            query = @"query GetPaymentTransactions($organisationId: UUID!) {
                getPaymentTransactions(organisationId: $organisationId) {
                    id
                }
            }",
            variables = new
            {
                organisationId = Guid.Empty
            }
        };

        // Act
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        // Deliberately anonymous: a raw caller header is not authentication.
        request.Content = JsonContent.Create(query);
        var response = await _client.SendAsync(request);

        // Assert
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.OK || response.StatusCode == System.Net.HttpStatusCode.BadRequest);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out _));
        var errors = content.GetProperty("errors");
        Assert.Equal(1, errors.GetArrayLength());
        var firstError = errors[0];
        Assert.Equal("UNAUTHENTICATED", firstError.GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetPaymentTransactions_ReturnsForbidden_WhenUserIsNotMember()
    {
        // Arrange
        Guid orgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var actualOrgId = await SeedDatabaseAsync(db, userId);

        // We'll use a different userId that is not a member
        var query = new
        {
            query = @"query GetPaymentTransactions($organisationId: UUID!) {
                getPaymentTransactions(organisationId: $organisationId) {
                    id
                }
            }",
            variables = new
            {
                organisationId = actualOrgId
            }
        };

        // We need to set the user context to a non-member.
        // In the application, the user identity is resolved from the HTTP context.
        // We can set a header or a claim.
        // Let's set the X-User-Id header to a Guid that is not a member.
        // We'll create a new HttpClient with that header.
        var nonMemberClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true
        });
        nonMemberClient.SignIn(_factory, Guid.Parse("33333333-3333-3333-3333-333333333333"));

        // Act
        var response = await nonMemberClient.PostAsJsonAsync("/graphql", query);

        // Assert
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.OK || response.StatusCode == System.Net.HttpStatusCode.BadRequest);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out _));
        var errors = content.GetProperty("errors");
        Assert.Equal(1, errors.GetArrayLength());
        var firstError = errors[0];
        Assert.Equal("FORBIDDEN", firstError.GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetInvoices_ReturnsInvoicesForOrganisation()
    {
        // Arrange
        Guid orgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var actualOrgId = await SeedDatabaseAsync(db, userId);

        var query = new
        {
            query = @"query GetInvoices($organisationId: UUID!) {
                getInvoices(organisationId: $organisationId) {
                    id
                    organisationId
                    totalAmount
                    currency
                    status
                    transactionCount
                    startDate
                    endDate
                }
            }",
            variables = new
            {
                organisationId = actualOrgId
            }
        };

        // Act
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        request.Headers.Authorization = TestIdentity.Authorization(_factory, userId);
        request.Content = JsonContent.Create(query);
        var response = await _client.SendAsync(request);

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var data = content.GetProperty("data");
        var invoices = data.GetProperty("getInvoices");

        // We expect 1 invoice (for the two transactions with invoiceId=1)
        Assert.Equal(1, invoices.GetArrayLength());

        var invoice = invoices[0];
        Assert.Equal(1500, invoice.GetProperty("totalAmount").GetDecimal()); // 1000 + 500
        Assert.Equal("USD", invoice.GetProperty("currency").GetString());
        Assert.Equal("Paid", invoice.GetProperty("status").GetString()); // Both succeeded
        Assert.Equal(2, invoice.GetProperty("transactionCount").GetInt32());
    }

    [Fact]
    public async Task GetInvoices_RejectsAnonymousCaller_WhenOrganisationIdIsEmpty()
    {
        // Arrange
        var query = new
        {
            query = @"query GetInvoices($organisationId: UUID!) {
                getInvoices(organisationId: $organisationId) {
                    id
                }
            }",
            variables = new
            {
                organisationId = Guid.Empty
            }
        };

        // Act
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
        // Deliberately anonymous: a raw caller header is not authentication.
        request.Content = JsonContent.Create(query);
        var response = await _client.SendAsync(request);

        // Assert
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.OK || response.StatusCode == System.Net.HttpStatusCode.BadRequest);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out _));
        var errors = content.GetProperty("errors");
        Assert.Equal(1, errors.GetArrayLength());
        var firstError = errors[0];
        Assert.Equal("UNAUTHENTICATED", firstError.GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetInvoices_ReturnsForbidden_WhenUserIsNotMember()
    {
        // Arrange
        Guid orgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var actualOrgId = await SeedDatabaseAsync(db, userId);

        var query = new
        {
            query = @"query GetInvoices($organisationId: UUID!) {
                getInvoices(organisationId: $organisationId) {
                    id
                }
            }",
            variables = new
            {
                organisationId = actualOrgId
            }
        };

        var nonMemberClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true
        });
        nonMemberClient.SignIn(_factory, Guid.Parse("33333333-3333-3333-3333-333333333333"));

        // Act
        var response = await nonMemberClient.PostAsJsonAsync("/graphql", query);

        // Assert
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.OK || response.StatusCode == System.Net.HttpStatusCode.BadRequest);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out _));
        var errors = content.GetProperty("errors");
        Assert.Equal(1, errors.GetArrayLength());
        var firstError = errors[0];
        Assert.Equal("FORBIDDEN", firstError.GetProperty("extensions").GetProperty("code").GetString());
    }
}