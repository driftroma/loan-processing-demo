using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Contracts.LoanApplications.Enums;
using LoanProcessing.Api.Tests.Contracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanProcessing.Api.Tests;

[Collection(ApiTestContainerCollection.Name)]
public class LoanApplicationsApiTestContainerTests  : ApiTestContainerTestBase
{
    public LoanApplicationsApiTestContainerTests(
        ApiTestContainerWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Create_WhenRequestIsValid_Returns201AndPersistsApplication()
    {
        // Arrange
        var borrowerId = Guid.NewGuid();

        var request = new CreateLoanApplicationRequest(
            BorrowerId: borrowerId,
            TermMonths: 12,
            RequestedAmount: 1000m,
            "abc");

        // Act
        var response = await Client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // Assert HTTP
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdResponse = await response.Content
            .ReadFromJsonAsync<CreateLoanApplicationResponse>(TestJson.Options);

        createdResponse.Should().NotBeNull();
        createdResponse!.Id.Should().NotBeEmpty();

        // Assert database
        using var scope = Factory.Services.CreateScope();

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
        savedApplication.CreatedAt.Should().Be(Factory.Clock.UtcNow);
        savedApplication.Status.Should().Be(LoanApplicationStatus.Draft);
    }
    
    [Fact]
    public async Task Create_WhenRequestedAmountHasExcessPrecision_Returns400AndDoesNotPersistApplication()
    {
        // arrange
        var request = new CreateLoanApplicationRequest(
            BorrowerId: Guid.NewGuid(),
            TermMonths: 12,
            RequestedAmount: 1000.123m,
            "abc");

        // act
        var response = await Client.PostAsJsonAsync(
            "/api/loan-applications",
            request);

        // assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await response.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        error.Should().NotBeNull();
        error!.Code.Should().Be(
            MoneyErrors.PrecisionError.Code);

        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var applicationsCount = await dbContext.Set<LoanApplication>()
            .CountAsync();

        applicationsCount.Should().Be(0);
    }
    
    [Fact]
    public async Task GetById_WhenApplicationExists_Returns200WithApplication()
    {
        // Arrange

        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(TestTime.CreatedAt)
            .Build();

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }

        // Act
        var response = await Client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>(TestJson.Options);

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
        result.CreatedAt.Should().Be(loanApplication.CreatedAt);
        result.Status.Should().Be(LoanApplicationStatusResponse.Draft);
    }
    
    [Fact]
    public async Task Submit_WhenApplicationIsDraft_Returns204AndChangesStatus()
    {
        // Arrange
        var createdAt   = TestTime.CreatedAt;           // T0
        var submittedAt = TestTime.SubmittedAt;            // T1

        var loanApplication = LoanApplicationBuilder
            .Draft()
            .WithCreatedAt(createdAt)
            .Build();

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }


        Factory.Clock.UtcNow = submittedAt;
        // Act

        var responseSubmit = await Client.PostAsync(
            $"/api/loan-applications/{loanApplication.Id}/submit",
            null);
        responseSubmit.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        var getApplicationResponse = await Client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");
        
        // Assert
        getApplicationResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getApplicationResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>(TestJson.Options);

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
    public async Task Approve_WhenApplicationIsSubmitted_Returns204AndChangesStatus()
    {
        // Arrange
        var target = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();
        
        var another = LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithRequestedAmount(5000)
            .Build();

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().AddRange(target,another);

            await dbContext.SaveChangesAsync();
        }
        
        Factory.Clock.UtcNow = TestTime.ApprovedAt;
        // Act

        var responseApprove = await Client.PostAsync(
            $"/api/loan-applications/{target.Id}/approve",
            null);
        responseApprove.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        var getApplicationResponse = await Client.GetAsync(
            $"/api/loan-applications/{target.Id}");
        
        // Assert
        getApplicationResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getApplicationResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>(TestJson.Options);

        result.Should().NotBeNull();
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();
            var states = await dbContext.LoanApplications
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Id);

            states[target.Id].Status
                .Should().Be(LoanApplicationStatus.Approved);

            states[another.Id].Status
                .Should().Be(LoanApplicationStatus.Submitted);
        }
        

        result!.Id.Should().Be(target.Id);
        result.BorrowerId.Should().Be(target.BorrowerId);
        result.TermMonths.Should().Be(target.TermMonths);
        result.RequestedAmount.Should().Be(target.RequestedAmount);
        result.CreatedAt.Should().Be(target.CreatedAt);
        result.SubmittedAt.Should().Be(TestTime.SubmittedAt);
        result.ApprovedAt.Should().Be(TestTime.ApprovedAt);
        result.RejectedAt.Should().BeNull();
        result.RejectionReason.Should().BeNull();
        result.Status.Should().Be(LoanApplicationStatusResponse.Approved);
        
    }
    
    [Fact]
    public async Task Reject_WhenApplicationIsSubmitted_Returns204AndChangesStatus()
    {
        // Arrange
  
        var reason = "test reason";
        var loanApplication =  LoanApplicationBuilder
            .Submitted()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .Build();

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }


        Factory.Clock.UtcNow = TestTime.RejectedAt;
        // Act
        var requestReject = new RejectLoanApplicationRequest(reason);
        var responseReject = await Client.PostAsJsonAsync(
            $"/api/loan-applications/{loanApplication.Id}/reject",requestReject);
        responseReject.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        var getApplicationResponse = await Client.GetAsync(
            $"/api/loan-applications/{loanApplication.Id}");
        
        // Assert
        getApplicationResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getApplicationResponse.Content
            .ReadFromJsonAsync<LoanApplicationDetailResponse>(TestJson.Options);

        result.Should().NotBeNull();

        result.Id.Should().Be(loanApplication.Id);
        result.BorrowerId.Should().Be(loanApplication.BorrowerId);
        result.TermMonths.Should().Be(loanApplication.TermMonths);
        result.RequestedAmount.Should().Be(loanApplication.RequestedAmount);
        result.CreatedAt.Should().Be(loanApplication.CreatedAt);
        result.SubmittedAt.Should().Be(TestTime.SubmittedAt);
        result.ApprovedAt.Should().BeNull();
        result.RejectedAt.Should().Be(TestTime.RejectedAt);
        result.RejectionReason.Should().Be(reason);
        result.Status.Should().Be(LoanApplicationStatusResponse.Rejected);
    }
    
}