namespace CryptoManager.Helpers;

/// <summary>
/// Provides utility methods for detecting encrypted data.
/// </summary>
public static class EncryptionDetector
{
    /// <summary>
    /// The prefix used to identify encrypted connection strings.
    /// </summary>
    public const string EncryptedPrefix = "ENC:";

    /// <summary>
    /// Determines whether the specified value is encrypted.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>true if the value starts with the encrypted prefix; otherwise, false.</returns>
    public static bool IsEncrypted(string? value)
    {
        return !string.IsNullOrEmpty(value) && value.StartsWith(EncryptedPrefix, StringComparison.Ordinal);
    }

    /// <summary>
    /// Removes the encryption prefix from an encrypted value.
    /// </summary>
    /// <param name="encryptedValue">The encrypted value with prefix.</param>
    /// <returns>The encrypted value without the prefix.</returns>
    public static string RemovePrefix(string encryptedValue)
    {
        if (IsEncrypted(encryptedValue))
        {
            return encryptedValue.Substring(EncryptedPrefix.Length);
        }

        return encryptedValue;
    }

    /// <summary>
    /// Adds the encryption prefix to a value.
    /// </summary>
    /// <param name="encryptedValue">The encrypted value to add prefix to.</param>
    /// <returns>The encrypted value with prefix.</returns>
    public static string AddPrefix(string encryptedValue)
    {
        return $"{EncryptedPrefix}{encryptedValue}";
    }
}
