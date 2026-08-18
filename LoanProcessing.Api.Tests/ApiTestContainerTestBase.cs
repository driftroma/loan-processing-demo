using LoanProcessing.Api.Tests.Factories;

namespace LoanProcessing.Api.Tests;

public abstract class ApiTestContainerTestBase
    : IAsyncLifetime
{
    protected ApiTestContainerTestBase(
        ApiTestContainerWebApplicationFactory factory)
    {
        Factory = factory;
    }

    protected ApiTestContainerWebApplicationFactory Factory { get; }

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