using LoanProcessing.Api.Tests.Factories;

namespace LoanProcessing.Api.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ApiTestContainerCollection
    : ICollectionFixture<ApiTestСontainerWebApplicationFactory>
{
    public const string Name = "Api testcontainer collection";
}