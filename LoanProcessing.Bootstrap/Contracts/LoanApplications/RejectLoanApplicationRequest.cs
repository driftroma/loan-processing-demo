using System.ComponentModel.DataAnnotations;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Bootstrap.Contracts.LoanApplications;

public record RejectLoanApplicationRequest(
    DateTime RejectedAt,
    [property: Required]
    [property: MaxLength(LoanApplicationLimits.RejectionReasonMaxLength)]
    string RejectReason);