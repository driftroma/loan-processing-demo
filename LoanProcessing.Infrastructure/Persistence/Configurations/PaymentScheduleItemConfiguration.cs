using LoanProcessing.Domain.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanProcessing.Infrastructure.Persistence.Configurations;

public class PaymentScheduleItemConfiguration : IEntityTypeConfiguration<PaymentScheduleItem>
{
    public void Configure(EntityTypeBuilder<PaymentScheduleItem> builder)
    {
        builder.ToTable("payment_schedule_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        builder.Property(x => x.InstallmentNumber)
            .IsRequired();
        builder.Property(x => x.DueDate)
            .IsRequired();
        builder.Property(x => x.AmountDue)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(x => x.LoanContractId)
            .IsRequired();
        
        builder.HasIndex(x => new { x.LoanContractId, x.InstallmentNumber })
            .IsUnique();
        
        
    }
}