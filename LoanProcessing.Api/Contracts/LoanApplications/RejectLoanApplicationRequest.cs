using System.ComponentModel.DataAnnotations;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record RejectLoanApplicationRequest(
    [Required]
    [MaxLength(LoanApplicationLimits.RejectionReasonMaxLength)]
    string RejectReason);