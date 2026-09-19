using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.Commands;
using LoanProcessing.Application.Tests.Fake;
using LoanProcessing.Application.Tests.Fake.Repos;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Testing.Builders;
using LoanProcessing.Testing.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace LoanProcessing.Application.Tests;

public class LoanContractHandlerIdempotencyTests
{
    private const decimal LoanAmount = 1_000m;
    private const string IdempotencyKey = "payment-race-regression";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RegisterPaymentAsync_WhenAggregateContainsSamePayment_ReturnsExistingIdWithoutSaving(
        bool closed)
    {
        // Arrange: начальный поиск по ключу не находит платёж, но
        // впоследствии загруженный агрегат уже содержит его.
        var scenario = await CreateScenarioAsync(closed);
        var contract = scenario.Contract;
        var existingPayment = Assert.Single(contract.Payments);

        Assert.Equal(0m, contract.RemainingAmount);
        Assert.Equal(
            closed ? LoanContractStatus.Closed : LoanContractStatus.Active,
            contract.Status);
        Assert.Equal(contract.Id, existingPayment.LoanContractId);

        var initialVersion = contract.Version;
        var initialStatus = contract.Status;
        var initialCloseDate = contract.CloseDate;
        var initialPaymentIds = contract.Payments.Select(x => x.Id).ToArray();

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: existingPayment.EffectiveDate,
            Amount: existingPayment.Amount,
            IdempotencyKey: existingPayment.IdempotencyKey);

        // Act
        var result = await scenario.Handler.RegisterPaymentAsync(command);

        // Assert
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(existingPayment.Id, result.Value);
        Assert.Equal(0, scenario.UnitOfWork.SaveChangesCallCount);
        Assert.Equal(1, scenario.PaymentQueries.CallCount);

        Assert.Single(contract.Payments);
        Assert.Equal(initialPaymentIds, contract.Payments.Select(x => x.Id));
        Assert.Equal(initialVersion, contract.Version);
        Assert.Equal(initialStatus, contract.Status);
        Assert.Equal(initialCloseDate, contract.CloseDate);
        Assert.Equal(LoanAmount, contract.TotalPaymentsAmount);
        Assert.Equal(0m, contract.RemainingAmount);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task RegisterPaymentAsync_WhenAggregateContainsDifferentPayload_ReturnsConflictWithoutSaving(
        bool closed,
        bool changeAmount)
    {
        // Arrange: тот же ключ, но отличается либо сумма, либо дата платежа.
        var scenario = await CreateScenarioAsync(closed);
        var contract = scenario.Contract;
        var existingPayment = Assert.Single(contract.Payments);

        var initialVersion = contract.Version;
        var initialStatus = contract.Status;
        var initialCloseDate = contract.CloseDate;
        var initialPaymentIds = contract.Payments.Select(x => x.Id).ToArray();

        var command = new RegisterPaymentCommand(
            LoanContractId: contract.Id,
            EffectiveDate: changeAmount
                ? existingPayment.EffectiveDate
                : existingPayment.EffectiveDate.AddDays(1),
            Amount: changeAmount
                ? existingPayment.Amount - 1m
                : existingPayment.Amount,
            IdempotencyKey: existingPayment.IdempotencyKey);

        // Act
        var result = await scenario.Handler.RegisterPaymentAsync(command);

        // Assert: это должен быть конфликт полезной нагрузки, а не IsPaidOff/IsClosed.
        Assert.True(result.IsFailed);
        Assert.NotNull(result.Error);
        Assert.Equal(
            PaymentErrors.PaymentIdempotencyPayloadConflict.Code,
            result.Error!.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);

        Assert.Equal(0, scenario.UnitOfWork.SaveChangesCallCount);
        Assert.Equal(1, scenario.PaymentQueries.CallCount);
        Assert.Single(contract.Payments);
        Assert.Equal(initialPaymentIds, contract.Payments.Select(x => x.Id));
        Assert.Equal(initialVersion, contract.Version);
        Assert.Equal(initialStatus, contract.Status);
        Assert.Equal(initialCloseDate, contract.CloseDate);
        Assert.Equal(LoanAmount, contract.TotalPaymentsAmount);
        Assert.Equal(0m, contract.RemainingAmount);
    }

    private static async Task<(
        LoanContract Contract,
        LoanContractService Handler,
        FakeUnitOfWork UnitOfWork,
        ScriptedPaymentQueryRepository PaymentQueries)> CreateScenarioAsync(
            bool closed)
    {
        var application = LoanApplicationBuilder
            .Approved()
            .WithRequestedAmount(LoanAmount)
            .Build();
        

        var builder = closed
            ? LoanContractBuilder.Closed(application)
            : LoanContractBuilder.Active(application);

        var contract = builder
            .WithPayment(
                TestDates.PaymentEffectiveDate,
                LoanAmount,
                TestTime.PaymentRecordedAt,
                IdempotencyKey)
            .Build();

        var store = new FakeLoanStore();
        var applications = new FakeLoanApplicationRepository(store);
        var contracts = new FakeLoanContractRepository(store);
        var contractQueryRepository =
            new FakeLoanContractQueryRepository(store);

        // Эти объекты представляют уже сохранённое состояние в этом юнит-тесте.
        await applications.AddAsync(application);
        await contracts.AddAsync(contract);

        // Приведение типа намеренное: один null Payment, а не null params массив.
        // Второй поиск выбросит исключение, поэтому дополнительное чтение не останется незамеченным.
        var paymentQueries = new ScriptedPaymentQueryRepository((Payment?)null);
        var unitOfWork = new FakeUnitOfWork();

        var handler = new LoanContractService(
            contracts,
            applications,
            unitOfWork,
            new FakeClock(TestTime.ClosedAt),
            paymentQueries,
            NullLogger<LoanContractService>.Instance,
            contractQueryRepository);

        return (contract, handler, unitOfWork, paymentQueries);
    }
}