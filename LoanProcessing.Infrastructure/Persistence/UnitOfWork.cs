using LoanProcessing.Application.Abstractions;

namespace LoanProcessing.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync()
    {
        throw new NotImplementedException();
    }
}