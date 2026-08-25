using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Repositories;

public class PaymentQueryRepository : IPaymentQueryRepository
{
    private readonly IDbContextFactory<LoanProcessingDbContext> _dbContextFactory;

    public PaymentQueryRepository(IDbContextFactory<LoanProcessingDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<Payment?> GetByIdempotencyKeyAsync(
        Guid loanContractId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await _dbContextFactory.CreateDbContextAsync(
                cancellationToken);

        return await dbContext
            .Set<Payment>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                payment =>
                    payment.LoanContractId == loanContractId &&
                    payment.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }
}