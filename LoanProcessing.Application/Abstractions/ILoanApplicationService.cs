using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationService
{
    public Task<LoanApplication> CreateAsync(LoanContract loanContract);
}