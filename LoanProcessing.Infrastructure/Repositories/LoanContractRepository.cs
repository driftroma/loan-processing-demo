using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Infrastructure.Repositories;

public class LoanContractRepository : ILoanContractRepository
{
    public Task<LoanContract?> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException();
    }

    public Task AddAsync(LoanContract loanContract)
    {
        throw new NotImplementedException();
    }
}