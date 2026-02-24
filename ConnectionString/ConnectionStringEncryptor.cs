using System.Text.Json;
using System.Text.Json.Nodes;
using CryptoManager.Core.Options;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Exceptions;
using CryptoManager.Helpers;

namespace CryptoManager.ConnectionString;

/// <summary>
/// Provides connection string encryption and decryption with automatic appsettings.json file modification.
/// </summary>
public class ConnectionStringEncryptor : IConnectionStringEncryptor
{
    private readonly ICryptoProvider _cryptoProvider;
    private readonly CryptoOptions _options;
    private readonly string _appSettingsPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectionStringEncryptor"/> class.
    /// </summary>
    /// <param name="cryptoProvider">The crypto provider for encryption/decryption.</param>
    /// <param name="options">The crypto options.</param>
    public ConnectionStringEncryptor(ICryptoProvider cryptoProvider, CryptoOptions options)
    {
        _cryptoProvider = cryptoProvider ?? throw new ArgumentNullException(nameof(cryptoProvider));
        _options = options ?? throw new ArgumentNullException(nameof(options));

        // Determine appsettings.json path
        _appSettingsPath = string.IsNullOrWhiteSpace(options.AppSettingsPath)
            ? Path.Combine(AppContext.BaseDirectory, "appsettings.json")
            : options.AppSettingsPath;
    }

    /// <inheritdoc />
    public string GetDecryptedConnectionString(string configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            throw new ArgumentNullException(nameof(configPath));
        }

        var connectionString = ReadFromAppSettings(configPath);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new CryptoException($"Connection string not found at configuration path: {configPath}");
        }

        if (EncryptionDetector.IsEncrypted(connectionString))
        {
            // Already encrypted: decrypt and return
            var encryptedValue = EncryptionDetector.RemovePrefix(connectionString);
            return _cryptoProvider.Decrypt(encryptedValue);
        }
        else
        {
            // Plaintext: encrypt and save to file
            var encrypted = _cryptoProvider.Encrypt(connectionString);
            var encryptedWithPrefix = EncryptionDetector.AddPrefix(encrypted);
            SaveToAppSettings(configPath, encryptedWithPrefix);

            // Return the original plaintext for first run
            return connectionString;
        }
    }

    /// <inheritdoc />
    public string GetDecryptedConnectionString()
    {
        if (string.IsNullOrWhiteSpace(_options.ConnectionStringConfigPath))
        {
            throw new InvalidOperationException(
                "No default connection string configuration path is set in CryptoOptions.ConnectionStringConfigPath. " +
                "Please specify the configuration path when calling GetDecryptedConnectionString(string configPath).");
        }

        return GetDecryptedConnectionString(_options.ConnectionStringConfigPath);
    }

    /// <inheritdoc />
    public void EncryptAndSaveConnectionString(string configPath, string plainTextConnectionString)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            throw new ArgumentNullException(nameof(configPath));
        }

        if (string.IsNullOrWhiteSpace(plainTextConnectionString))
        {
            throw new ArgumentNullException(nameof(plainTextConnectionString));
        }

        var encrypted = _cryptoProvider.Encrypt(plainTextConnectionString);
        var encryptedWithPrefix = EncryptionDetector.AddPrefix(encrypted);
        SaveToAppSettings(configPath, encryptedWithPrefix);
    }

    /// <summary>
    /// Reads a value from appsettings.json using the specified configuration path.
    /// </summary>
    private string? ReadFromAppSettings(string configPath)
    {
        if (!File.Exists(_appSettingsPath))
        {
            throw new FileNotFoundException($"appsettings.json not found at path: {_appSettingsPath}");
        }

        try
        {
            var jsonString = File.ReadAllText(_appSettingsPath);
            var jsonNode = JsonNode.Parse(jsonString);

            if (jsonNode == null)
            {
                return null;
            }

            // Navigate through the configuration path (e.g., "ConnectionStrings:Default")
            var pathParts = configPath.Split(':');
            JsonNode? currentNode = jsonNode;

            foreach (var part in pathParts)
            {
                if (currentNode is JsonObject jsonObject && jsonObject.ContainsKey(part))
                {
                    currentNode = jsonObject[part];
                }
                else
                {
                    return null;
                }
            }

            return currentNode?.GetValue<string>();
        }
        catch (JsonException ex)
        {
            throw new CryptoException($"Failed to parse appsettings.json at path: {_appSettingsPath}", ex);
        }
        catch (Exception ex)
        {
            throw new CryptoException($"Failed to read from appsettings.json at path: {_appSettingsPath}", ex);
        }
    }

    /// <summary>
    /// Saves a value to appsettings.json using the specified configuration path.
    /// Preserves JSON formatting and only modifies the target value.
    /// </summary>
    private void SaveToAppSettings(string configPath, string value)
    {
        if (!File.Exists(_appSettingsPath))
        {
            throw new FileNotFoundException($"appsettings.json not found at path: {_appSettingsPath}");
        }

        try
        {
            var jsonString = File.ReadAllText(_appSettingsPath);
            var jsonNode = JsonNode.Parse(jsonString);

            if (jsonNode == null)
            {
                throw new CryptoException("Failed to parse appsettings.json: root node is null.");
            }

            // Navigate through the configuration path and set the value
            var pathParts = configPath.Split(':');
            JsonNode? currentNode = jsonNode;

            for (int i = 0; i < pathParts.Length - 1; i++)
            {
                var part = pathParts[i];

                if (currentNode is JsonObject jsonObject)
                {
                    if (!jsonObject.ContainsKey(part))
                    {
                        jsonObject[part] = new JsonObject();
                    }
                    currentNode = jsonObject[part];
                }
                else
                {
                    throw new CryptoException($"Invalid configuration path: {configPath}. Cannot navigate to '{part}'.");
                }
            }

            // Set the final value
            var lastPart = pathParts[^1];
            if (currentNode is JsonObject finalObject)
            {
                finalObject[lastPart] = value;
            }
            else
            {
                throw new CryptoException($"Invalid configuration path: {configPath}. Parent is not a JSON object.");
            }

            // Write back to file with indentation
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var updatedJson = jsonNode.ToJsonString(options);
            File.WriteAllText(_appSettingsPath, updatedJson);
        }
        catch (JsonException ex)
        {
            throw new CryptoException($"Failed to parse or serialize appsettings.json at path: {_appSettingsPath}", ex);
        }
        catch (CryptoException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CryptoException($"Failed to save to appsettings.json at path: {_appSettingsPath}", ex);
        }
    }

    /// <inheritdoc />
    public string Encrypt(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
        {
            throw new ArgumentNullException(nameof(plainText));
        }

        var encrypted = _cryptoProvider.Encrypt(plainText);
        return EncryptionDetector.AddPrefix(encrypted);
    }

    /// <inheritdoc />
    public string Decrypt(string encryptedText)
    {
        if (string.IsNullOrWhiteSpace(encryptedText))
        {
            return encryptedText;
        }

        if (EncryptionDetector.IsEncrypted(encryptedText))
        {
            var encryptedValue = EncryptionDetector.RemovePrefix(encryptedText);
            return _cryptoProvider.Decrypt(encryptedValue);
        }

        // Not encrypted - return as-is
        return encryptedText;
    }

    /// <inheritdoc />
    public bool IsEncrypted(string text)
    {
        return EncryptionDetector.IsEncrypted(text);
    }
}
