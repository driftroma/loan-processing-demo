using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanProcessing.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(x=>x.Id);
        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(x => x.EffectiveDate)
            .IsRequired();
        builder.Property(x => x.LoanContractId)
            .IsRequired();
        builder.HasIndex(x => new { x.LoanContractId, PaidAt = x.EffectiveDate });
        builder.Property(x => x.IdempotencyKey)
            .HasMaxLength(100)
            .IsRequired();
        builder.HasIndex(x => new {x.LoanContractId,x.IdempotencyKey})
            .IsUnique()
            .HasDatabaseName(PersistenceConstraintNames.PaymentIdempotency);
    }
}