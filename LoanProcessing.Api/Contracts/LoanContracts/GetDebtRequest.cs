using System.ComponentModel.DataAnnotations;

namespace LoanProcessing.Api.Contracts.LoanContracts;

public sealed record GetDebtRequest (
    [Required] DateOnly OnDate);