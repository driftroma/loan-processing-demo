using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanProcessing.Infrastructure.Persistence.Configurations;

public class LoanContractConfiguration : IEntityTypeConfiguration<LoanContract>
{
    public void Configure(EntityTypeBuilder<LoanContract> builder)
    {
        builder.ToTable("loan_contracts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        builder.Property(x => x.BorrowerId)
            .IsRequired();
        builder.Property(x => x.TermMonths)
            .IsRequired();
        builder.Property(x => x.StartDate)
            .IsRequired();
        builder.Property(x => x.CloseDate);
        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Metadata
            .FindNavigation(nameof(LoanContract.ScheduleItems))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.Metadata
            .FindNavigation(nameof(LoanContract.Payments))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}