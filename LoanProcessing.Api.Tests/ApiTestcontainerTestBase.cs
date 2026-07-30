using LoanProcessing.Api.Tests.Factories;

namespace LoanProcessing.Api.Tests;

[Collection(ApiTestcontainerCollection.Name)]
public abstract class ApiTestcontainerTestBase
    : IAsyncLifetime
{
    protected ApiTestcontainerTestBase(
        ApiTestcontainerWebApplicationFactory factory)
    {
        Factory = factory;
    }

    protected ApiTestcontainerWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Factory.ResetStateAsync();
        Client = Factory.CreateClient();
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }
}