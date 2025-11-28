using System.Security.Cryptography;
using System.Text;
using CryptoManager.Core.Options;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Exceptions;

namespace CryptoManager.Cryptography.Implementations;

/// <summary>
/// Provides AES-256 encryption and decryption with CBC mode and PKCS7 padding.
/// Encrypted data format: "IV:EncryptedData" (both Base64 encoded).
/// </summary>
public class AesCryptoProvider : ICryptoProvider
{
    private readonly byte[] _key;
    private readonly bool _useFixedIV;
    private readonly byte[]? _fixedIV;

    /// <summary>
    /// Initializes a new instance of the <see cref="AesCryptoProvider"/> class.
    /// </summary>
    /// <param name="options">The crypto options containing encryption key and IV settings.</param>
    /// <exception cref="EncryptionKeyException">Thrown when key derivation fails.</exception>
    public AesCryptoProvider(CryptoOptions options)
    {
        _key = DeriveKey(options.EncryptionKey);
        _useFixedIV = options.UseFixedIV;

        if (_useFixedIV && !string.IsNullOrEmpty(options.FixedIV))
        {
            _fixedIV = Convert.FromBase64String(options.FixedIV);
        }
    }

    /// <inheritdoc />
    public string Encrypt(string plainText)
    {
        if (plainText == null)
        {
            throw new ArgumentNullException(nameof(plainText));
        }

        try
        {
            using var aes = Aes.Create();
            aes.Key = _key;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            // Use fixed IV if specified, otherwise generate a random IV
            byte[] iv = _useFixedIV && _fixedIV != null ? _fixedIV : aes.IV;

            using var encryptor = aes.CreateEncryptor(aes.Key, iv);
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] encryptedBytes = PerformCryptography(plainBytes, encryptor);

            // Return format: "IV:EncryptedData" (both Base64 encoded)
            return $"{Convert.ToBase64String(iv)}:{Convert.ToBase64String(encryptedBytes)}";
        }
        catch (Exception ex) when (ex is not ArgumentNullException)
        {
            throw new CryptoException("Encryption failed. See inner exception for details.", ex);
        }
    }

    /// <inheritdoc />
    public string Decrypt(string encryptedText)
    {
        if (encryptedText == null)
        {
            throw new ArgumentNullException(nameof(encryptedText));
        }

        try
        {
            // Parse format: "IV:EncryptedData"
            var parts = encryptedText.Split(':');
            if (parts.Length != 2)
            {
                throw new InvalidEncryptedDataException(
                    $"Invalid encrypted data format. Expected 'IV:EncryptedData', but got {parts.Length} part(s).");
            }

            byte[] iv = Convert.FromBase64String(parts[0]);
            byte[] encryptedBytes = Convert.FromBase64String(parts[1]);

            if (iv.Length != 16)
            {
                throw new InvalidEncryptedDataException(
                    $"Invalid IV size. Expected 16 bytes, but got {iv.Length} bytes.");
            }

            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            byte[] decryptedBytes = PerformCryptography(encryptedBytes, decryptor);

            return Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (FormatException ex)
        {
            throw new InvalidEncryptedDataException("Invalid Base64 encoded data in encrypted text.", ex);
        }
        catch (CryptoException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CryptoException("Decryption failed. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Performs cryptographic transformation (encryption or decryption).
    /// </summary>
    private static byte[] PerformCryptography(byte[] data, ICryptoTransform cryptoTransform)
    {
        using var memoryStream = new MemoryStream();
        using var cryptoStream = new CryptoStream(memoryStream, cryptoTransform, CryptoStreamMode.Write);

        cryptoStream.Write(data, 0, data.Length);
        cryptoStream.FlushFinalBlock();

        return memoryStream.ToArray();
    }

    /// <summary>
    /// Derives a 256-bit (32-byte) encryption key from the provided password using SHA256.
    /// </summary>
    private static byte[] DeriveKey(string password)
    {
        try
        {
            using var sha256 = SHA256.Create();
            return sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        }
        catch (Exception ex)
        {
            throw new EncryptionKeyException("Failed to derive encryption key from password.", ex);
        }
    }
}
