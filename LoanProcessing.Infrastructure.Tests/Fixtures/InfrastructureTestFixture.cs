using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Respawn.Graph;
using Testcontainers.PostgreSql;

namespace LoanProcessing.Infrastructure.Tests.Fixtures;

public class InfrastructureTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer =
        new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("loan_processing_tests")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();
    private Respawner _respawner = null!;
    public string ConnectionString => _postgresContainer.GetConnectionString();
    public async  Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();
        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions()
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude = new[]
                {
                    LoansPersistenceConstants.Schema
                },
                TablesToIgnore = new Table[]
                {
                    new Table(
                        LoansPersistenceConstants.Schema,
                        "__EFMigrationsHistory")
                }
                
            });
    }
    public async Task ResetDatabaseAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await _respawner.ResetAsync(connection);
    }


    public async Task DisposeAsync()
    {
        await _postgresContainer.DisposeAsync();
    }

    public LoanProcessingDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LoanProcessingDbContext>()
            .UseNpgsql(
                ConnectionString,
                npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(LoanProcessingDbContext).Assembly.FullName);
                    npgsqlOptions.MigrationsHistoryTable(
                        "__EFMigrationsHistory",
                        LoansPersistenceConstants.Schema);
                })
            .Options;
        return new LoanProcessingDbContext(options);
    }
}