using System.Collections.Concurrent;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Mappers;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace LoanProcessing.Api.Tests.Factories;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly ConcurrentDictionary<Guid, LoanApplication> _loanApplications = new();

    private Result<Guid>? _createContractResult;
    private Result? _submitResult;

    public void SetSubmitResult(Result result)
    {
        _submitResult = result;
    }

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
        _submitResult = null;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ILoanApplicationHandler>();
            services.RemoveAll<ILoanContractHandler>();

            var loanApplicationServiceMock = new Mock<ILoanApplicationHandler>();

            loanApplicationServiceMock
                .Setup(x => x.GetLoanApplicationByIdAsync(
                    It.IsAny<GetLoanApplicationByIdQuery>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((GetLoanApplicationByIdQuery query, CancellationToken _) =>
                {
                    if (_loanApplications.TryGetValue(query.LoanApplicationId, out var loanApplication))
                    {
                        return Result<LoanApplicationDetailDto>.Success(loanApplication.ToDetailDto());
                    }

                    return Result<LoanApplicationDetailDto>.Failed(NotFoundErrors.LoanApplicationNotFound);
                });

            loanApplicationServiceMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<CreateLoanApplicationCommand>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((CreateLoanApplicationCommand command, CancellationToken _) =>
                {
                    var createResult = LoanApplication.Create(
                        borrowerId: command.BorrowerId,
                        termMonths: command.TermMonths,
                        requestedAmount: command.RequestedAmount,
                        createdAt: DateTimeOffset.UtcNow,
                        "abc");

                    if (createResult.IsFailed)
                    {
                        return Result<Guid>.Failed(createResult.Error);
                    }

                    var loanApplication = createResult.Value!;

                    _loanApplications[loanApplication.Id] = loanApplication;

                    return Result<Guid>.Success(loanApplication.Id);
                });
            loanApplicationServiceMock
                .Setup(x => x.SubmitAsync(
                    It.IsAny<SubmitLoanApplicationCommand>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                    _submitResult ?? Result.Success());
            
            loanApplicationServiceMock
                .Setup(x => x.GetLoanApplicationsAsync(
                    It.IsAny<GetAllLoanApplicationsQuery>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((GetAllLoanApplicationsQuery query, CancellationToken _) =>
                {
                    var totalCount = _loanApplications.Count;

                    var itemsDomain = _loanApplications.Values
                        .OrderByDescending(x => x.CreatedAt)
                        .Skip((query.PageNumber - 1) * query.PageSize)
                        .Take(query.PageSize)
                        .ToList();
                    var itemsDto = itemsDomain
                        .Select(x => x.ToListItemDto())
                        .ToList();
                    var pagedResult = new PagedResult<LoanApplicationListItemDto>(
                        Items: itemsDto,
                        PageNumber: query.PageNumber,
                        PageSize: query.PageSize,
                        TotalCount: totalCount);


                    return Result<PagedResult<LoanApplicationListItemDto>>.Success(pagedResult);
                });
            
            var loanContractServiceMock = new Mock<ILoanContractHandler>();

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