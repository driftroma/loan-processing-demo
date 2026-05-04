using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Domain.Tests;

public class LoanApplicationTests
{
    [Fact]
    public void StatusLoanApplicationAftereCreate()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var countMonth = 10;
        var countYear = 60;
        var createdDate = DateTime.Now;
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,countMonth,countYear,createdDate);
        
        // 3. Assert
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }
}