using LoanProcessing.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace LoanProcessing.Api.Tests.Factories;

public sealed class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public Mock<ILoanApplicationHandler> LoanApplicationHandlerMock { get; } =
        new(MockBehavior.Strict);

    public Mock<ILoanContractHandler> LoanContractHandlerMock { get; } =
        new(MockBehavior.Strict);

    public void ResetMocks()
    {
        LoanApplicationHandlerMock.Reset();
        LoanContractHandlerMock.Reset();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILoanApplicationHandler>();
            services.RemoveAll<ILoanContractHandler>();

            services.AddSingleton<ILoanApplicationHandler>(
                LoanApplicationHandlerMock.Object);

            services.AddSingleton<ILoanContractHandler>(
                LoanContractHandlerMock.Object);
        });
    }
}