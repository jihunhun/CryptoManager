using System.Globalization;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Exceptions;

namespace CryptoManager.Data;

/// <summary>
/// Provides automatic encryption and decryption of object properties marked with [Encrypted] attribute.
/// Supports: string, int, long, decimal, DateTime types.
/// </summary>
public class DataEncryptor : IDataEncryptor
{
    private readonly ICryptoProvider _cryptoProvider;
    private readonly EncryptedPropertyRegistry _registry;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataEncryptor"/> class.
    /// </summary>
    public DataEncryptor(ICryptoProvider cryptoProvider, EncryptedPropertyRegistry registry)
    {
        _cryptoProvider = cryptoProvider ?? throw new ArgumentNullException(nameof(cryptoProvider));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    /// <inheritdoc />
    public T EncryptObject<T>(T obj) where T : class
    {
        if (obj == null)
        {
            throw new ArgumentNullException(nameof(obj));
        }

        var metadata = _registry.GetMetadata<T>();

        if (!metadata.HasEncryptedProperties)
        {
            return obj;
        }

        foreach (var prop in metadata.EncryptedProperties.Where(p => p.ShouldEncryptOnWrite))
        {
            try
            {
                var value = prop.PropertyInfo.GetValue(obj);
                if (value == null)
                {
                    continue;
                }

                // Convert value to string, encrypt, and set back
                var stringValue = ConvertToString(value, prop.PropertyType);
                var encryptedValue = _cryptoProvider.Encrypt(stringValue);

                // For encryption, we store the encrypted string in the property
                // This means the property must be of type string after encryption
                prop.PropertyInfo.SetValue(obj, encryptedValue);
            }
            catch (Exception ex) when (ex is not CryptoException)
            {
                throw new CryptoException(
                    $"Failed to encrypt property '{prop.PropertyName}' of type '{prop.PropertyType.Name}' in object of type '{typeof(T).Name}'.",
                    ex);
            }
        }

        return obj;
    }

    /// <inheritdoc />
    public T DecryptObject<T>(T obj) where T : class
    {
        if (obj == null)
        {
            throw new ArgumentNullException(nameof(obj));
        }

        var metadata = _registry.GetMetadata<T>();

        if (!metadata.HasEncryptedProperties)
        {
            return obj;
        }

        foreach (var prop in metadata.EncryptedProperties.Where(p => p.ShouldDecryptOnRead))
        {
            try
            {
                var value = prop.PropertyInfo.GetValue(obj);
                if (value == null)
                {
                    continue;
                }

                // Value should be an encrypted string
                if (value is not string encryptedString)
                {
                    throw new CryptoException(
                        $"Property '{prop.PropertyName}' expected to contain encrypted string data, but found type '{value.GetType().Name}'.");
                }

                // Decrypt and convert back to original type
                var decryptedString = _cryptoProvider.Decrypt(encryptedString);
                var typedValue = ConvertFromString(decryptedString, prop.PropertyType);

                prop.PropertyInfo.SetValue(obj, typedValue);
            }
            catch (Exception ex) when (ex is not CryptoException)
            {
                throw new CryptoException(
                    $"Failed to decrypt property '{prop.PropertyName}' of type '{prop.PropertyType.Name}' in object of type '{typeof(T).Name}'.",
                    ex);
            }
        }

        return obj;
    }

    /// <inheritdoc />
    public IEnumerable<T> EncryptObjects<T>(IEnumerable<T> objects) where T : class
    {
        if (objects == null)
        {
            throw new ArgumentNullException(nameof(objects));
        }

        return objects.Select(EncryptObject).ToList();
    }

    /// <inheritdoc />
    public IEnumerable<T> DecryptObjects<T>(IEnumerable<T> objects) where T : class
    {
        if (objects == null)
        {
            throw new ArgumentNullException(nameof(objects));
        }

        return objects.Select(DecryptObject).ToList();
    }

    /// <summary>
    /// Converts a value to its string representation for encryption.
    /// </summary>
    private static string ConvertToString(object value, Type type)
    {
        return type.Name switch
        {
            "String" => (string)value,
            "Int32" => ((int)value).ToString(CultureInfo.InvariantCulture),
            "Int64" => ((long)value).ToString(CultureInfo.InvariantCulture),
            "Decimal" => ((decimal)value).ToString(CultureInfo.InvariantCulture),
            "DateTime" => ((DateTime)value).ToString("o", CultureInfo.InvariantCulture), // ISO 8601 format
            _ => throw new NotSupportedException(
                $"Type '{type.Name}' is not supported for encryption. Supported types: string, int, long, decimal, DateTime.")
        };
    }

    /// <summary>
    /// Converts a decrypted string back to its original type.
    /// </summary>
    private static object ConvertFromString(string value, Type type)
    {
        try
        {
            return type.Name switch
            {
                "String" => value,
                "Int32" => int.Parse(value, CultureInfo.InvariantCulture),
                "Int64" => long.Parse(value, CultureInfo.InvariantCulture),
                "Decimal" => decimal.Parse(value, CultureInfo.InvariantCulture),
                "DateTime" => DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                _ => throw new NotSupportedException(
                    $"Type '{type.Name}' is not supported for decryption. Supported types: string, int, long, decimal, DateTime.")
            };
        }
        catch (FormatException ex)
        {
            throw new CryptoException(
                $"Failed to convert decrypted value '{value}' to type '{type.Name}'. The decrypted data may be corrupted.",
                ex);
        }
    }
}
