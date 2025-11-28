namespace CryptoManager.Cryptography.Interfaces;

/// <summary>
/// Provides cryptographic hashing services.
/// </summary>
public interface IHashProvider
{
    /// <summary>
    /// Computes a cryptographic hash of the specified input string.
    /// </summary>
    /// <param name="input">The input string to hash.</param>
    /// <returns>The hash value as a Base64 encoded string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when input is null.</exception>
    /// <exception cref="CryptoException">Thrown when hashing fails.</exception>
    string ComputeHash(string input);

    /// <summary>
    /// Verifies that the specified input matches the given hash.
    /// </summary>
    /// <param name="input">The input string to verify.</param>
    /// <param name="hash">The hash to compare against.</param>
    /// <returns>true if the input matches the hash; otherwise, false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when input or hash is null.</exception>
    bool VerifyHash(string input, string hash);

    /// <summary>
    /// Computes a cryptographic hash of the specified byte array.
    /// </summary>
    /// <param name="data">The byte array to hash.</param>
    /// <returns>The hash value as a byte array.</returns>
    /// <exception cref="ArgumentNullException">Thrown when data is null.</exception>
    /// <exception cref="CryptoException">Thrown when hashing fails.</exception>
    byte[] ComputeHash(byte[] data);
}
