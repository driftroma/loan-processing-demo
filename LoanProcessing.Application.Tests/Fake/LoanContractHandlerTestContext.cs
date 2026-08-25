using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Application.Tests.Fake;

internal sealed class LoanContractHandlerTestContext
{
    private FakeLoanStore Store { get; }

    public FakeLoanApplicationRepository Applications { get; }

    public FakeLoanContractRepository Contracts { get; }

    private FakePaymentQueryRepository Payments { get; }

    public FakeUnitOfWork UnitOfWork { get; }

    public FakeClock Clock { get; }

    public LoanContractHandler Sut { get; }

    public LoanContractHandlerTestContext(
        DateTimeOffset? utcNow = null)
    {
        Store = new FakeLoanStore();

        Applications =
            new FakeLoanApplicationRepository(Store);

        Contracts =
            new FakeLoanContractRepository(Store);

        Payments =
            new FakePaymentQueryRepository(Contracts);

        UnitOfWork = new FakeUnitOfWork();

        Clock = new FakeClock(
            utcNow ?? TestTime.PaymentRecordedAt);

        Sut = new LoanContractHandler(
            Contracts,
            Applications,
            UnitOfWork,
            Clock,
            Payments);
    }
}