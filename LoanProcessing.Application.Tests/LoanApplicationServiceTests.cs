using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Enums;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Application.Tests.Fake;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Application.Tests;

public class LoanApplicationServiceTests
{
    private static readonly ILogger<LoanApplicationService> UnitOfWorkLogger =
        NullLogger<LoanApplicationService>.Instance;
    
    #region Create
    [Fact]
    public async Task CreateAsync_ShouldCreateLoanApplication()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.CreatedAt);

        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);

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
        Assert.Equal(fakeClock.UtcNow, application.CreatedAt);
        Assert.Equal(command.IdempotencyKey, application.IdempotencyKey);
        Assert.Equal(0, application.Version);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task CreateAsync_ShouldReturnDomainError_WhenInputInvalid()
    {
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);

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
    
    [Fact]
    public async Task CreateAsync_WhenSameIdempotencyKeyAndPayload_ReturnsExistingApplication()
    {
        // Arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        var existing =
            LoanApplicationBuilder
                .Draft()
                .WithIdempotencyKey("key-1")
                .Build();

        await repository.AddAsync(existing);
        
        var command =
            new CreateLoanApplicationCommand(
                existing.BorrowerId,
                existing.TermMonths,
                existing.RequestedAmount,
                "key-1");

        // Act

        var result =
            await service.CreateAsync(command);
        
        // Assert

        Assert.True(result.IsSuccess);

        Assert.Equal(
            existing.Id,
            result.Value);
    }
    
    [Fact]
    public async Task CreateAsync_WhenSameKeyDifferentPayload_ReturnsConflict()
    {
        // Arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        var existing =
            LoanApplicationBuilder
                .Draft()
                .WithIdempotencyKey("key-1")
                .WithRequestedAmount(1000)
                .Build();


        await repository.AddAsync(existing);
        
        var command =
            new CreateLoanApplicationCommand(
                existing.BorrowerId,
                24,
                5000,
                "key-1");

        // Act
        var result =
            await service.CreateAsync(command);

        // Assert
        Assert.True(result.IsFailed);
        Assert.Equal(
            LoanApplicationErrors.IdempotencyKeyPayloadConflict.Code,
            result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_WhenSameIdempotencyKeyAndSamePayload_ReturnsExistingApplication()
    {
        // Arrange
        // Act
        // Assert
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        var existing =
            LoanApplicationBuilder
                .Draft()
                .WithIdempotencyKey("key-1")
                .WithRequestedAmount(1000)
                .Build();
        // Act
        await repository.AddAsync(existing);
        
        var command =
            new CreateLoanApplicationCommand(
                existing.BorrowerId,
                12,
                1000,
                "key-1");

        // Act
        var result =
            await service.CreateAsync(command);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            existing.Id,
            result.Value);
    }
    
    #endregion

    #region Submit
     [Fact]
    public async Task SubmitAsync_ShouldSubmitExistingApplication()
    {
        //arrange
        var application = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.SubmittedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        
        await repository.AddAsync(application);
        
        var submitCommand = new SubmitLoanApplicationCommand(
            LoanApplicationId: application.Id);
        //act
        var submitResult = await service.SubmitAsync(submitCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(submitResult.IsSuccess);
        Assert.Equal(TestTime.SubmittedAt, storedApplication.SubmittedAt);
        Assert.Equal(LoanApplicationStatus.Submitted, storedApplication.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task SubmitAsync_ShouldFail_WhenApplicationNotFound()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.SubmittedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);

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
        // Arrange
        var application = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        var repository = new FakeLoanApplicationRepository();
        await repository.AddAsync(application);

        var unitOfWork = new FakeUnitOfWork();
        var clock = new FakeClock(TestTime.ApprovedAt);

        var handler = new LoanApplicationService(
            repository,
            unitOfWork,
            clock,
            UnitOfWorkLogger);

        var command = new ApproveLoanApplicationCommand(application.Id);

        // Act
        var result = await handler.ApproveAsync(command);

        // Assert
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(LoanApplicationStatus.Approved, application.Status);
        Assert.Equal(TestTime.ApprovedAt, application.ApprovedAt);
        Assert.Equal(TestTime.SubmittedAt, application.SubmittedAt);
        Assert.Equal(TestTime.CreatedAt, application.CreatedAt);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task ApproveAsync_ShouldReturnDomainError_WhenApplicationIsDraft()
    {
        //arrange
        var application = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        await repository.AddAsync(application);
        var approvedCommand = new ApproveLoanApplicationCommand(
            LoanApplicationId: application.Id);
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
    
    [Fact]
    public async Task Approve_WhenApplicationNotFound_ReturnsNotFound()
    {
        //arrange
        var application = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        await repository.AddAsync(application);
        var approvedCommand = new ApproveLoanApplicationCommand(
            LoanApplicationId: Guid.Empty);
        //act
        var approvedResult = await service.ApproveAsync(approvedCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Code, approvedResult.Error.Code);
        Assert.Equal(NotFoundErrors.LoanApplicationNotFound.Type, approvedResult.Error.Type);
        Assert.Null(storedApplication.ApprovedAt);
        Assert.Equal(LoanApplicationStatus.Submitted, storedApplication.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task Approve_WhenUnitOfWorkFails_ReturnsError()
    {
        //arrange
        var application = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.SaveResult = Result.Failed(LoanApplicationErrors.IdempotencyKeyAlreadyExists);
        var fakeClock = new FakeClock(TestTime.ApprovedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        await repository.AddAsync(application);
        var approvedCommand = new ApproveLoanApplicationCommand(
            LoanApplicationId: application.Id);
        //act
        var approvedResult = await service.ApproveAsync(approvedCommand);
        //assert
        Assert.True(approvedResult.IsFailed);
        Assert.Equal(LoanApplicationErrors.IdempotencyKeyAlreadyExists.Code, approvedResult.Error.Code);
        Assert.Equal(LoanApplicationErrors.IdempotencyKeyAlreadyExists.Type, approvedResult.Error.Type);

    }
    
    #endregion

    #region Reject
    [Fact]
    public async Task RejectAsync_ShouldRejectSubmittedApplication()
    {
        //arrange
        const string testReason = "testReason";
        var application = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
       
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.RejectedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        await repository.AddAsync(application);
        var rejectCommand = new RejectLoanApplicationCommand(Reason:testReason,
            LoanApplicationId: application.Id);
        //act
        var rejectedResult = await service.RejectAsync(rejectCommand);
        var storedApplication  = repository.Items.Single();
        //assert
        Assert.True(rejectedResult.IsSuccess);
        Assert.Equal(LoanApplicationStatus.Rejected, storedApplication.Status);
        Assert.Equal(TestTime.RejectedAt, storedApplication.RejectedAt);
        Assert.Null(storedApplication.ApprovedAt);
        Assert.Equal(testReason, storedApplication.RejectionReason);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
    
    [Fact]
    public async Task RejectAsync_ShouldFail_WhenApplicationNotFound()
    {
        const string testReason = "testReason";
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);

        var command = new RejectLoanApplicationCommand(
            LoanApplicationId: Guid.NewGuid(),
            Reason: testReason);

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
        var application = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.CreatedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
        await repository.AddAsync(application);
        var getLoanApplicationQuery = new GetLoanApplicationByIdQuery(application.Id);

        //act
        var getLoanApplicationResult = await service.GetLoanApplicationByIdAsync(getLoanApplicationQuery);
        Assert.True(getLoanApplicationResult.IsSuccess);
        var loanApplicationDto = getLoanApplicationResult.Value!;
        
        //assert
        Assert.True(getLoanApplicationResult.IsSuccess);
        Assert.Equal(application.Id,loanApplicationDto .Id );
        Assert.Equal(application.TermMonths,loanApplicationDto .TermMonths );
        Assert.Equal(application.RequestedAmount,loanApplicationDto .RequestedAmount );
        Assert.Equal(application.CreatedAt,loanApplicationDto .CreatedAt );
        Assert.Equal(LoanApplicationStatusDto.Draft, loanApplicationDto .Status);
    }
    
    [Fact]
    public async Task GetLoanApplicationByIdAsync_ShouldReturnNotFound_WhenDoesNotExist()
    {
        //arrange
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.CreatedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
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
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.CreatedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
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
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(TestTime.CreatedAt);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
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
        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();
        var repository = new FakeLoanApplicationRepository();
        var unitOfWork = new FakeUnitOfWork();
        var fakeClock = new FakeClock(default);
        var service = new LoanApplicationService(repository, unitOfWork, fakeClock, UnitOfWorkLogger);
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
        var firstCreatedDate = TestTime.CreatedAt;
        var secondCreatedDate = firstCreatedDate.AddDays(1);
        var thirdCreatedDate = firstCreatedDate.AddDays(2);
        var fourthCreatedDate = firstCreatedDate.AddDays(3);
        var fifthCreatedDate = firstCreatedDate.AddDays(4);
        
        var first = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(firstCreatedDate)
            .Build();
        
        var second = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(secondCreatedDate)
            .Build();
        
        var third = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(thirdCreatedDate)
            .Build();
        
        var fourth = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(fourthCreatedDate)
            .Build();
        
        var fifth = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(fifthCreatedDate)
            .Build();
        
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
        var fakeClock = new FakeClock(TestTime.CreatedAt);

        var service = new LoanApplicationService(
            repository,
            unitOfWork,
            fakeClock,
            UnitOfWorkLogger);

        var firstCreatedDate = TestTime.CreatedAt;
        var secondCreatedDate = firstCreatedDate.AddDays(1);
        var thirdCreatedDate = firstCreatedDate.AddDays(2);
        var fourthCreatedDate = firstCreatedDate.AddDays(3);
        var fifthCreatedDate = firstCreatedDate.AddDays(4);
        
        var first = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(firstCreatedDate)
            .Build();
        
        var second = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(secondCreatedDate)
            .Build();
        
        var third = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(thirdCreatedDate)
            .Build();
        
        var fourth = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(fourthCreatedDate)
            .Build();
        
        var fifth = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(fifthCreatedDate)
            .Build();
        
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
}