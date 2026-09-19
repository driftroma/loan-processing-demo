using LoanProcessing.Application.Abstractions;
using LoanProcessing.Infrastructure.Dates;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLoanProcessingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("LoanProcessingDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'LoanProcessingDatabase' is not configured.");
        }
        
        // для query-репозиториев
        services.AddDbContextFactory<LoanProcessingDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(LoanProcessingDbContext).Assembly.FullName);
                    npgsqlOptions.MigrationsHistoryTable(
                        "__EFMigrationsHistory",
                        LoansPersistenceConstants.Schema);
                });
        });
        
        //для write-репозиториев
        services.AddScoped<LoanProcessingDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<LoanProcessingDbContext>>().CreateDbContext());
        services.AddScoped<ILoanApplicationRepository, LoanApplicationRepository>();
        services.AddScoped<ILoanContractRepository, LoanContractRepository>();
        services.AddScoped<IPaymentQueryRepository, PaymentQueryRepository>();
        services.AddScoped<ILoanContractQueryRepository, LoanContractQueryRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}