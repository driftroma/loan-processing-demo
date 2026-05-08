

using LoanProcessing.Domain.Applications;

namespace LoanContract.Domain.Tests;

public class LoanContractTests
{
    static readonly DateTime StartDateContract = new DateTime(2020, 02, 10);
    static readonly DateTime ApproveDatecLoanApplication = new DateTime(2020, 02, 5);
    [Fact]
    public void Create_ShouldCreatedLoanContractWithValidStatusAndValidSchedule()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanProcessing.Domain.Contracts.LoanContractStatus.Active, loanContract.Status);
    }
    

    private LoanApplication GenerateApprovedLoanApplication()
    {
        Guid borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
        const int TermMonth = 60;
        const decimal RequestAmount = 100_000m;
        DateTime CreatedDate = new  DateTime(2000, 2, 1);
        DateTime SubmittedDate = new  DateTime(2000, 2, 2);
        var loanApplication =   LoanApplication.Create(borrowerId,TermMonth,RequestAmount,CreatedDate);
        loanApplication.Submit(SubmittedDate);
        loanApplication.Approve(ApproveDatecLoanApplication);
        
        return loanApplication;
    }
}