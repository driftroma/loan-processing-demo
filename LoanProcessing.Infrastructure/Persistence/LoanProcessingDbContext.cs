using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Persistence;

public class LoanProcessingDbContext  : DbContext
{
    public LoanProcessingDbContext(DbContextOptions<LoanProcessingDbContext> options)
        : base(options)
    { }
    public DbSet<LoanApplication> LoanApplications => Set<LoanApplication>();
    public DbSet<LoanContract> LoanContracts => Set<LoanContract>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(LoansPersistenceConstants.Schema);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(LoanProcessingDbContext).Assembly);
    }
    
}