using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.Tests.Fake.Repos;
using LoanProcessing.Testing.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Application.Tests.Fake;

internal sealed class LoanContractHandlerTestContext
{
    private FakeLoanStore Store { get; }

    public FakeLoanApplicationRepository Applications { get; }

    public FakeLoanContractRepository Contracts { get; }

    private FakePaymentQueryRepository Payments { get; }

    public FakeUnitOfWork UnitOfWork { get; }

    public FakeClock Clock { get; }

    public LoanContractService Sut { get; }
    public FakeLoanContractQueryRepository ContractQueries { get; }

    private readonly ILogger<LoanContractService> _unitOfWorkLogger =
        NullLogger<LoanContractService>.Instance;

    public LoanContractHandlerTestContext(
        DateTimeOffset? utcNow = null)
    {
        Store = new FakeLoanStore();

        Applications =
            new FakeLoanApplicationRepository(Store);

        Contracts =
            new FakeLoanContractRepository(Store);

        Payments =
            new FakePaymentQueryRepository(Store);

        UnitOfWork = new FakeUnitOfWork();

        Clock = new FakeClock(
            utcNow ?? TestTime.PaymentRecordedAt);

        ContractQueries = new FakeLoanContractQueryRepository(Store);
        
        Sut = new LoanContractService(
            Contracts,
            Applications,
            UnitOfWork,
            Clock,
            Payments,
            _unitOfWorkLogger,
            ContractQueries);
    }
}