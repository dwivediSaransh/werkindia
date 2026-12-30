using IndiaWorks.Domain.E00;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E00;

[Collection("Process configuration")]
public sealed class AppDbContextDesignTimeTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task DesignTimeFactory_AppliesMigrations_And_DatabaseRejectsDuplicatePrimaryKey()
    {
        var previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__IndiaWorksDb");
        try
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", database.ConnectionString);
            await using var context = new AppDbContextDesignTimeFactory().CreateDbContext([]);

            Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);

            await context.Database.MigrateAsync();

            // After migrations, the model must match the current context exactly;
            // pending model changes would have already thrown above.
            context.ExampleEntities.Add(new ExampleEntity { Name = "valid" });
            await context.SaveChangesAsync();

            var duplicateInsert = """
                SET IDENTITY_INSERT [ExampleEntities] ON;
                INSERT INTO [ExampleEntities] ([Id], [Name]) VALUES (1, N'duplicate');
                SET IDENTITY_INSERT [ExampleEntities] OFF;
                """;

            await Assert.ThrowsAnyAsync<Exception>(() => context.Database.ExecuteSqlRawAsync(duplicateInsert));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", previousConnectionString);
        }
    }
}
