using System.Reflection;
using CryptoManager.Core.Attributes;

namespace CryptoManager.Data;

/// <summary>
/// Contains metadata for a single property marked with [Encrypted] attribute.
/// </summary>
public class EncryptedPropertyMetadata
{
    /// <summary>
    /// Gets or sets the PropertyInfo for the encrypted property.
    /// </summary>
    public PropertyInfo PropertyInfo { get; set; } = null!;

    /// <summary>
    /// Gets or sets the [Encrypted] attribute instance.
    /// </summary>
    public EncryptedAttribute Attribute { get; set; } = null!;

    /// <summary>
    /// Gets or sets the property type.
    /// </summary>
    public Type PropertyType { get; set; } = null!;

    /// <summary>
    /// Gets or sets the property name.
    /// </summary>
    public string PropertyName => PropertyInfo.Name;

    /// <summary>
    /// Gets whether this property should be encrypted when writing to database.
    /// </summary>
    public bool ShouldEncryptOnWrite => Attribute.EncryptOnWrite;

    /// <summary>
    /// Gets whether this property should be decrypted when reading from database.
    /// </summary>
    public bool ShouldDecryptOnRead => Attribute.DecryptOnRead;
}
