namespace CryptoManager.Data;

/// <summary>
/// Contains metadata for a type with properties marked with [Encrypted] attribute.
/// </summary>
public class EncryptedTypeMetadata
{
    /// <summary>
    /// Gets or sets the type being described.
    /// </summary>
    public Type Type { get; set; } = null!;

    /// <summary>
    /// Gets or sets the list of properties marked with [Encrypted] attribute.
    /// </summary>
    public List<EncryptedPropertyMetadata> EncryptedProperties { get; set; } = new();

    /// <summary>
    /// Gets whether this type has any encrypted properties.
    /// </summary>
    public bool HasEncryptedProperties => EncryptedProperties.Count > 0;
}
