using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface IPaymentQueryRepository
{
    Task<Payment?> GetByIdempotencyKeyAsync(
        Guid loanContractId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}