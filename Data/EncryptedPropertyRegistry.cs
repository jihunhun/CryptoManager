using System.Collections.Concurrent;
using System.Reflection;
using CryptoManager.Core.Attributes;

namespace CryptoManager.Data;

/// <summary>
/// Registry for caching reflection metadata of types with [Encrypted] attributes.
/// Thread-safe singleton pattern similar to DapperExtension's ProcedureRegistry.
/// </summary>
public class EncryptedPropertyRegistry
{
    private readonly ConcurrentDictionary<Type, EncryptedTypeMetadata> _cache = new();

    /// <summary>
    /// Gets or creates metadata for the specified type.
    /// Results are cached for performance.
    /// </summary>
    /// <typeparam name="T">The type to get metadata for.</typeparam>
    /// <returns>The encrypted type metadata.</returns>
    public EncryptedTypeMetadata GetMetadata<T>() where T : class
    {
        return GetMetadata(typeof(T));
    }

    /// <summary>
    /// Gets or creates metadata for the specified type.
    /// Results are cached for performance.
    /// </summary>
    /// <param name="type">The type to get metadata for.</param>
    /// <returns>The encrypted type metadata.</returns>
    public EncryptedTypeMetadata GetMetadata(Type type)
    {
        return _cache.GetOrAdd(type, BuildMetadata);
    }

    /// <summary>
    /// Clears the metadata cache. Useful for testing or if type definitions change at runtime.
    /// </summary>
    public void ClearCache()
    {
        _cache.Clear();
    }

    /// <summary>
    /// Gets the number of cached type metadata entries.
    /// </summary>
    public int CacheCount => _cache.Count;

    /// <summary>
    /// Builds metadata for a type by scanning for [Encrypted] attributes using reflection.
    /// </summary>
    private static EncryptedTypeMetadata BuildMetadata(Type type)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<EncryptedAttribute>() != null)
            .Select(p => new EncryptedPropertyMetadata
            {
                PropertyInfo = p,
                Attribute = p.GetCustomAttribute<EncryptedAttribute>()!,
                PropertyType = p.PropertyType
            })
            .ToList();

        return new EncryptedTypeMetadata
        {
            Type = type,
            EncryptedProperties = properties
        };
    }
}
