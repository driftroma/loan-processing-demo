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
    
    // фиксированное «сейчас» для всех тестов коллекции
    public static readonly DateTimeOffset DefaultUtcNow =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    public FakeClock Clock { get; } = new(DefaultUtcNow);

    private readonly PostgreSqlContainer _postgresContainer =
        new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("loan_processing_api_tests")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

    private Respawner _respawner = null!;

    public string ConnectionString => _postgresContainer.GetConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            // важно: RemoveAll, иначе будет 2 IClock / или выиграет последний — неявно
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Clock);
        });
    }
    
    public void ResetClock() => Clock.UtcNow = DefaultUtcNow;

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        Environment.SetEnvironmentVariable(
            ConnectionStringEnvironmentVariable,
            ConnectionString);

        using var scope = Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        await dbContext.Database.MigrateAsync();

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude = new[]
                {
                    LoansPersistenceConstants.Schema
                },
                TablesToIgnore =
                [
                    new Table(
                        LoansPersistenceConstants.Schema,
                        "__EFMigrationsHistory")
                ]
            });
    }

    public async Task ResetDatabaseAsync()
    {
        ResetClock();
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await _respawner.ResetAsync(connection);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        Dispose();

        Environment.SetEnvironmentVariable(
            ConnectionStringEnvironmentVariable,
            null);

        await _postgresContainer.DisposeAsync();
    }
}