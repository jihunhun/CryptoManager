using CryptoManager.Exceptions;

namespace CryptoManager.Core.Options;

/// <summary>
/// Configuration options for CryptoManager encryption and decryption services.
/// </summary>
public class CryptoOptions
{
    /// <summary>
    /// Gets or sets the encryption key used for AES256 encryption.
    /// Must be at least 16 characters long. Required.
    /// </summary>
    public string EncryptionKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether to use a fixed Initialization Vector (IV) for encryption.
    /// Default is false (random IV for each encryption operation).
    /// Note: Using a fixed IV is less secure but may be needed for compatibility.
    /// </summary>
    public bool UseFixedIV { get; set; } = false;

    /// <summary>
    /// Gets or sets the fixed Initialization Vector (Base64 encoded).
    /// Only used when UseFixedIV is true. Must be 16 bytes when decoded.
    /// </summary>
    public string? FixedIV { get; set; }

    /// <summary>
    /// Validates the crypto options and throws exceptions if invalid.
    /// </summary>
    /// <exception cref="EncryptionKeyException">Thrown when EncryptionKey is missing or too short.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(EncryptionKey))
        {
            throw new EncryptionKeyException("EncryptionKey is required. Please provide a valid encryption key.");
        }

        if (EncryptionKey.Length < 16)
        {
            throw new EncryptionKeyException($"EncryptionKey must be at least 16 characters long. Current length: {EncryptionKey.Length}");
        }

        if (UseFixedIV)
        {
            if (string.IsNullOrWhiteSpace(FixedIV))
            {
                throw new EncryptionKeyException("FixedIV is required when UseFixedIV is true.");
            }

            try
            {
                var ivBytes = Convert.FromBase64String(FixedIV);
                if (ivBytes.Length != 16)
                {
                    throw new EncryptionKeyException($"FixedIV must be 16 bytes when decoded. Current size: {ivBytes.Length} bytes");
                }
            }
            catch (FormatException)
            {
                throw new EncryptionKeyException("FixedIV must be a valid Base64 encoded string.");
            }
        }
    }
}
