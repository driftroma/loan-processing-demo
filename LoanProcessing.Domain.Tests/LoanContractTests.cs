using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Domain.Tests;

public class LoanContractTests
{
    static readonly DateTime StartDateContract = new DateTime(2020, 02, 10);
    static readonly DateTime ApproveDateLoanApplication = new DateTime(2020, 02, 5);
    const int TermMonth = 60;
    const decimal RequestAmount = 100_000m;
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateActiveContract()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenLoanApplicationIsDraft()
    {
        var loanApplication = GenerateDraftLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract));
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsSubmitted()
    {
        var loanApplication = GenerateSubmittedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract));
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenApplicationIsRejected()
    {
        var loanApplication = GenerateRejectedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract));
        Assert.Equal(LoanErrors.LoanApplicationStatusInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateIsDefault()
    {
        DateTime startDate = default;
        var loanApplication = GenerateApprovedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,startDate));
        Assert.Equal(LoanErrors.StartDateEmpty, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_ShouldFail_WhenStartDateBeforeApprovedAt()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var exception = Assert.Throws<ArgumentException>(() => LoanProcessing.Domain.Contracts.LoanContract.CreateFromApprovedApplication(loanApplication,ApproveDateLoanApplication.AddDays(-1)));
        Assert.Equal(LoanErrors.StartDateInvalid, exception.Message);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTermMonthsCount()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.NotEmpty(loanContract.ScheduleItems);
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_Create_InstallmentNumbersFromOneToTermMonths()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
        int[] installmentNumbers = loanContract.ScheduleItems.Select(x => x.InstallmentNumber).ToArray();
        for (int i = 1; i < TermMonth; i++)
        {
            // Сравниваем текущий элемент с предыдущим
            Assert.True(installmentNumbers[i] - installmentNumbers[i - 1] == 1, 
                $"Ошибка на индексе {i}: элемент {installmentNumbers[i]} не больше предыдущего {installmentNumbers[i - 1]} на 1.");
        }
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateDueDatesMonthlyAfterStartDate()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        
        Assert.Equal(TermMonth, loanContract.ScheduleItems.Count);
        DateTime[] dueDates = loanContract.ScheduleItems.Select(x => x.DueDate).ToArray();
        for (int i = 1; i < TermMonth; i++)
        {
            // Сравниваем текущий элемент с предыдущим
            Assert.True(dueDates[i - 1].AddMonths(1) == dueDates[i],
            $"Ошибка на индексе {i}: Даты платежей должный отличаться ровно на 1 месяц. {dueDates[i]} , {dueDates[i - 1]} " );
        }
    }
    
    [Fact]
    public void CreateFromApprovedApplication_Should_CreateScheduleWithTotalAmountEqualToContractAmount()
    {
        var loanApplication = GenerateApprovedLoanApplication();
        var loanContract = LoanContract.CreateFromApprovedApplication(loanApplication,StartDateContract);
        Assert.NotNull(loanContract);
        Assert.Equal(LoanContractStatus.Active, loanContract.Status);
        Assert.Equal(loanContract.Amount, loanContract.TotalScheduledAmount);

    }
    
    
    private LoanApplication GenerateSubmittedLoanApplication()
    {
        DateTime submittedDate = new  DateTime(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        
        return loanApplication;
    }

    private LoanApplication GenerateApprovedLoanApplication()
    {
        DateTime submittedDate = new  DateTime(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(ApproveDateLoanApplication);
        
        return loanApplication;
    }
    
    private LoanApplication GenerateRejectedLoanApplication()
    {
        DateTime submittedDate = new  DateTime(2000, 2, 2);
        DateTime rejectedDate = new  DateTime(2000, 2, 2);
        var loanApplication = GenerateDraftLoanApplication();
        loanApplication.Submit(submittedDate);
        loanApplication.Reject(rejectedDate,"test reason");
        
        return loanApplication;
    }
    
    private LoanApplication GenerateDraftLoanApplication()
    {
        Guid borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
        
        DateTime createdDate = new  DateTime(2000, 2, 1);
        var loanApplication =   LoanApplication.Create(borrowerId,TermMonth,RequestAmount,createdDate);
        
        return loanApplication;
    }
    
    
    
}