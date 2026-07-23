using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Contracts.LoanApplications.Enums;
using LoanProcessing.Api.Tests.Helper;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;

[Collection(ApiTestcontainerCollection.Name)]
public class LoanApplicationsApiTestcontainerTests 
{
    private readonly ApiTestcontainerWebApplicationFactory _factory;

    public LoanApplicationsApiTestcontainerTests(
        ApiTestcontainerWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_ShouldReturn201_AndPersistApplication_WhenRequestValid()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();

        var client = _factory.CreateClient();

        var borrowerId = Guid.NewGuid();

        var request = new CreateLoanApplicationRequest(
            BorrowerId: borrowerId,
            TermMonths: 12,
            RequestedAmount: 1000m,
            "abc");

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert HTTP
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdResponse = await response.Content
            .ReadFromJsonAsync<CreateLoanApplicationResponse>();

        createdResponse.Should().NotBeNull();
        createdResponse!.Id.Should().NotBeEmpty();

        // Assert database
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var savedApplication = await dbContext.Set<LoanApplication>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == createdResponse.Id);

        savedApplication.Should().NotBeNull();

        savedApplication!.Id.Should().Be(createdResponse.Id);
        savedApplication.BorrowerId.Should().Be(request.BorrowerId);
        savedApplication.TermMonths.Should().Be(request.TermMonths);
        savedApplication.RequestedAmount.Should().Be(request.RequestedAmount);
        savedApplication.CreatedAt.Should().Be(_factory.Clock.UtcNow);
        savedApplication.Status.Should().Be(LoanApplicationStatus.Draft);
    }
    
    [Fact]
    public async Task Api_ShouldReturn400_WhenRequestViolatesValidationContract()
    {
        // arrange
        await _factory.ResetDatabaseAsync();

        var client = _factory.CreateClient();

        var request = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: 12,
            RequestedAmount: 1000.123m,
            "abc");

        // act
        var response = await client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var applicationsCount = await dbContext.Set<LoanApplication>()
            .CountAsync();

        applicationsCount.Should().Be(0);
    }
    
    
    [Fact]
    public async Task GetById_ShouldReturn200_WhenApplicationExistsInDatabase()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();



        var loanApplication = ApplicationHelper.CreateDraftApplication();

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>();

        result.Should().NotBeNull();

        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.CreatedAt.Should().Be(loanApplication.CreatedAt);
        result.SubmittedAt.Should().BeNull();
        result.ApprovedAt.Should().BeNull();
        result.RejectedAt.Should().BeNull();
        result.RejectionReason.Should().BeNull();
        result.Status.Should().Be(LoanApplicationStatusResponse.Draft);
    }
    
    [Fact]
    public async Task Submit_ShouldReturn204_AndChangeStatus_WhenApplicationExists()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var createdAt   = _factory.Clock.UtcNow;           // T0
        var submittedAt = createdAt.AddDays(1);            // T1

        var loanApplication = ApplicationHelper.CreateDraftApplication(createdAt);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        _factory.Clock.UtcNow = submittedAt;
        // Act
        var requestSubmit = new SubmitLoanApplicationRequest();
        var responseSubmit = await client.PostAsJsonAsync(
            $"/api/loan-applications/{loanApplication.Id}/submit",requestSubmit);
        responseSubmit.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        var getApplicationResponse = await client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");
        
        // Assert
        getApplicationResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getApplicationResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>();

        result.Should().NotBeNull();

        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.CreatedAt.Should().Be(loanApplication.CreatedAt);
        result.SubmittedAt.Should().Be(submittedAt);
        result.ApprovedAt.Should().BeNull();
        result.RejectedAt.Should().BeNull();
        result.RejectionReason.Should().BeNull();
        result.Status.Should().Be(LoanApplicationStatusResponse.Submitted);
    }
    
    [Fact]
    public async Task Approve_ShouldReturn204_AndChangeStatus_WhenApplicationSubmitted()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        
        var loanApplication = ApplicationHelper.CreateDraftApplication();
        var createdAt   = _factory.Clock.UtcNow;           // T0
        var submittedAt = createdAt.AddDays(1);            // T1
        var approvedAt  = submittedAt.AddDays(1);          // T2
        loanApplication.Submit(submittedAt);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        _factory.Clock.UtcNow = approvedAt;
        // Act
        var requestApprove = new ApproveLoanApplicationRequest();
        var responseApprove = await client.PostAsJsonAsync(
            $"/api/loan-applications/{loanApplication.Id}/approve",requestApprove);
        responseApprove.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        var getApplicationResponse = await client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");
        
        // Assert
        getApplicationResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getApplicationResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>();

        result.Should().NotBeNull();

        result!.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.CreatedAt.Should().Be(loanApplication.CreatedAt);
        result.SubmittedAt.Should().Be(submittedAt);
        result.ApprovedAt.Should().Be(approvedAt);
        result.RejectedAt.Should().BeNull();
        result.RejectionReason.Should().BeNull();
        result.Status.Should().Be(LoanApplicationStatusResponse.Approved);
    }
    
    [Fact]
    public async Task Reject_ShouldReturn204_AndChangeStatus_WhenApplicationSubmitted()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var createdAt   = _factory.Clock.UtcNow;           // T0
        var submittedAt = createdAt.AddDays(1);            // T1
        var rejectedAt  = submittedAt.AddDays(1);          // T2
        var reason = "test reason";
        var loanApplication = ApplicationHelper.CreateDraftApplication(createdAt);
        loanApplication.Submit(submittedAt);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        _factory.Clock.UtcNow = rejectedAt;
        // Act
        var requestReject = new RejectLoanApplicationRequest(reason);
        var responseReject = await client.PostAsJsonAsync(
            $"/api/loan-applications/{loanApplication.Id}/reject",requestReject);
        responseReject.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        var getApplicationResponse = await client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");
        
        // Assert
        getApplicationResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getApplicationResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>();

        result.Should().NotBeNull();

        result.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.CreatedAt.Should().Be(loanApplication.CreatedAt);
        result.SubmittedAt.Should().Be(submittedAt);
        result.ApprovedAt.Should().BeNull();
        result.RejectedAt.Should().Be(rejectedAt);
        result.RejectionReason.Should().Be(reason);
        result.Status.Should().Be(LoanApplicationStatusResponse.Rejected);
    }
    
}