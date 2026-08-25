using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake;

public sealed class FakeLoanStore
{
    public Dictionary<Guid, LoanApplication> Applications { get; } = new();

    public Dictionary<Guid, LoanContract> Contracts { get; } = new();
}