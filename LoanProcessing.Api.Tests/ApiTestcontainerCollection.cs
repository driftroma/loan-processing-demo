using LoanProcessing.Api.Tests.Factories;

namespace LoanProcessing.Api.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ApiTestcontainerCollection
    : ICollectionFixture<ApiTestcontainerWebApplicationFactory>
{
    public const string Name = "Api testcontainer collection";
}