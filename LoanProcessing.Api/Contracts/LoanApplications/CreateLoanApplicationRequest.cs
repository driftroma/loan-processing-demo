using System.ComponentModel.DataAnnotations;
using LoanProcessing.Domain.Limits;

namespace LoanProcessing.Api.Contracts.LoanApplications;

public sealed record CreateLoanApplicationRequest(
    Guid BorrowerId,
    
    [Range(LoanApplicationLimits.MinTermMonths, LoanApplicationLimits.MaxTermMonths)]
    int TermMonths,
    
    decimal RequestedAmount,
    
    [Required]
    [MaxLength(LoanApplicationLimits.IdempotencyKeyMaxLength)]
    string IdempotencyKey);