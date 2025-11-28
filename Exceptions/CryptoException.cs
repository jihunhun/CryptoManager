namespace CryptoManager.Exceptions;

/// <summary>
/// Base exception for all CryptoManager-related errors.
/// </summary>
public class CryptoException : Exception
{
    public CryptoException()
    {
    }

    public CryptoException(string message) : base(message)
    {
    }

    public CryptoException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
