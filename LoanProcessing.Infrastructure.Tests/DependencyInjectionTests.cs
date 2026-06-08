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
}