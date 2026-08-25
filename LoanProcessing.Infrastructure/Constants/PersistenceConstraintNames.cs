using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo(
    "LoanProcessing.Infrastructure.Tests")]

namespace LoanProcessing.Infrastructure.Constants;

internal class PersistenceConstraintNames
{
    public const string LoanApplicationIdempotency =
        "UX_loan_applications_borrower_id_idempotency_key";
    
    public const string PaymentIdempotency =
        "UX_payments_loan_contract_id_idempotency_key";
    
    
    public const string ContractPerApplication =
        "IX_loan_contracts_LoanApplicationId";
}