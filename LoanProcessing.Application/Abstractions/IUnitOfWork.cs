namespace LoanProcessing.Application.Abstractions;

public interface IUnitOfWork
{
    Task SaveChangesAsync();
}