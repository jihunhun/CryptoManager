namespace CryptoManager.Exceptions;

/// <summary>
/// Exception thrown when encrypted data is in an invalid format or cannot be decrypted.
/// </summary>
public class InvalidEncryptedDataException : CryptoException
{
    public InvalidEncryptedDataException()
    {
    }

    public InvalidEncryptedDataException(string message) : base(message)
    {
    }

    public InvalidEncryptedDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
