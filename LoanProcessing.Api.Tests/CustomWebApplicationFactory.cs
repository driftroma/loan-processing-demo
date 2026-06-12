using System.Collections.Concurrent;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Bootstrap;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace LoanProcessing.Api.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly ConcurrentDictionary<Guid, LoanApplication> _loanApplications = new();

    public void AddLoanApplication(LoanApplication loanApplication)
    {
        _loanApplications[loanApplication.Id] = loanApplication;
    }

    public void Clear()
    {
        _loanApplications.Clear();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ILoanApplicationService>();

            var loanApplicationServiceMock = new Mock<ILoanApplicationService>();

            loanApplicationServiceMock
                .Setup(x => x.GetLoanApplicationByIdAsync(
                    It.IsAny<GetLoanApplicationByIdQuery>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((GetLoanApplicationByIdQuery query, CancellationToken _) =>
                {
                    if (_loanApplications.TryGetValue(query.LoanApplicationId, out var loanApplication))
                    {
                        return Result<LoanApplication>.Success(loanApplication);
                    }

                    return Result<LoanApplication>.Failed(NotFoundErrors.LoanApplicationNotFound);
                });

            services.AddSingleton(loanApplicationServiceMock.Object);
        });
    }
}