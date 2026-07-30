using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Enums;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Application.Tests.Fake;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Tests;

public class LoanApplicationHandlerTests
{
    private static readonly DateOnly CreateApplicationDate = TestUtils.GetDateOnly (2026, 1, 1);
    private const string TestReason = "testReason";

    #region Create
    [Fact]
    public async Task CreateAsync_ShouldCreateLoanApplication()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(CreateApplicationDate.ToUtcDateTimeOffset());

        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);

        var command = new CreateLoanApplicationCommand(
            BorrowerId: Guid.NewGuid(),
            TermMonths: 12,
            RequestedAmount: 100_000m,
            IdempotencyKey:"abc");
        //act
        var result = await service.CreateAsync(command);
        
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value);

        var application = repository.Items.Single();
        //assert
        Assert.Equal(command.BorrowerId, application.BorrowerId);
        Assert.Equal(command.TermMonths, application.TermMonths);
        Assert.Equal(command.RequestedAmount, application.RequestedAmount);
        Assert.Equal(LoanApplicationStatus.Draft, application.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateAsync_ShouldReturnDomainError_WhenInputInvalid()
    {
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);

        var command = new CreateLoanApplicationCommand(
            BorrowerId: Guid.Empty,
            TermMonths: 12,
            RequestedAmount: 100_000m,
            IdempotencyKey:"abc");

        var result = await service.CreateAsync(command);

        Assert.True(result.IsFailed);
        Assert.Equal(LoanApplicationErrors.BorrowerIdInvalid.Code, result.Error.Code);
        Assert.Equal(LoanApplicationErrors.BorrowerIdInvalid.Type, result.Error.Type);
        Assert.Empty(repository.Items);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    #endregion

    #region Submit
     [Fact]
    public async Task SubmitAsync_ShouldSubmitExistingApplication()
    {
        //arrange
        
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var submittedDate = CreateApplicationDate.AddDays(1);
        var fakeClock = new FakeClock(submittedDate.ToUtcDateTimeOffset());
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        
        var loanApplication = CreateDraftLoanApplication();
        await repository.AddAsync(loanApplication);
        
        var submitCommand = new SubmitLoanApplicationCommand(
            LoanApplicationId: loanApplication.Id);
        //act
        var submitResult = await service.SubmitAsync(submitCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(submittedDate.ToUtcDateTimeOffset(), storedApplication.SubmittedAt);
        Assert.Equal(LoanApplicationStatus.Submitted, storedApplication.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task SubmitAsync_ShouldFail_WhenApplicationNotFound()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);

        var submitCommand = new SubmitLoanApplicationCommand(
            LoanApplicationId: Guid.Empty);
        //act
        var submitResult = await service.SubmitAsync(submitCommand);
        var applications = repository.Items;
        //assert
        Assert.True(submitResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Code, submitResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Type, submitResult.Error.Type);
        Assert.Empty(applications);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    #endregion

    #region Approve
    [Fact]
    public async Task ApproveAsync_ShouldApproveSubmittedApplication()
    {
        //arrange
        var submittedDate = CreateApplicationDate.AddDays(1);
        var approvedDate = CreateApplicationDate.AddDays(2);
        
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(approvedDate.ToUtcDateTimeOffset());
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        
        loanApplication.Submit(submittedDate.ToUtcDateTimeOffset());
        await repository.AddAsync(loanApplication);
        var approvedCommand = new ApproveLoanApplicationCommand(
            LoanApplicationId: loanApplication.Id);
        //act
        var approvedResult = await service.ApproveAsync(approvedCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(approvedResult.IsSuccess);
        Assert.Equal(approvedDate.ToUtcDateTimeOffset(), storedApplication.ApprovedAt);
        Assert.Equal(LoanApplicationStatus.Approved, storedApplication.Status);
        Assert.Null(storedApplication.RejectedAt);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task ApproveAsync_ShouldReturnDomainError_WhenApplicationIsDraft()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        await repository.AddAsync(loanApplication);
        var approvedCommand = new ApproveLoanApplicationCommand(
            LoanApplicationId: loanApplication.Id);
        //act
        var approvedResult = await service.ApproveAsync(approvedCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Code, approvedResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.CannotApproveNotSubmitted.Type, approvedResult.Error.Type);
        Assert.Null(storedApplication.ApprovedAt);
        Assert.Equal(LoanApplicationStatus.Draft, storedApplication.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    #endregion

    #region Reject
    [Fact]
    public async Task RejectAsync_ShouldRejectSubmittedApplication()
    {
        //arrange
        var submittedDate = CreateApplicationDate.AddDays(1);
        var rejectedDate = CreateApplicationDate.AddDays(2).ToUtcDateTimeOffset();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(rejectedDate);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        
        loanApplication.Submit(submittedDate.ToUtcDateTimeOffset());
        await repository.AddAsync(loanApplication);
        var rejectCommand = new RejectLoanApplicationCommand(Reason:TestReason,
            LoanApplicationId: loanApplication.Id);
        //act
        var rejectedResult = await service.RejectAsync(rejectCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(rejectedResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Rejected, storedApplication.Status);
        Assert.Equal(rejectedDate, storedApplication.RejectedAt);
        Assert.Null(storedApplication.ApprovedAt);
        Assert.Equal(TestReason, storedApplication.RejectionReason);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RejectAsync_ShouldFail_WhenApplicationNotFound()
    {
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);

        var command = new RejectLoanApplicationCommand(
            LoanApplicationId: Guid.NewGuid(),
            Reason: TestReason);

        var result = await service.RejectAsync(command);

        Assert.True(result.IsFailed);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Code, result.Error.Code);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Type, result.Error.Type);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    #endregion

    #region Get
    [Fact]
    public async Task GetLoanApplicationByIdAsync_ShouldReturnApplication_WhenExists()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        await repository.AddAsync(loanApplication);
        var getLoanApplicationQuery = new GetLoanApplicationByIdQuery(loanApplication.Id);

        //act
        var getLoanApplicationResult = await service.GetLoanApplicationByIdAsync(getLoanApplicationQuery);
        Assert.True(getLoanApplicationResult.IsSuccess);
        var loanApplicationDto = getLoanApplicationResult.Value!;
        
        //assert
        Assert.True(getLoanApplicationResult.IsSuccess);
        Assert.Equal(loanApplication.Id,loanApplicationDto .Id );
        Assert.Equal(loanApplication.TermMonths,loanApplicationDto .TermMonths );
        Assert.Equal(loanApplication.RequestedAmount,loanApplicationDto .RequestedAmount );
        Assert.Equal(loanApplication.CreatedAt,loanApplicationDto .CreatedAt );
        Assert.Equal(LoanApplicationStatusDto.Draft, loanApplicationDto .Status);
    }
    
    [Fact]
    public async Task GetLoanApplicationByIdAsync_ShouldReturnNotFound_WhenDoesNotExist()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var getLoanApplicationQuery = new GetLoanApplicationByIdQuery(Guid.NewGuid());

        //act
        var getLoanApplicationResult = await service.GetLoanApplicationByIdAsync(getLoanApplicationQuery);
        
        //assert
        Assert.True(getLoanApplicationResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Code,getLoanApplicationResult.Error.Code );
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Type,getLoanApplicationResult.Error.Type );
    }
    
    [Fact]
    public async Task GetLoanApplicationsAsync_ShouldReturnPagedList()
    {
        //arrange
        const int pageNumber = 1;
        const int pageSize = 10;
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        await repository.AddAsync(loanApplication);
        var getLoanApplicationsQuery = new GetAllLoanApplicationsQuery(pageNumber,pageSize);

        //act
        var getLoanApplicationsResult = await service.GetLoanApplicationsAsync(getLoanApplicationsQuery);
        Assert.True(getLoanApplicationsResult.IsSuccess);
        var loanApplicationsList = getLoanApplicationsResult.Value!;
        Assert.Equal(1,loanApplicationsList.TotalCount );
        var loanApplicationExisted = loanApplicationsList.Items.Single();
        Assert.NotEmpty(loanApplicationsList.Items);
        
        //assert
        
        Assert.Equal(loanApplication.Id,loanApplicationExisted.Id );
        Assert.Equal(pageNumber,loanApplicationsList.PageNumber );
        Assert.Equal(pageSize,loanApplicationsList.PageSize );
        Assert.Equal(1,loanApplicationsList.TotalCount );
    }
    
    [Fact]
    public async Task GetLoanApplicationsAsync_ShouldFail_WhenPageNumberInvalid()
    {
        //arrange
        const int pageNumber = -1;
        const int pageSize = 10;
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        await repository.AddAsync(loanApplication);
        var getLoanApplicationsQuery = new GetAllLoanApplicationsQuery(pageNumber,pageSize);

        //act
        var getLoanApplicationsResult = await service.GetLoanApplicationsAsync(getLoanApplicationsQuery);
        //assert
        Assert.True(getLoanApplicationsResult.IsFailed);
        Assert.Equal(PagedResultErrors.InvalidPageNumber.Code,getLoanApplicationsResult.Error.Code );
        Assert.Equal(PagedResultErrors.InvalidPageNumber.Type,getLoanApplicationsResult.Error.Type );
    }
    
    [Fact]
    public async Task GetLoanApplicationsAsync_ShouldFail_WhenPageSizeInvalid()
    {
        //arrange
        const int pageNumber = 1;
        const int pageSize = 0;
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationHandler(repository, unitOfWork, fakeClock);
        var loanApplication = CreateDraftLoanApplication();
        await repository.AddAsync(loanApplication);
        var getLoanApplicationsQuery = new GetAllLoanApplicationsQuery(pageNumber,pageSize);

        //act
        var getLoanApplicationsResult = await service.GetLoanApplicationsAsync(getLoanApplicationsQuery);
        //assert
        Assert.True(getLoanApplicationsResult.IsFailed);
        Assert.Equal(PagedResultErrors.InvalidPageSize.Code,getLoanApplicationsResult.Error.Code );
        Assert.Equal(PagedResultErrors.InvalidPageSize.Type,getLoanApplicationsResult.Error.Type );
    }
    
    [Fact]
    public async Task FakeRepository_GetPage_ShouldApplySkipAndTake()
    {
        // arrange
        var repository = new FakeLoanApplicationRepository();

        var first = CreateLoanApplication(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var second = CreateLoanApplication(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero));
        var third = CreateLoanApplication(new DateTimeOffset(2026, 1, 3, 10, 0, 0, TimeSpan.Zero));
        var fourth = CreateLoanApplication(new DateTimeOffset(2026, 1, 4, 10, 0, 0, TimeSpan.Zero));
        var fifth = CreateLoanApplication(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero));

        // Добавляем специально не в порядке сортировки,
        // чтобы тест проверял не insertion order, а contract repository.
        await repository.AddAsync(third);
        await repository.AddAsync(first);
        await repository.AddAsync(fifth);
        await repository.AddAsync(second);
        await repository.AddAsync(fourth);

        // act
        var secondPage = await repository.GetPageAsync(
            pageNumber: 2,
            pageSize: 2);

        var thirdPage = await repository.GetPageAsync(
            pageNumber: 3,
            pageSize: 2);

        // assert
        Assert.Equal(2, secondPage.Count);

        Assert.Equal(
            new[] { third.Id, second.Id },
            secondPage.Select(x => x.Id).ToArray());

        Assert.Single(thirdPage);

        Assert.Equal(
            new[] { first.Id },
            thirdPage.Select(x => x.Id).ToArray());
    }
    
    [Fact]
    public async Task GetApplications_ShouldReturnSecondPage_WhenMultipleItemsExist()
    {
        // arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);

        var service = new LoanApplicationHandler(
            repository,
            unitOfWork,
            fakeClock);

        var first = CreateLoanApplication(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var second = CreateLoanApplication(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero));
        var third = CreateLoanApplication(new DateTimeOffset(2026, 1, 3, 10, 0, 0, TimeSpan.Zero));
        var fourth = CreateLoanApplication(new DateTimeOffset(2026, 1, 4, 10, 0, 0, TimeSpan.Zero));
        var fifth = CreateLoanApplication(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero));

        await repository.AddAsync(third);
        await repository.AddAsync(first);
        await repository.AddAsync(fifth);
        await repository.AddAsync(second);
        await repository.AddAsync(fourth);

        var secondPageQuery = new GetAllLoanApplicationsQuery(
            PageNumber: 2,
            PageSize: 2);

        var thirdPageQuery = new GetAllLoanApplicationsQuery(
            PageNumber: 3,
            PageSize: 2);

        // act
        var secondPageResult = await service.GetLoanApplicationsAsync(secondPageQuery);
        var thirdPageResult = await service.GetLoanApplicationsAsync(thirdPageQuery);

        // assert
        Assert.True(secondPageResult.IsSuccess);
        Assert.True(thirdPageResult.IsSuccess);

        var secondPage = secondPageResult.Value!;
        var thirdPage = thirdPageResult.Value!;

        Assert.Equal(5, secondPage.TotalCount);
        Assert.Equal(2, secondPage.PageNumber);
        Assert.Equal(2, secondPage.PageSize);
        Assert.Equal(2, secondPage.Items.Count);

        Assert.Equal(
            new[] { third.Id, second.Id },
            secondPage.Items.Select(x => x.Id).ToArray());

        Assert.Equal(5, thirdPage.TotalCount);
        Assert.Equal(3, thirdPage.PageNumber);
        Assert.Equal(2, thirdPage.PageSize);
        Assert.Single(thirdPage.Items);

        Assert.Equal(
            new[] { first.Id },
            thirdPage.Items.Select(x => x.Id).ToArray());
    }
    
   
    
    #endregion
    
    private static LoanApplication CreateLoanApplication(DateTimeOffset createdAt)
    {
        var result = LoanApplication.Create(
            borrowerId: Guid.NewGuid(),
            termMonths: 12,
            requestedAmount: 100_000m,
            createdAt: createdAt,
            idempotencyKey:"abc");

        Assert.True(result.IsSuccess);

        return result.Value!;
    }
    
    private static LoanApplication CreateDraftLoanApplication()
    {
        var result = LoanApplication.Create(
            Guid.NewGuid(),
            12,
            100_000m,
            CreateApplicationDate.ToUtcDateTimeOffset(),
            idempotencyKey:"abc");

        Assert.True(result.IsSuccess);

        return result.Value!;
    }
}