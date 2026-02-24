namespace CryptoManager.ConnectionString;

/// <summary>
/// Provides connection string encryption and decryption services with automatic appsettings.json modification.
/// </summary>
public interface IConnectionStringEncryptor
{
    /// <summary>
    /// Gets the decrypted connection string from the specified configuration path.
    /// On first run with a plaintext connection string, encrypts it and saves back to appsettings.json.
    /// On subsequent runs, decrypts the encrypted connection string.
    /// </summary>
    /// <param name="configPath">The configuration path (e.g., "ConnectionStrings:Default").</param>
    /// <returns>The decrypted connection string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when configPath is null.</exception>
    /// <exception cref="FileNotFoundException">Thrown when appsettings.json is not found.</exception>
    /// <exception cref="CryptoException">Thrown when encryption/decryption fails.</exception>
    string GetDecryptedConnectionString(string configPath);

    /// <summary>
    /// Gets the decrypted connection string from the default configuration path specified in CryptoOptions.
    /// </summary>
    /// <returns>The decrypted connection string.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no default connection string config path is configured.</exception>
    string GetDecryptedConnectionString();

    /// <summary>
    /// Manually encrypts a connection string and saves it to appsettings.json.
    /// </summary>
    /// <param name="configPath">The configuration path (e.g., "ConnectionStrings:Default").</param>
    /// <param name="plainTextConnectionString">The plaintext connection string to encrypt.</param>
    /// <exception cref="ArgumentNullException">Thrown when parameters are null.</exception>
    /// <exception cref="CryptoException">Thrown when encryption fails.</exception>
    void EncryptAndSaveConnectionString(string configPath, string plainTextConnectionString);

    /// <summary>
    /// Encrypts a plaintext string with ENC: prefix.
    /// </summary>
    /// <param name="plainText">The plaintext string to encrypt.</param>
    /// <returns>The encrypted string with ENC: prefix.</returns>
    /// <exception cref="ArgumentNullException">Thrown when plainText is null.</exception>
    /// <exception cref="CryptoException">Thrown when encryption fails.</exception>
    string Encrypt(string plainText);

    /// <summary>
    /// Decrypts an encrypted string. If the string has ENC: prefix, decrypts it.
    /// If the string is plaintext (no prefix), returns it as-is.
    /// </summary>
    /// <param name="encryptedText">The encrypted string or plaintext.</param>
    /// <returns>The decrypted plaintext string.</returns>
    /// <exception cref="CryptoException">Thrown when decryption fails.</exception>
    string Decrypt(string encryptedText);

    /// <summary>
    /// Checks if a string is encrypted (has ENC: prefix).
    /// </summary>
    /// <param name="text">The string to check.</param>
    /// <returns>True if the string is encrypted, false otherwise.</returns>
    bool IsEncrypted(string text);
}
