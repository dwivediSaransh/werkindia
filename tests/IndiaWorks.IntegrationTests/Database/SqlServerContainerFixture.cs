using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database;

/// <summary>Real relational isolation. Local SQL is opt-in; unavailable infrastructure fails the suite.</summary>
public sealed class SqlServerContainerFixture : IAsyncLifetime
{
    private IContainer? container;
    public string DatabaseName { get; } = "IndiaWorks_Test_" + Guid.NewGuid().ToString("N");
    public string ConnectionString { get; private set; } = "";
    public bool IsAvailable { get; private set; }
    public async Task InitializeAsync()
    {
        var local = Environment.GetEnvironmentVariable("INDIAWORKS_TEST_SQLSERVER");
        SqlConnectionStringBuilder settings;
        if (!string.IsNullOrWhiteSpace(local))
        {
            if (local != "lpc:localhost" && local != "localhost" && local != ".\\SQLEXPRESS" && local != @"(localdb)\MSSQLLocalDB")
                throw new InvalidOperationException("Test SQL endpoint must be an explicitly selected local instance.");
            settings = new() { DataSource = local, IntegratedSecurity = true, TrustServerCertificate = true };
        }
        else
        {
            var password = "Test!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            container = new ContainerBuilder().WithImage("mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04")
                .WithEnvironment("ACCEPT_EULA", "Y").WithEnvironment("MSSQL_SA_PASSWORD", password)
                .WithPortBinding(1433, true)
                .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("SQL Server is now ready for client connections."))
                .Build();
            await container.StartAsync();
            settings = new() { DataSource = $"{container.Hostname},{container.GetMappedPublicPort(1433)}", UserID = "sa", Password = password, TrustServerCertificate = true };
        }
        settings.InitialCatalog = DatabaseName;
        settings.ConnectTimeout = 15;
        ConnectionString = settings.ConnectionString;
        ResetDatabase();
        IsAvailable = true;
    }
    public void ResetDatabase()
    {
        ValidateName();
        var master = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };
        using var connection = new SqlConnection(master.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandTimeout = 120;
        command.CommandText = $"IF DB_ID(N'{DatabaseName}') IS NOT NULL BEGIN ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DatabaseName}]; END; CREATE DATABASE [{DatabaseName}];";
        command.ExecuteNonQuery();
    }
    public async Task DisposeAsync()
    {
        if (!string.IsNullOrEmpty(ConnectionString))
        {
            ValidateName();
            var master = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };
            await using var connection = new SqlConnection(master.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"IF DB_ID(N'{DatabaseName}') IS NOT NULL BEGIN ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DatabaseName}]; END;";
            await command.ExecuteNonQueryAsync();
        }
        if (container is not null) await container.DisposeAsync();
    }
    private void ValidateName()
    {
        if (!Regex.IsMatch(DatabaseName, "^IndiaWorks_Test_[a-f0-9]{32}$")) throw new InvalidOperationException("Unsafe test database name.");
    }
    public SqlConnection CreateConnection() => new(ConnectionString);
}
