using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Tests.Concurrency;
using LoanProcessing.Api.Tests.Contracts;
using LoanProcessing.Api.Tests.Factories;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Api.Tests;


[Collection(ApiTestContainerCollection.Name)]
public class LoanContractsApiTestContainerTests : ApiTestContainerTestBase
{
    private static readonly ILogger<UnitOfWork> UnitOfWorkLogger =
        NullLogger<UnitOfWork>.Instance;
    public LoanContractsApiTestContainerTests(
        ApiTestContainerWebApplicationFactory factory)
        : base(factory)
    {
    }
    
    [Fact]
    public async Task CreateContract_WhenApplicationIsApproved_Returns201AndPersistsContract()
    {
        // Arrange
        var loanApplication =  LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();
        
      
        var contractStartDate = TestDates.ContractStartDate;
        
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.Set<LoanApplication>().Add(loanApplication);

            await dbContext.SaveChangesAsync();
        }
        
        var request = new CreateLoanContractRequest(
            LoanApplicationId: loanApplication.Id,
            StartDate: contractStartDate);

        // Act: create contract
        var createResponse = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert: create response
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createContractResponse = await createResponse.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>(TestJson.Options);

        createContractResponse.Should().NotBeNull();
        createContractResponse!.Id.Should().NotBeEmpty();

        // Act: get created contract
        var getResponse = await Client.GetAsync(
            $"/api/loan-contracts/{createContractResponse.Id}");

        // Assert: get response
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loadedContract = await getResponse.Content
            .ReadFromJsonAsync<LoanContractDetailResponse>(TestJson.Options);

        loadedContract.Should().NotBeNull();

        loadedContract!.Id.Should().Be(createContractResponse.Id);
        loadedContract.LoanApplicationId.Should().Be(loanApplication.Id);
        loadedContract.BorrowerId.Should().Be(loanApplication.BorrowerId);
        loadedContract.Amount.Should().Be(loanApplication.RequestedAmount);
        loadedContract.TermMonths.Should().Be(loanApplication.TermMonths);
        loadedContract.StartDate.Should().Be(contractStartDate);
        loadedContract.CloseDate.Should().BeNull();

        loadedContract.PaymentScheduleItems.Should().NotBeNull();
        loadedContract.PaymentScheduleItems.Should().HaveCount(loanApplication.TermMonths);

        loadedContract.Payments.Should().NotBeNull();
        loadedContract.Payments.Should().BeEmpty();
    }
    
    [Fact]
    public async Task CreateContract_WhenSameRequestIsSentTwice_ReturnsSameContractAndPersistsItOnce()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContextInit = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContextInit.LoanApplications.Add(application);
            await dbContextInit.SaveChangesAsync();
        }

        var request = new CreateLoanContractRequest(
            LoanApplicationId: application.Id,
            StartDate: TestDates.ContractStartDate);

        // Act
        var firstResponse = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        var secondResponse = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Created); // или 200, если решите изменить семантику

        var first = await firstResponse.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>(TestJson.Options);

        var second = await secondResponse.Content
            .ReadFromJsonAsync<CreateLoanContractResponse>(TestJson.Options);

        first.Should().NotBeNull();
        second.Should().NotBeNull();

        second!.Id.Should().Be(first!.Id);

        using var assertScope = Factory.Services.CreateScope();
        var dbContext = assertScope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        var contractsCount = await dbContext.LoanContracts
            .CountAsync(x => x.LoanApplicationId == application.Id);

        contractsCount.Should().Be(1);

        var updatedApplication = await dbContext.LoanApplications
            .AsNoTracking()
            .SingleAsync(x => x.Id == application.Id);

        updatedApplication.Status.Should().Be(LoanApplicationStatus.ContractCreated);
    }
    
    [Fact]
    public async Task CreateContract_WhenContractExistsWithDifferentStartDate_ReturnsConflict()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

            dbContext.LoanApplications.Add(application);
            await dbContext.SaveChangesAsync();
        }

        var firstRequest = new CreateLoanContractRequest(
            LoanApplicationId: application.Id,
            StartDate: TestDates.ContractStartDate);

        var secondRequest = new CreateLoanContractRequest(
            LoanApplicationId: application.Id,
            StartDate: TestDates.ContractStartDate.AddDays(1));

        // Act
        var firstResponse = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            firstRequest);

        var secondResponse = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            secondRequest);

        // Assert
        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var error = await secondResponse.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        error.Should().NotBeNull();
        error!.Code.Should().Be(
            LoanErrors.LoanContractCreationPayloadConflict.Code);
    }
    
    [Fact]
    public async Task RegisterPayment_WhenIdenticalRequestsAreSentConcurrently_ReturnsSamePaymentAndPersistsItOnce()
    {
        // Arrange
        const decimal loanAmount = 12_000m;
        const decimal paymentAmount = 1_000m;
        const string idempotencyKey =
            "concurrent-payment-request-123";

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(loanAmount)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        var initialVersion =
            contract.Version;

        var initialRemainingAmount =
            contract.RemainingAmount;

        var saveBarrier =
            new TwoRequestSaveBarrier();

        /*
         * Создаём производную test factory только для этого теста.
         *
             * Остальные API-тесты продолжат использовать
             * обычный UnitOfWork без барьера.
             */
        await using var concurrentFactory =
                Factory.WithWebHostBuilder(builder =>
                {
                    builder.ConfigureTestServices(services =>
                    {
                        services.RemoveAll<IUnitOfWork>();

                        services.AddScoped<IUnitOfWork>(
                            serviceProvider =>
                            {
                                var dbContext =
                                    serviceProvider.GetRequiredService<
                                        LoanProcessingDbContext>();

                                var realUnitOfWork =
                                    new UnitOfWork(dbContext,UnitOfWorkLogger);

                                return new GatedUnitOfWork(
                                    realUnitOfWork,
                                    saveBarrier);
                            });
                    });
                });

            /*
             * Seed выполняем через DbContext напрямую.
             *
             * Если использовать IUnitOfWork, seed тоже попадёт
             * в барьер и будет ждать второй SaveChanges.
             */
            await using (var seedScope =
                         concurrentFactory.Services.CreateAsyncScope())
            {
                var seedContext =
                    seedScope.ServiceProvider
                        .GetRequiredService<LoanProcessingDbContext>();

                seedContext.LoanApplications.Add(application);
                seedContext.LoanContracts.Add(contract);

                await seedContext.SaveChangesAsync();
            }

            using var firstClient =
                concurrentFactory.CreateClient();

            using var secondClient =
                concurrentFactory.CreateClient();

            var request = new RegisterPaymentRequest(
                EffectiveDate: TestDates.PaymentEffectiveDate,
                Amount: paymentAmount,
                IdempotencyKey: idempotencyKey);

            var endpoint =
                $"/api/loan-contracts/{contract.Id}/payments";
            Factory.Clock.UtcNow = TestTime.PaymentRecordedAt;
            // Act
            var firstRequestTask =
                firstClient.PostAsJsonAsync(
                    endpoint,
                    request);

            var secondRequestTask =
                secondClient.PostAsJsonAsync(
                    endpoint,
                    request);

            var responses =
                await Task.WhenAll(
                        firstRequestTask,
                        secondRequestTask)
                    .WaitAsync(TimeSpan.FromSeconds(30));

            // Assert HTTP results
            saveBarrier.Arrived.Should().Be(2);

            responses.Should()
                .OnlyContain(response =>
                    response.IsSuccessStatusCode);
            
            responses[0].StatusCode
                .Should()
                .Be(HttpStatusCode.OK);

            responses[1].StatusCode
                .Should()
                .Be(HttpStatusCode.OK);

            var firstPaymentResponse =
                await responses[0].Content
                    .ReadFromJsonAsync<RegisterPaymentResponse>();

            var secondPaymentResponse =
                await responses[1].Content
                    .ReadFromJsonAsync<RegisterPaymentResponse>();

            firstPaymentResponse.Should().NotBeNull();
            secondPaymentResponse.Should().NotBeNull();

            firstPaymentResponse!.Id
                .Should()
                .NotBeEmpty();

            secondPaymentResponse!.Id
                .Should()
                .Be(firstPaymentResponse.Id);

            // Assert actual PostgreSQL state
            await using var assertScope =
                concurrentFactory.Services.CreateAsyncScope();

            var assertContext =
                assertScope.ServiceProvider
                    .GetRequiredService<LoanProcessingDbContext>();

            var savedContract =
                await assertContext.LoanContracts
                    .AsNoTracking()
                    .Include(x => x.ScheduleItems)
                    .Include(x => x.Payments)
                    .SingleAsync(x => x.Id == contract.Id);

            var savedPayment =
                Assert.Single(savedContract.Payments);

            savedPayment.Id
                .Should()
                .Be(firstPaymentResponse.Id);

            savedPayment.LoanContractId
                .Should()
                .Be(contract.Id);

            savedPayment.IdempotencyKey
                .Should()
                .Be(idempotencyKey);

            savedPayment.Amount
                .Should()
                .Be(paymentAmount);

            savedPayment.EffectiveDate
                .Should()
                .Be(TestDates.PaymentEffectiveDate);

            savedContract.TotalPaymentsAmount
                .Should()
                .Be(paymentAmount);

            savedContract.RemainingAmount
                .Should()
                .Be(initialRemainingAmount - paymentAmount);

            savedContract.Version
                .Should()
                .Be(initialVersion + 1);
        }
    
    [Fact]
    public async Task RegisterPayment_WhenSameKeyWithDifferentPayloadIsSentConcurrently_PersistsOnePaymentAndReturnsConflict()
    {
        // Arrange
        const decimal loanAmount = 12_000m;

        const decimal firstPaymentAmount = 1_000m;
        const decimal secondPaymentAmount = 2_000m;

        const string idempotencyKey =
            "concurrent-payment-request-123";

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(loanAmount)
            .Build();

        var contract = LoanContractBuilder
            .Active(application)
            .Build();

        var initialVersion =
            contract.Version;

        var initialRemainingAmount =
            contract.RemainingAmount;

        var saveBarrier =
            new TwoRequestSaveBarrier();

        /*
         * Только для этого теста заменяем IUnitOfWork
         * на декоратор с барьером.
         *
         * Внутри декоратора всё равно используется
         * настоящий UnitOfWork и настоящий DbContext.
         */
        using var concurrentFactory =
            Factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IUnitOfWork>();

                    services.AddScoped<IUnitOfWork>(
                        serviceProvider =>
                        {
                            var dbContext =
                                serviceProvider.GetRequiredService<
                                    LoanProcessingDbContext>();

                            var realUnitOfWork =
                                new UnitOfWork(dbContext,UnitOfWorkLogger);

                            return new GatedUnitOfWork(
                                realUnitOfWork,
                                saveBarrier);
                        });
                });
            });

        /*
         * Seed выполняем напрямую через DbContext.
         *
         * Через IUnitOfWork сохранять нельзя,
         * иначе seed тоже остановится на барьере.
         */
        await using (var seedScope =
                     concurrentFactory.Services.CreateAsyncScope())
        {
            var seedContext =
                seedScope.ServiceProvider
                    .GetRequiredService<LoanProcessingDbContext>();

            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(contract);

            await seedContext.SaveChangesAsync();
        }

        using var firstClient =
            concurrentFactory.CreateClient();

        using var secondClient =
            concurrentFactory.CreateClient();

        /*
         * Idempotency key и дата одинаковые.
         * Отличается только сумма.
         */
        var firstRequest =
            new RegisterPaymentRequest(
                EffectiveDate: TestDates.PaymentEffectiveDate,
                Amount: firstPaymentAmount,
                IdempotencyKey: idempotencyKey);

        var secondRequest =
            new RegisterPaymentRequest(
                EffectiveDate: TestDates.PaymentEffectiveDate,
                Amount: secondPaymentAmount,
                IdempotencyKey: idempotencyKey);

        var endpoint =
            $"/api/loan-contracts/{contract.Id}/payments";
        Factory.Clock.UtcNow = TestTime.PaymentRecordedAt;
        // Act
        var firstResponseTask =
            firstClient.PostAsJsonAsync(
                endpoint,
                firstRequest);

        var secondResponseTask =
            secondClient.PostAsJsonAsync(
                endpoint,
                secondRequest);

        var responses =
            await Task.WhenAll(
                    firstResponseTask,
                    secondResponseTask)
                .WaitAsync(TimeSpan.FromSeconds(30));

        var firstResponse = responses[0];
        var secondResponse = responses[1];

        // Assert: оба запроса действительно дошли до SaveChanges
        saveBarrier.Arrived.Should().Be(2);

        // Assert: ровно один запрос завершился успешно
        responses.Count(response =>
                response.IsSuccessStatusCode)
            .Should()
            .Be(1);

        // Assert: ровно один запрос получил 409 Conflict
        responses.Count(response =>
                response.StatusCode == HttpStatusCode.Conflict)
            .Should()
            .Be(1);

        var successfulResponse =
            responses.Single(response =>
                response.IsSuccessStatusCode);

        var conflictResponse =
            responses.Single(response =>
                response.StatusCode == HttpStatusCode.Conflict);

     
        successfulResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        var successfulPaymentResponse =
            await successfulResponse.Content
                .ReadFromJsonAsync<RegisterPaymentResponse>();

        successfulPaymentResponse.Should().NotBeNull();

        successfulPaymentResponse!.Id
            .Should()
            .NotBeEmpty();

        var errorResponse =
            await conflictResponse.Content
                .ReadFromJsonAsync<ApiErrorResponse>();

        errorResponse.Should().NotBeNull();

        errorResponse!.Code
            .Should()
            .Be(
                PaymentErrors
                    .PaymentIdempotencyPayloadConflict
                    .Code);

        /*
         * Заранее неизвестно, какой запрос победит.
         *
         * Определяем сумму победителя по тому,
         * какой HTTP-ответ оказался успешным.
         */
        var winningAmount =
            firstResponse.IsSuccessStatusCode
                ? firstPaymentAmount
                : secondPaymentAmount;

        var losingAmount =
            firstResponse.IsSuccessStatusCode
                ? secondPaymentAmount
                : firstPaymentAmount;

        // Assert: фактическое состояние PostgreSQL
        await using var assertScope =
            concurrentFactory.Services.CreateAsyncScope();

        var assertContext =
            assertScope.ServiceProvider
                .GetRequiredService<LoanProcessingDbContext>();

        var savedContract =
            await assertContext.LoanContracts
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.ScheduleItems)
                .Include(x => x.Payments)
                .SingleAsync(x => x.Id == contract.Id);

        var savedPayment =
            Assert.Single(savedContract.Payments);

        // В БД находится именно платёж успешного запроса
        savedPayment.Id
            .Should()
            .Be(successfulPaymentResponse.Id);

        savedPayment.LoanContractId
            .Should()
            .Be(contract.Id);

        savedPayment.IdempotencyKey
            .Should()
            .Be(idempotencyKey);

        savedPayment.EffectiveDate
            .Should()
            .Be(TestDates.PaymentEffectiveDate);

        savedPayment.Amount
            .Should()
            .Be(winningAmount);

        // Сумма проигравшего запроса не сохранилась
        savedPayment.Amount
            .Should()
            .NotBe(losingAmount);

        // Агрегат изменился только один раз
        savedContract.TotalPaymentsAmount
            .Should()
            .Be(winningAmount);

        savedContract.RemainingAmount
            .Should()
            .Be(initialRemainingAmount - winningAmount);

        savedContract.Version
            .Should()
            .Be(initialVersion + 1);
    }
    
    [Fact]
    public async Task CreateContract_WhenStartDateIsTooLate_Returns400()
    {
        // Arrange
        var application = LoanApplicationBuilder
            .Approved()
            .WithCreatedAt(TestTime.CreatedAt)
            .WithSubmittedAt(TestTime.SubmittedAt)
            .WithApprovedAt(TestTime.ApprovedAt)
            .Build();

        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<LoanProcessingDbContext>();

        dbContext.LoanApplications.Add(application);
        await dbContext.SaveChangesAsync();

        var request = new CreateLoanContractRequest(
            LoanApplicationId: application.Id,
            StartDate: DateOnly.MaxValue);

        // Act
        var response = await Client.PostAsJsonAsync(
            "/api/loan-contracts",
            request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var error = await response.Content
            .ReadFromJsonAsync<ApiErrorResponse>();

        error.Should().NotBeNull();
        error!.Code.Should().Be(LoanErrors.StartDateTooLate.Code);
    }
}