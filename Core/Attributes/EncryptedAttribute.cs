namespace CryptoManager.Core.Attributes;

/// <summary>
/// Marks a property for automatic encryption when writing to database and decryption when reading from database.
/// Supported types: string, int, long, decimal, DateTime.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class EncryptedAttribute : Attribute
{
    /// <summary>
    /// Gets or sets whether to encrypt the property value when writing to database.
    /// Default is true.
    /// </summary>
    public bool EncryptOnWrite { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to decrypt the property value when reading from database.
    /// Default is true.
    /// </summary>
    public bool DecryptOnRead { get; set; } = true;
}
