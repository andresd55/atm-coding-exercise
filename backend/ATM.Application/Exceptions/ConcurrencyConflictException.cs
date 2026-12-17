namespace ATM.Application.Exceptions;

public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException()
        : base("The account was modified by another operation. Please try again.")
    {
    }

    public ConcurrencyConflictException(Exception innerException)
        : base(
            "The account was modified by another operation. Please try again.",
            innerException)
    {
    }
}