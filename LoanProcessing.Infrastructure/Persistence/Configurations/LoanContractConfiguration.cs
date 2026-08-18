using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Constants;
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
        builder.Property(x => x.LoanApplicationId)
            .IsRequired();
        builder.HasIndex(x => x.LoanApplicationId)
            .IsUnique()
            .HasDatabaseName(PersistenceConstraintNames.ContractPerApplication);;
        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .IsRequired();
        builder.HasMany(x => x.Payments)
            .WithOne()
            .HasForeignKey(x => x.LoanContractId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Payments)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        
        builder.HasMany(x => x.ScheduleItems)
            .WithOne()
            .HasForeignKey(x => x.LoanContractId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.ScheduleItems)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        
        builder
            .HasOne<LoanApplication>()
            .WithOne()
            .HasForeignKey<LoanContract>(x => x.LoanApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}