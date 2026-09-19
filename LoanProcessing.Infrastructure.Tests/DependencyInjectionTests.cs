using LoanProcessing.Application.Abstractions;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Infrastructure.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddLoanProcessingInfrastructure_WhenConnectionStringMissing_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() =>
        {
            services.AddLoanProcessingInfrastructure(configuration);
        });

        // Assert
        Assert.Contains(
            "Connection string 'LoanProcessingDatabase'",
            exception.Message);
    }
    
    [Fact]
    public void AddLoanProcessingInfrastructure_WhenConnectionStringIsEmpty_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:LoanProcessingDatabase"] = ""
            })
            .Build();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() =>
        {
            services.AddLoanProcessingInfrastructure(configuration);
        });

        // Assert
        Assert.Contains(
            "Connection string 'LoanProcessingDatabase'",
            exception.Message);
    }
    
    [Fact]
    public void DbContext_IsScoped_AndSharedWithinScope()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging(); 
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                // Строка должна быть НЕПУСТОЙ, чтобы пройти валидацию
                ["ConnectionStrings:LoanProcessingDatabase"] = "Host=localhost;Database=test;Username=test;Password=test"
            })
            .Build();
    
        services.AddLoanProcessingInfrastructure(configuration);
        using var provider = services.BuildServiceProvider(validateScopes: true);

        LoanProcessingDbContext? ctxFromScope1 = null;

        // Act & Assert: Scope 1 - контекст должен быть ОДИН И ТОТ ЖЕ
        using (var scope1 = provider.CreateScope())
        {
            var ctxA = scope1.ServiceProvider.GetRequiredService<LoanProcessingDbContext>();
            var ctxB = scope1.ServiceProvider.GetRequiredService<LoanProcessingDbContext>();
        
            // Проверяем, что контекст шарится внутри scope
            Assert.Same(ctxA, ctxB);
        
            ctxFromScope1 = ctxA;
        }

        // Act & Assert: Scope 2 - контекст должен быть ДРУГИМ (изоляция)
        using (var scope2 = provider.CreateScope())
        {
            var ctxC = scope2.ServiceProvider.GetRequiredService<LoanProcessingDbContext>();
        
            // Проверяем, что между scope'ами контексты разные
            Assert.NotSame(ctxFromScope1, ctxC);
        }
    }
    
    [Fact]
    public void DbContext_IsSharedBetweenUnitOfWorkAndRepositories()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:LoanProcessingDatabase"] = "Host=localhost;Database=test"
            })
            .Build();
    
        services.AddLoanProcessingInfrastructure(configuration);
        using var provider = services.BuildServiceProvider(validateScopes: true);

        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LoanProcessingDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repo = scope.ServiceProvider.GetRequiredService<ILoanApplicationRepository>();

        // Act: Достаем приватное поле _dbContext через рефлексию
        var uowDbContext = GetPrivateField<LoanProcessingDbContext>(unitOfWork, "_dbContext");
        var repoDbContext = GetPrivateField<LoanProcessingDbContext>(repo, "_dbContext");

        // Assert: Все три должны быть одним и тем же инстансом
        Assert.Same(dbContext, uowDbContext);
        Assert.Same(dbContext, repoDbContext);
    }
    
    [Fact]
    public void AddLoanProcessingInfrastructure_ResolvesLoanContractServiceDependencies()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:LoanProcessingDatabase"] =
                    "Host=localhost;Database=test;Username=test;Password=test"
            })
            .Build();

        services.AddLoanProcessingInfrastructure(configuration);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        // Act
        var loanApplicationRepository =
            scope.ServiceProvider.GetRequiredService<ILoanApplicationRepository>();

        var loanContractRepository =
            scope.ServiceProvider.GetRequiredService<ILoanContractRepository>();

        var paymentQueryRepository =
            scope.ServiceProvider.GetRequiredService<IPaymentQueryRepository>();

        var loanContractQueryRepository =
            scope.ServiceProvider.GetRequiredService<ILoanContractQueryRepository>();

        var unitOfWork =
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var clock =
            scope.ServiceProvider.GetRequiredService<IClock>();

        // Assert
        Assert.NotNull(loanApplicationRepository);
        Assert.NotNull(loanContractRepository);
        Assert.NotNull(paymentQueryRepository);
        Assert.NotNull(loanContractQueryRepository);
        Assert.NotNull(unitOfWork);
        Assert.NotNull(clock);
    }
    
    private static T? GetPrivateField<T>(object obj, string fieldName)
    {
        var field = obj.GetType().GetField(
            fieldName, 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (T?)field?.GetValue(obj);
    }
}