namespace CryptoManager.Exceptions;

/// <summary>
/// Exception thrown when there are issues with encryption keys (missing, invalid format, wrong size, etc.).
/// </summary>
public class EncryptionKeyException : CryptoException
{
    public EncryptionKeyException()
    {
    }

    public EncryptionKeyException(string message) : base(message)
    {
    }

    public EncryptionKeyException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
