namespace LoanProcessing.Testing.Exceptions;

public sealed class TestDataCreationException 
    : Exception
{
    public TestDataCreationException(
        string message)
        : base(message)
    {
    }
}