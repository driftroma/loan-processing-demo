using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Domain.Tests;

public class LoanApplicationTests
{
    [Fact]
    public void Create_ShouldCreateApplicationWithDraftStatus()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = DateTime.Now;
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        
        // 3. Assert
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }

    [Fact]
    public void Create_ShouldThrow_WhenBorrowerIdIsEmpty()
    {
        // 1. Arrange
        var borrowerId = Guid.Empty;
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = DateTime.Now;
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate));
        Assert.Equal(Messages.BorrowerIdInvalid, exception.Message);
        
    }
    
    [Fact]
    public void Create_ShouldThrow_WhenRequestedAmountIsZero()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 0;
        var createdDate = DateTime.Now;
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate));
        Assert.Equal(Messages.RequestedAmountInvalid, exception.Message);
    }
    
    [Fact]
    public void Submit_ShouldChangeStatusToSubmitted_WhenApplicationIsDraft()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = DateTime.Now;
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        var submitResult = loanApplication.Submit(DateTime.Now.AddDays(1));
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
    }
    
    [Fact]
    public void Submit_ShouldSetSubmittedAt()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        var submitResult = loanApplication.Submit(submittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(submittedDate, loanApplication.SubmittedAt);
    }
    
    [Fact]
    public void Submit_ShouldFailWhenApplicationAlreadySubmitted()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        var submitTwoTimesResult = loanApplication.Submit(submittedDate);
        
        // 3. Assert
        Assert.True(submitTwoTimesResult.IsFailed);
        Assert.Equal(Messages.NotSubmitted, submitTwoTimesResult.Message);
    }
    
    [Fact]
    public void Approve_ShouldChangeStatusToApprove_WhenApplicationIsSubmitted()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var approvedDate = new  DateTime(2000, 2, 3);
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        var approvedResult = loanApplication.Approve(approvedDate);
        
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Approved, loanApplication.Status);
    }
    
    [Fact]
    public void Approve_ShouldSetApprovedAt()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var approvedDate = new  DateTime(2000, 2, 3);
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        
        
        // 3. Assert
        Assert.Equal(approvedDate, loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApplicationIsDraft()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var approvedDate = new  DateTime(2000, 2, 3);
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        var approveResult = loanApplication.Approve(approvedDate);
        
        
        // 3. Assert
        Assert.True(approveResult.IsFailed);
        Assert.Equal(Messages.NotApproved,approveResult.Message);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApproveDateEarlySubmittedDate()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var approvedDate = new  DateTime(2000, 2, 1);
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        var approvedResult = loanApplication.Approve(approvedDate);

        
        
        // 3. Assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(Messages.ApprovedAtInvalid,approvedResult.Message);
    }
    
    [Fact]
    public void Rejected_ShouldChangeStatusToRejected_WhenApplicationIsSubmitted()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 1000_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var rejectDate = new  DateTime(2000, 2, 3);
        const string rejectReason = "sum is great";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        loanApplication.Reject(rejectDate,rejectReason);
        
        // 3. Assert
        Assert.Equal(LoanApplicationStatus.Rejected,loanApplication.Status);
    }
    
    [Fact]
    public void Reject_ShouldSetRejectedAtAndReason()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 1000_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var rejectDate = new  DateTime(2000, 2, 3);
        const string rejectReason = "sum is great";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        loanApplication.Reject(rejectDate,rejectReason);
        
        // 3. Assert
        Assert.Equal(rejectDate,loanApplication.RejectedAt);
        Assert.Equal(rejectReason,loanApplication.RejectedReason);
    }
    [Fact]
    public void Reject_ShouldFail_WhenApplicationIsDraft()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 1000_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var rejectDate = new  DateTime(2000, 2, 3);
        const string rejectReason = "sum is great";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        var rejectResult = loanApplication.Reject(rejectDate,rejectReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.NotRejected,rejectResult.Message);
    }
    
    [Fact]
    public void Reject_ShouldFail_WhenReasonIsEmpty()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 1000_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var rejectDate = new  DateTime(2000, 2, 3);
        const string rejectReason = "";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        var rejectResult = loanApplication.Reject(rejectDate,rejectReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.EmptyReasonForRejected,rejectResult.Message);
    }
    
    [Fact]
    public void Reject_ShouldFail_WhenSubmittedAtIsGreatThenRejectedAt()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 1000_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var rejectDate = new  DateTime(2000, 2, 1);
        const string rejectReason = "test";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        var rejectResult = loanApplication.Reject(rejectDate,rejectReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.RejectedAtInvalid,rejectResult.Message);
    }
    
    [Fact]
    public void RejectedApplication_ShouldNotBeApproved()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 1000_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var rejectDate = new  DateTime(2000, 2, 3);
        var approveDate = new  DateTime(2000, 2, 3);
        const string rejectReason = "sum is great";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        loanApplication.Reject(rejectDate,rejectReason);
        var approveResult = loanApplication.Approve(approveDate);
        
        // 3. Assert
        Assert.True(approveResult.IsFailed);
        Assert.Equal(Messages.NotApproved, approveResult.Message);
    }
    
    [Fact]
    public void ApprovedApplication_ShouldNotBeRejected()
    {
        // 1. Arrange
        var borrowerId = Guid.NewGuid();
        var termMonth = 60;
        var requestAmount = 100_000m;
        var createdDate = new  DateTime(2000, 2, 1);
        var submittedDate = new  DateTime(2000, 2, 2);
        var approvedDate = new  DateTime(2000, 2, 3);
        var rejectDate = new  DateTime(2000, 2, 3);
        const string rejectReason = "sum is great";
        
        // 2. Act
        var loanApplication = LoanApplication.Create(borrowerId,termMonth,requestAmount,createdDate);
        loanApplication.Submit(submittedDate);
        loanApplication.Approve(approvedDate);
        var rejectResult = loanApplication.Reject(rejectDate,rejectReason);
        
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.NotRejected, rejectResult.Message);
    }
    
    
}