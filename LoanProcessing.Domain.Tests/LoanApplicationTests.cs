using System;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using Xunit;

namespace LoanProcessing.Domain.Tests;

public class LoanApplicationTests
{
    static readonly Guid _borrowerId = new Guid("26266E77-4955-4F8C-8CE5-E78CD06BEA62");
    static readonly int _termMonth = 60;
    static readonly decimal _requestAmount = 100_000m;
    static readonly DateTime _createdDate = new  DateTime(2000, 2, 1);
    static readonly DateTime _submittedDate = new  DateTime(2000, 2, 2);
    static readonly DateTime _rejectedDate = new  DateTime(2000, 2, 3);
    static readonly DateTime _approvedDate = new  DateTime(2000, 2, 3);
    static readonly string _rejectionReason = "test reason";
    
    [Fact]
    public void Create_ShouldCreateApplicationWithDraftStatus()
    {
        // 1. Arrange
      
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        
        // 3. Assert
        Assert.Equal(LoanApplicationStatus.Draft,loanApplication.Status);
    }

    [Fact]
    public void Create_ShouldThrow_When_borrowerIdIsEmpty()
    {
        // 1. Arrange
        var borrowerId = Guid.Empty;
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(borrowerId,_termMonth,_requestAmount,_createdDate));
        Assert.Equal(Messages.BorrowerIdInvalid, exception.Message);
        
    }
    
    [Fact]
    public void Create_ShouldThrow_WhenRequestedAmountIsZero()
    {
        // 1. Arrange
        
        var requestAmount = 0;
        
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(_borrowerId,_termMonth,requestAmount,_createdDate));
        Assert.Equal(Messages.RequestedAmountInvalid, exception.Message);
    }
    
    [Fact]
    public void Create_ShouldThrow_WhenRequestedAmountIsNegative()
    {
        // 1. Arrange
        
        var requestAmount = -100;
        
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(_borrowerId,_termMonth,requestAmount,_createdDate));
        Assert.Equal(Messages.RequestedAmountInvalid, exception.Message);
    }
    
    [Fact]
    public void Create_ShouldThrow_WhenCreatedDateIsDefault()
    {
        // 1. Arrange
        DateTime createdDate = default;
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(_borrowerId,_termMonth,_requestAmount,createdDate));
        Assert.Equal(Messages.CreatedAtEmpty, exception.Message);
    }
    
    [Fact]
    public void Create_ShouldThrow_When_termMonthIsZero()
    {
        // 1. Arrange
        var termMonth = 0;
        
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(_borrowerId,termMonth,_requestAmount,_createdDate));
        Assert.Equal(Messages.TermMonthInvalid, exception.Message);
    }
    
    [Fact]
    public void Create_ShouldThrow_When_termMonthIsNegative()
    {
        // 1. Arrange
        var termMonth = -1;
        
        
        // 3. Act & Assert
        var exception = Assert.Throws<ArgumentException>(()=> LoanApplication.Create(_borrowerId,termMonth,_requestAmount,_createdDate));
        Assert.Equal(Messages.TermMonthInvalid, exception.Message);
    }
    
    [Fact]
    public void Submit_ShouldChangeStatusToSubmitted_WhenApplicationIsDraft()
    {
        // 1. Arrange
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        var submitResult = loanApplication.Submit(_submittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Submitted, loanApplication.Status);
    }
    
    [Fact]
    public void Submit_ShouldSetSubmittedAt()
    {
        // 1. Arrange
      
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        var submitResult = loanApplication.Submit(_submittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(_submittedDate, loanApplication.SubmittedAt);
    }
    
    [Fact]
    public void Submit_ShouldFailWhenApplicationAlreadySubmitted()
    {
        // 1. Arrange
       
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var submitTwoTimesResult = loanApplication.Submit(_submittedDate);
        
        // 3. Assert
        Assert.True(submitTwoTimesResult.IsFailed);
        Assert.Equal(Messages.NotSubmitted, submitTwoTimesResult.Message);
        Assert.Null(loanApplication.SubmittedAt);
    }
    
    [Fact]
    public void Submit_ShouldFail_WhenSubmittedAtEarlierCreatedAt()
    {
        // 1. Arrange
      
        var submittedDate = new  DateTime(2000, 1, 1);
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        var submitResult = loanApplication.Submit(submittedDate);
        
        // 3. Assert
        Assert.True(submitResult.IsFailed);
        Assert.Equal(Messages.SubmittedAtInvalid,submitResult.Message);
        Assert.Null(loanApplication.SubmittedAt);
    }
    
    [Fact]
    public void Approve_ShouldChangeStatusToApproved_WhenApplicationIsSubmitted()
    {
        // 1. Arrange
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var approvedResult = loanApplication.Approve(_approvedDate);
        
        
        // 3. Assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Approved, loanApplication.Status);
    }
    
    [Fact]
    public void Approve_ShouldSetApprovedAt()
    {
        // 1. Arrange
       
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var approvedResult = loanApplication.Approve(_approvedDate);
        
        
        // 3. Assert
        Assert.Equal(_approvedDate, loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApplicationIsDraft()
    {
        // 1. Arrange
       
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        var approveResult = loanApplication.Approve(_approvedDate);
        
        
        // 3. Assert
        Assert.True(approveResult.IsFailed);
        Assert.Equal(Messages.NotApproved,approveResult.Message);
        Assert.Null(loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Approve_ShouldFail_WhenApproveDateEarlySubmittedDate()
    {
        // 1. Arrange
       
        var approvedDate = new  DateTime(2000, 2, 1);
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var approvedResult = loanApplication.Approve(approvedDate);

        
        
        // 3. Assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(Messages.ApprovedAtInvalid,approvedResult.Message);
        Assert.Null(loanApplication.ApprovedAt);
    }
    
    [Fact]
    public void Rejected_ShouldChangeStatusToRejected_WhenApplicationIsSubmitted()
    {
        // 1. Arrange
        
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        loanApplication.Reject(_rejectedDate,_rejectionReason);
        
        // 3. Assert
        Assert.Equal(LoanApplicationStatus.Rejected,loanApplication.Status);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Reject_ShouldSetRejectedAtAndReason()
    {
        // 1. Arrange
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        loanApplication.Reject(_rejectedDate,_rejectionReason);
        
        // 3. Assert
        Assert.Equal(_rejectedDate,loanApplication.RejectedAt);
        Assert.Equal(_rejectionReason,loanApplication.RejectionReason);
    }
    [Fact]
    public void Reject_ShouldFail_WhenApplicationIsDraft()
    {
        // 1. Arrange
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        var rejectResult = loanApplication.Reject(_rejectedDate,_rejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.NotRejected,rejectResult.Message);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Reject_ShouldFail_WhenReasonIsEmpty()
    {
        // 1. Arrange
        
        const string rejectReason = "";
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var rejectResult = loanApplication.Reject(_rejectedDate,rejectReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.EmptyReasonForRejected,rejectResult.Message);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void Reject_ShouldFail_WhenRejectedAtEarlierSubmittedAt()
    {
        // 1. Arrange
      
        var rejectDate = new  DateTime(2000, 2, 1);
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var rejectResult = loanApplication.Reject(rejectDate,_rejectionReason);
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.RejectedAtInvalid,rejectResult.Message);
        Assert.Null(loanApplication.RejectedAt);
    }
    
    [Fact]
    public void RejectedApplication_ShouldNotBeApproved()
    {
        // 1. Arrange
       
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var rejectResult = loanApplication.Reject(_rejectedDate,_rejectionReason);
        var approveResult = loanApplication.Approve(_approvedDate);
        
        // 3. Assert
        Assert.True(approveResult.IsFailed);
        Assert.Equal(Messages.NotApproved, approveResult.Message);
    }
    
    [Fact]
    public void ApprovedApplication_ShouldNotBeRejected()
    {
        // 1. Arrange
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        loanApplication.Approve(_approvedDate);
        var rejectResult = loanApplication.Reject(_rejectedDate,_rejectionReason);
        
        
        // 3. Assert
        Assert.True(rejectResult.IsFailed);
        Assert.Equal(Messages.NotRejected, rejectResult.Message);
    }
 
    private LoanApplication GenerateValidLoanApplication()
    {
        return LoanApplication.Create(_borrowerId,_termMonth,_requestAmount,_createdDate);
    }
    
    [Fact]
    public void CanCreateContract_ShouldBeFalse_WhenApplicationIsDraft()
    {
        // 1. Arrange
      
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        
        // 3. Assert
        Assert.False(loanApplication.CanCreateContract);
    }
    
    [Fact]
    public void CanCreateContract_ShouldBeTrue_WhenApplicationIsApproved()
    {
        // 1. Arrange
      
        
        // 2. Act
        var loanApplication = GenerateValidLoanApplication();
        loanApplication.Submit(_submittedDate);
        var approvedResult = loanApplication.Approve(_approvedDate);
        
        // 3. Assert
        Assert.True(loanApplication.CanCreateContract);
    }
    
}