namespace CryptoManager.Data;

/// <summary>
/// Provides automatic encryption and decryption of object properties marked with [Encrypted] attribute.
/// </summary>
public interface IDataEncryptor
{
    /// <summary>
    /// Encrypts all properties marked with [Encrypted(EncryptOnWrite = true)] in the specified object.
    /// Creates a new instance of the object with encrypted values.
    /// </summary>
    /// <typeparam name="T">The type of object to encrypt.</typeparam>
    /// <param name="obj">The object to encrypt.</param>
    /// <returns>A new instance of the object with encrypted property values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when obj is null.</exception>
    /// <exception cref="CryptoException">Thrown when encryption fails.</exception>
    T EncryptObject<T>(T obj) where T : class;

    /// <summary>
    /// Decrypts all properties marked with [Encrypted(DecryptOnRead = true)] in the specified object.
    /// Modifies the object in place.
    /// </summary>
    /// <typeparam name="T">The type of object to decrypt.</typeparam>
    /// <param name="obj">The object to decrypt.</param>
    /// <returns>The same object instance with decrypted property values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when obj is null.</exception>
    /// <exception cref="CryptoException">Thrown when decryption fails.</exception>
    T DecryptObject<T>(T obj) where T : class;

    /// <summary>
    /// Encrypts all objects in the collection.
    /// </summary>
    /// <typeparam name="T">The type of objects to encrypt.</typeparam>
    /// <param name="objects">The collection of objects to encrypt.</param>
    /// <returns>A new collection with encrypted objects.</returns>
    IEnumerable<T> EncryptObjects<T>(IEnumerable<T> objects) where T : class;

    /// <summary>
    /// Decrypts all objects in the collection.
    /// </summary>
    /// <typeparam name="T">The type of objects to decrypt.</typeparam>
    /// <param name="objects">The collection of objects to decrypt.</param>
    /// <returns>The same collection with decrypted objects.</returns>
    IEnumerable<T> DecryptObjects<T>(IEnumerable<T> objects) where T : class;
}
