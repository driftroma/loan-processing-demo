namespace LoanProcessing.Infrastructure.Tests.Fixtures;

[CollectionDefinition(Name, DisableParallelization = true)]
public class InfrastructureTestCollection :
    ICollectionFixture<InfrastructureTestFixture>
{
    public const string Name = "Infrastructure tests";
}