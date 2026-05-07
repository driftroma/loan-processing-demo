

using LoanProcessing.Domain.Applications;

namespace LoanContract.Domain.Tests;

public class LoanContractTests
{
    [Fact]
    public void Create_ShouldCreatedLoanContractWithValidStatusAndValidSchedule()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanProcessing.Domain.Contracts.LoanStatus.Active, loanContract.Status);
    }
    

    private LoanApplication GenerateApprovedLoanApplication()
    {
        Guid borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
        const int TermMonth = 60;
        const decimal RequestAmount = 100_000m;
        DateTime CreatedDate = new  DateTime(2000, 2, 1);
        DateTime SubmittedDate = new  DateTime(2000, 2, 2);
        DateTime ApprovedDate = new  DateTime(2000, 2, 3);
        var loanApplication =   LoanApplication.Create(borrowerId,TermMonth,RequestAmount,CreatedDate);
        loanApplication.Submit(SubmittedDate);
        loanApplication.Approve(ApprovedDate);
        
        return loanApplication;
    }
}