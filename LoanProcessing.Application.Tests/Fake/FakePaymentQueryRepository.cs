using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;
namespace LoanProcessing.Application.Tests.Fake;

public sealed class FakePaymentQueryRepository : IPaymentQueryRepository
{
    private readonly FakeLoanContractRepository _contractRepository;

    // Принимаем репозиторий контрактов через конструктор
    public FakePaymentQueryRepository(FakeLoanContractRepository contractRepository)
    {
        _contractRepository = contractRepository;
    }

    public Task<Payment?> GetByIdempotencyKeyAsync(
        Guid loanContractId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        // Ищем контракт, а затем платеж внутри него
        var contract = _contractRepository.Items
            .FirstOrDefault(c => c.Id == loanContractId);
            
        var payment = contract?.Payments
            .FirstOrDefault(p => p.IdempotencyKey == idempotencyKey);
            
        return Task.FromResult(payment);
    }
}