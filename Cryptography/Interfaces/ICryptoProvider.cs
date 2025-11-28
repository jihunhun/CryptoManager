namespace CryptoManager.Cryptography.Interfaces;

/// <summary>
/// Provides encryption and decryption services.
/// </summary>
public interface ICryptoProvider
{
    /// <summary>
    /// Encrypts the specified plaintext string.
    /// </summary>
    /// <param name="plainText">The plaintext string to encrypt.</param>
    /// <returns>The encrypted string in the format "IV:EncryptedData" (Base64 encoded).</returns>
    /// <exception cref="ArgumentNullException">Thrown when plainText is null.</exception>
    /// <exception cref="CryptoException">Thrown when encryption fails.</exception>
    string Encrypt(string plainText);

    /// <summary>
    /// Decrypts the specified encrypted string.
    /// </summary>
    /// <param name="encryptedText">The encrypted string in the format "IV:EncryptedData".</param>
    /// <returns>The decrypted plaintext string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when encryptedText is null.</exception>
    /// <exception cref="InvalidEncryptedDataException">Thrown when the encrypted data format is invalid.</exception>
    /// <exception cref="CryptoException">Thrown when decryption fails.</exception>
    string Decrypt(string encryptedText);
}
