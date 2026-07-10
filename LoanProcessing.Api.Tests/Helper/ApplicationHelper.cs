using FluentAssertions;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Api.Tests.Helper;

public static class ApplicationHelper
{
    public static LoanApplication CreateDraftApplication(
        DateTime? createdAt = null,
        int termMonths = 12,
        decimal requestedAmount = 1000m)
    {
        var result = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: termMonths,
            requestedAmount: requestedAmount,
            createdAt: createdAt ?? new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc),
            "abc");

        result.IsSuccess.Should().BeTrue();

        return result.Value!;
    }
}