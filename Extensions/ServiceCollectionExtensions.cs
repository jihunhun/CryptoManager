using Microsoft.Extensions.DependencyInjection;
using CryptoManager.Core.Options;
using CryptoManager.Cryptography.Implementations;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Data;

namespace CryptoManager.Extensions;

/// <summary>
/// Extension methods for configuring CryptoManager services in an IServiceCollection.
/// CryptoManager v2.0: Pure entity encryption library. Connection string encryption
/// has moved to CoreDAL.Security (IConnectionStringProtector).
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds CryptoManager services to the specified IServiceCollection with a direct encryption key.
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <param name="encryptionKey">The encryption key (must be at least 16 characters).</param>
    /// <param name="configureOptions">Optional action to configure additional crypto options.</param>
    /// <returns>The IServiceCollection for chaining.</returns>
    public static IServiceCollection AddCryptoManager(
        this IServiceCollection services,
        string encryptionKey,
        Action<CryptoOptions>? configureOptions = null)
    {
        if (string.IsNullOrWhiteSpace(encryptionKey))
        {
            throw new ArgumentNullException(nameof(encryptionKey));
        }

        var options = new CryptoOptions
        {
            EncryptionKey = encryptionKey
        };

        configureOptions?.Invoke(options);
        options.Validate();

        return RegisterServices(services, options);
    }

    /// <summary>
    /// Adds CryptoManager services to the specified IServiceCollection using an environment variable for the encryption key.
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <param name="keyEnvironmentVariable">The name of the environment variable containing the encryption key (default: "CRYPTO_ENCRYPTION_KEY").</param>
    /// <param name="configureOptions">Optional action to configure additional crypto options.</param>
    /// <returns>The IServiceCollection for chaining.</returns>
    public static IServiceCollection AddCryptoManagerFromEnvironment(
        this IServiceCollection services,
        string keyEnvironmentVariable = "CRYPTO_ENCRYPTION_KEY",
        Action<CryptoOptions>? configureOptions = null)
    {
        if (string.IsNullOrWhiteSpace(keyEnvironmentVariable))
        {
            throw new ArgumentNullException(nameof(keyEnvironmentVariable));
        }

        var key = Environment.GetEnvironmentVariable(keyEnvironmentVariable);
        if (string.IsNullOrEmpty(key))
        {
            throw new InvalidOperationException(
                $"Environment variable '{keyEnvironmentVariable}' not found or empty. " +
                "Please set the environment variable with your encryption key.");
        }

        return AddCryptoManager(services, key, configureOptions);
    }

    /// <summary>
    /// Registers all CryptoManager services with the service collection.
    /// </summary>
    private static IServiceCollection RegisterServices(IServiceCollection services, CryptoOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<ICryptoProvider, AesCryptoProvider>();
        services.AddSingleton<IHashProvider, ShaHashProvider>();
        services.AddSingleton<EncryptedPropertyRegistry>();
        services.AddScoped<IDataEncryptor, DataEncryptor>();

        return services;
    }
}
