using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Persistence;
using LoanProcessing.Infrastructure.Repositories;
using LoanProcessing.Infrastructure.Tests.Fixtures;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LoanProcessing.Infrastructure.Tests;

[Collection(InfrastructureTestCollection.Name)]
public class LoanContractHandlerPaymentRecoveryTests
{
    private readonly InfrastructureTestFixture _fixture;

    public LoanContractHandlerPaymentRecoveryTests(InfrastructureTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RegisterPaymentAsync_WhenAnotherRequestCommitsBeforeSave_ResolvesPersistedPayment(
        bool differentPayload)
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var cancellationToken = timeout.Token;

        const decimal loanAmount = 1_000m;
        const string idempotencyKey = "payment-save-conflict";
        var winningAmount = differentPayload ? 900m : loanAmount;

        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(loanAmount)
            .Build();
        var contract = LoanContractBuilder.Active(application).Build();

        var markResult = application.MarkContractCreated();
        Assert.True(markResult.IsSuccess, markResult.Error?.Message);
        var initialVersion = contract.Version;

        await using (var seedContext = _fixture.CreateDbContext())
        {
            seedContext.LoanApplications.Add(application);
            seedContext.LoanContracts.Add(contract);
            await seedContext.SaveChangesAsync(cancellationToken);
        }

        // Request B uses this context. Its aggregate has no payments.
        await using var requestContext = _fixture.CreateDbContext();
        var contracts = new LoanContractRepository(requestContext);
        var loadedContract = await contracts.GetByIdAsync(contract.Id, cancellationToken);
        Assert.NotNull(loadedContract);
        Assert.Empty(loadedContract!.Payments);

        var paymentQueries = new RecordingPaymentQueryRepository(
            new PaymentQueryRepository(new FixtureDbContextFactory(_fixture)));

        var winningPaymentId = Guid.Empty;
        var unitOfWork = new BeforeSaveUnitOfWork(
            new UnitOfWork(requestContext, NullLogger<UnitOfWork>.Instance),
            async token =>
            {
                // B has already passed domain validation and added a local
                // payment, but has not persisted anything yet.
                var localPayment = Assert.Single(loadedContract.Payments);
                Assert.Equal(idempotencyKey, localPayment.IdempotencyKey);
                Assert.Equal(loanAmount, localPayment.Amount);

                // Request A commits through a separate real context.
                // This fixes the interleaving without Task.Delay or timing races.
                await using var competingContext = _fixture.CreateDbContext();
                var competingRepository = new LoanContractRepository(competingContext);
                var competingContract = await competingRepository.GetByIdAsync(
                    contract.Id, token);

                Assert.NotNull(competingContract);
                Assert.Empty(competingContract!.Payments);

                var paymentResult = competingContract.RegisterPayment(
                    TestDates.PaymentEffectiveDate,
                    winningAmount,
                    TestTime.PaymentRecordedAt,
                    idempotencyKey);

                Assert.True(paymentResult.IsSuccess, paymentResult.Error?.Message);
                await competingContext.SaveChangesAsync(token);
                winningPaymentId = paymentResult.Value;
            });

        var handler = new LoanContractHandler(
            contracts,
            new LoanApplicationRepository(requestContext),
            unitOfWork,
            new FixedClock(TestTime.PaymentRecordedAt),
            paymentQueries,
            NullLogger<LoanContractHandler>.Instance);

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: TestDates.PaymentEffectiveDate,
            Amount: loanAmount,
            IdempotencyKey: idempotencyKey);

        // Act: A commits immediately before B's real SaveChanges.
        var result = await handler.RegisterPaymentAsync(command, cancellationToken);

        // Assert: B really attempted a save and received a recoverable conflict.
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
        Assert.NotNull(unitOfWork.LastResult);
        Assert.True(unitOfWork.LastResult!.IsFailed);
        var saveError = unitOfWork.LastResult.Error!;
        Assert.True(
            saveError.Code == LoanErrors.LoanContractConcurrencyConflict.Code
            || saveError.Code == PaymentErrors.IdempotencyKeyAlreadyExists.Code,
            $"Unexpected save error: {saveError.Code}");

        // The initial query missed the payment; recovery found A's payment.
        Assert.Equal(2, paymentQueries.Results.Count);
        Assert.Null(paymentQueries.Results[0]);
        var recoveredPayment = paymentQueries.Results[1];
        Assert.NotNull(recoveredPayment);
        Assert.NotEqual(Guid.Empty, winningPaymentId);
        Assert.Equal(winningPaymentId, recoveredPayment!.Id);
        Assert.Equal(contract.Id, recoveredPayment.LoanContractId);
        Assert.Equal(winningAmount, recoveredPayment.Amount);

        // B's unsaved candidate is not the payment returned by recovery.
        var unsavedPayment = Assert.Single(loadedContract.Payments);
        Assert.NotEqual(winningPaymentId, unsavedPayment.Id);

        if (differentPayload)
        {
            Assert.True(result.IsFailed);
            Assert.Equal(
                PaymentErrors.PaymentIdempotencyPayloadConflict.Code,
                result.Error!.Code);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
        }
        else
        {
            Assert.True(result.IsSuccess, result.Error?.Message);
            Assert.Equal(winningPaymentId, result.Value);
            Assert.NotEqual(unsavedPayment.Id, result.Value);
        }

        // Verify the database, not B's dirty ChangeTracker.
        await using var assertContext = _fixture.CreateDbContext();
        var savedContract = await assertContext.LoanContracts
            .AsNoTracking()
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .SingleAsync(x => x.Id == contract.Id, cancellationToken);

        var savedPayment = Assert.Single(savedContract.Payments);
        Assert.Equal(winningPaymentId, savedPayment.Id);
        Assert.Equal(idempotencyKey, savedPayment.IdempotencyKey);
        Assert.Equal(TestDates.PaymentEffectiveDate, savedPayment.EffectiveDate);
        Assert.Equal(winningAmount, savedPayment.Amount);
        Assert.Equal(winningAmount, savedContract.TotalPaymentsAmount);
        Assert.Equal(loanAmount - winningAmount, savedContract.RemainingAmount);
        Assert.Equal(initialVersion + 1, savedContract.Version);
        Assert.False(await assertContext.Set<Payment>().AnyAsync(
            payment => payment.Id == unsavedPayment.Id,
            cancellationToken));
    }

    private sealed class BeforeSaveUnitOfWork(
        IUnitOfWork inner,
        Func<CancellationToken, Task> beforeSave) : IUnitOfWork
    {
        public int SaveChangesCallCount { get; private set; }
        public Result? LastResult { get; private set; }

        public async Task<Result> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveChangesCallCount++;
            Assert.Equal(1, SaveChangesCallCount);
            await beforeSave(cancellationToken);
            var result = await inner.SaveChangesAsync(cancellationToken);
            LastResult = result;
            return result;
        }
    }

    private sealed class RecordingPaymentQueryRepository(
        IPaymentQueryRepository inner) : IPaymentQueryRepository
    {
        public List<Payment?> Results { get; } = new();

        public async Task<Payment?> GetByIdempotencyKeyAsync(
            Guid loanContractId,
            string idempotencyKey,
            CancellationToken cancellationToken = default)
        {
            var payment = await inner.GetByIdempotencyKeyAsync(
                loanContractId, idempotencyKey, cancellationToken);
            Results.Add(payment);
            return payment;
        }
    }

    private sealed class FixtureDbContextFactory(
        InfrastructureTestFixture fixture) : IDbContextFactory<LoanProcessingDbContext>
    {
        public LoanProcessingDbContext CreateDbContext() => fixture.CreateDbContext();

        public Task<LoanProcessingDbContext> CreateDbContextAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(CreateDbContext());
        }
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
