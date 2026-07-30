using LoanProcessing.Api.Tests.Fakes;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Respawn;
using Respawn.Graph;
using Testcontainers.PostgreSql;

namespace LoanProcessing.Api.Tests.Factories;

public sealed class ApiTestcontainerWebApplicationFactory
    : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ConnectionStringEnvironmentVariable =
        "ConnectionStrings__LoanProcessingDatabase";

    public static readonly DateTimeOffset DefaultUtcNow =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _postgresContainer =
        new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("loan_processing_api_tests")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

    private Respawner? _respawner;
    private string? _originalConnectionString;

    public FakeClock Clock { get; } = new(DefaultUtcNow);

    public string ConnectionString =>
        _postgresContainer.GetConnectionString();

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Clock);
        });
    }

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        _originalConnectionString =
            Environment.GetEnvironmentVariable(
                ConnectionStringEnvironmentVariable);

        Environment.SetEnvironmentVariable(
            ConnectionStringEnvironmentVariable,
            ConnectionString);

        try
        {
            await ApplyMigrationsAsync();
            await InitializeRespawnerAsync();
        }
        catch
        {
            RestoreConnectionString();
            await _postgresContainer.DisposeAsync();
            throw;
        }
    }

    public async Task ResetStateAsync()
    {
        if (_respawner is null)
        {
            throw new InvalidOperationException(
                "Test database has not been initialized.");
        }

        Clock.UtcNow = DefaultUtcNow;

        await using var connection =
            new NpgsqlConnection(ConnectionString);

        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    private async Task ApplyMigrationsAsync()
    {
        await using var scope = Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        await dbContext.Database.MigrateAsync();
    }

    private async Task InitializeRespawnerAsync()
    {
        await using var connection =
            new NpgsqlConnection(ConnectionString);

        await connection.OpenAsync();

        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude =
                [
                    LoansPersistenceConstants.Schema
                ],
                TablesToIgnore =
                [
                    new Table(
                        LoansPersistenceConstants.Schema,
                        "__EFMigrationsHistory")
                ]
            });
    }

    private void RestoreConnectionString()
    {
        Environment.SetEnvironmentVariable(
            ConnectionStringEnvironmentVariable,
            _originalConnectionString);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        try
        {
            Dispose();
        }
        finally
        {
            RestoreConnectionString();
            await _postgresContainer.DisposeAsync();
        }
    }
}