using System.Security.Cryptography;
using System.Text;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Exceptions;

namespace CryptoManager.Cryptography.Implementations;

/// <summary>
/// Provides SHA-512 cryptographic hashing.
/// </summary>
public class ShaHashProvider : IHashProvider
{
    /// <inheritdoc />
    public string ComputeHash(string input)
    {
        if (input == null)
        {
            throw new ArgumentNullException(nameof(input));
        }

        try
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            var hashBytes = ComputeHash(bytes);
            return Convert.ToBase64String(hashBytes);
        }
        catch (Exception ex) when (ex is not ArgumentNullException)
        {
            throw new CryptoException("Failed to compute hash. See inner exception for details.", ex);
        }
    }

    /// <inheritdoc />
    public bool VerifyHash(string input, string hash)
    {
        if (input == null)
        {
            throw new ArgumentNullException(nameof(input));
        }

        if (hash == null)
        {
            throw new ArgumentNullException(nameof(hash));
        }

        try
        {
            var computedHash = ComputeHash(input);
            return string.Equals(computedHash, hash, StringComparison.Ordinal);
        }
        catch (CryptoException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public byte[] ComputeHash(byte[] data)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        try
        {
            using var sha512 = SHA512.Create();
            return sha512.ComputeHash(data);
        }
        catch (Exception ex)
        {
            throw new CryptoException("Failed to compute hash from byte array. See inner exception for details.", ex);
        }
    }
}
