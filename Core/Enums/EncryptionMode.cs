namespace CryptoManager.Core.Enums;

/// <summary>
/// Defines the encryption and hashing algorithms supported by CryptoManager.
/// </summary>
public enum EncryptionMode
{
    /// <summary>
    /// AES-256 encryption with CBC mode and PKCS7 padding.
    /// </summary>
    AES256,

    /// <summary>
    /// SHA-512 cryptographic hash function.
    /// </summary>
    SHA512
}
