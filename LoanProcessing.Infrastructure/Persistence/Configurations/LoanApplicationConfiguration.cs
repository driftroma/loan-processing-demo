using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Limits;
using LoanProcessing.Infrastructure.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanProcessing.Infrastructure.Persistence.Configurations;

public class LoanApplicationConfiguration : IEntityTypeConfiguration<LoanApplication>
{
    public void Configure(EntityTypeBuilder<LoanApplication> builder)
    {
        builder.ToTable("loan_applications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        builder.Property(x => x.BorrowerId)
            .IsRequired();
        builder.Property(x => x.TermMonths)
            .IsRequired();
        builder.Property(x => x.CreatedAt)
            .IsRequired();
        builder.Property(x => x.RequestedAmount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(x => x.SubmittedAt);
        builder.Property(x => x.ApprovedAt);
        builder.Property(x => x.RejectedAt);
        builder.Property(x => x.RejectionReason)
            .HasMaxLength(LoanApplicationLimits.RejectionReasonMaxLength);
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .IsRequired();
        builder.Property(x => x.IdempotencyKey)
            .HasMaxLength(100)
            .IsRequired();
        builder.HasIndex(x => new {x.BorrowerId,x.IdempotencyKey})
            .IsUnique()
            .HasDatabaseName(PersistenceConstraintNames.LoanApplicationIdempotency);
    }
}