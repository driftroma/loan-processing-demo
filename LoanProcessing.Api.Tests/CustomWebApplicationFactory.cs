using System.Collections.Concurrent;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Application.LoanContracts;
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

    private Result<Guid>? _createContractResult;

    public void AddLoanApplication(LoanApplication loanApplication)
    {
        _loanApplications[loanApplication.Id] = loanApplication;
    }

    public void SetCreateContractResult(Result<Guid> result)
    {
        _createContractResult = result;
    }

    public void Clear()
    {
        _loanApplications.Clear();
        _createContractResult = null;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ILoanApplicationService>();
            services.RemoveAll<ILoanContractService>();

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

            loanApplicationServiceMock
                .Setup(x => x.CreateAsync(
                    It.Is<CreateLoanApplicationCommand>(command =>
                        command.TermMonths < 1),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result<Guid>.Failed(LoanApplicationErrors.TermMonthInvalid));
            
            loanApplicationServiceMock
                .Setup(x => x.GetLoanApplicationsAsync(
                    It.IsAny<GetAllLoanApplicationsQuery>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((GetAllLoanApplicationsQuery query, CancellationToken _) =>
                {
                    var totalCount = _loanApplications.Count;

                    var items = _loanApplications.Values
                        .OrderBy(x => x.CreatedAt)
                        .Skip((query.PageNumber - 1) * query.PageSize)
                        .Take(query.PageSize)
                        .ToList();

                    var pagedResult = new PagedResult<LoanApplication>(
                        Items: items,
                        PageNumber: query.PageNumber,
                        PageSize: query.PageSize,
                        TotalCount: totalCount);


                    return Result<PagedResult<LoanApplication>>.Success(pagedResult);
                });
            
            loanApplicationServiceMock
                .Setup(x => x.SubmitAsync(
                    It.IsAny<SubmitLoanApplicationCommand>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((SubmitLoanApplicationCommand command, CancellationToken _) =>
                {
                    if (!_loanApplications.TryGetValue(command.LoanApplicationId, out var loanApplication))
                    {
                        return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
                    }

                    var submitResult = loanApplication.Submit(command.SubmittedAt);

                    if (submitResult.IsFailed)
                    {
                        return Result.Failed(submitResult.Error);
                    }

                    _loanApplications[loanApplication.Id] = loanApplication;

                    return Result.Success();
                });
            
            loanApplicationServiceMock
                .Setup(x => x.ApproveAsync(
                    It.IsAny<ApproveLoanApplicationCommand>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((ApproveLoanApplicationCommand command, CancellationToken _) =>
                {
                    if (!_loanApplications.TryGetValue(command.LoanApplicationId, out var loanApplication))
                    {
                        return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
                    }

                    var approveResult = loanApplication.Approve(command.ApprovedAt);

                    if (approveResult.IsFailed)
                    {
                        return Result.Failed(approveResult.Error);
                    }

                    _loanApplications[loanApplication.Id] = loanApplication;

                    return Result.Success();
                });

            var loanContractServiceMock = new Mock<ILoanContractService>();

            loanContractServiceMock
                .Setup(x => x.CreateFromApplicationAsync(
                    It.IsAny<CreateLoanContractCommand>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                    _createContractResult
                    ?? Result<Guid>.Success(Guid.NewGuid()));

            services.AddSingleton(loanApplicationServiceMock.Object);
            services.AddSingleton(loanContractServiceMock.Object);
        });
    }
}