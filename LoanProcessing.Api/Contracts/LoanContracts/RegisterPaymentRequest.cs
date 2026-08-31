using System.ComponentModel.DataAnnotations;
using LoanProcessing.Domain.Limits;

namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record RegisterPaymentRequest(
    DateOnly PaymentDate,
    decimal Amount,
    [Required]
    [MaxLength(PaymentLimits.IdempotencyKeyMaxLength)]
    string IdempotencyKey);