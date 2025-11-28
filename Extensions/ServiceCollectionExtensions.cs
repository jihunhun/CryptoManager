using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CryptoManager.ConnectionString;
using CryptoManager.Core.Options;
using CryptoManager.Cryptography.Implementations;
using CryptoManager.Cryptography.Interfaces;
using CryptoManager.Data;

namespace CryptoManager.Extensions;

/// <summary>
/// Extension methods for configuring CryptoManager services in an IServiceCollection.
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
    /// Adds CryptoManager services to the specified IServiceCollection using configuration.
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <param name="configuration">The IConfiguration containing crypto options.</param>
    /// <param name="sectionName">The configuration section name (default: "CryptoOptions").</param>
    /// <returns>The IServiceCollection for chaining.</returns>
    public static IServiceCollection AddCryptoManager(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "CryptoOptions")
    {
        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        var options = configuration.GetSection(sectionName).Get<CryptoOptions>();
        if (options == null)
        {
            throw new InvalidOperationException(
                $"Failed to bind configuration section '{sectionName}' to CryptoOptions. " +
                "Ensure the section exists in your appsettings.json.");
        }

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
        // Register options as singleton
        services.AddSingleton(options);

        // Register crypto provider as singleton
        services.AddSingleton<ICryptoProvider, AesCryptoProvider>();

        // Register hash provider as singleton
        services.AddSingleton<IHashProvider, ShaHashProvider>();

        // Register encrypted property registry as singleton (for caching)
        services.AddSingleton<EncryptedPropertyRegistry>();

        // Register data encryptor as scoped (works with request-scoped data)
        services.AddScoped<IDataEncryptor, DataEncryptor>();

        // Register connection string encryptor as scoped
        services.AddScoped<IConnectionStringEncryptor, ConnectionStringEncryptor>();

        return services;
    }
}
