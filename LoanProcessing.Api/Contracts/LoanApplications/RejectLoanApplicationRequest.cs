using System.ComponentModel.DataAnnotations;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record RejectLoanApplicationRequest(
    DateTime RejectedAt,
    [Required]
    [MaxLength(LoanApplicationLimits.RejectionReasonMaxLength)]
    string RejectReason);