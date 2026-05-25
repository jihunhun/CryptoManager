# CryptoManager v2.0

A **pure entity encryption** library for .NET 8.0 applications.  
Provides AES-256 encryption, SHA-512 hashing, and attribute-based automatic field encryption/decryption for model objects.

> **v2.0 Breaking Change**: Connection string encryption has been moved to [`CoreDAL.Security`](https://github.com/your-repo/CoreDAL) (`IConnectionStringProtector`).  
> Use the `CoreDAL` package for DB connection string management. `CryptoManager` now focuses exclusively on **entity field encryption** — protecting sensitive data stored in your database.

---

## Features

- **AES-256 Encryption** (`ICryptoProvider`): CBC mode, PKCS7 padding, random IV per operation
- **SHA-512 Hashing** (`IHashProvider`): Password hashing with verification
- **Attribute-Based Object Encryption** (`IDataEncryptor`): Encrypt/decrypt object properties using `[Encrypted]`
- **Supported Types**: `string`, `int`, `long`, `decimal`, `DateTime`
- **Thread-Safe**: Reflection metadata caching with `ConcurrentDictionary`

---

## Installation

```bash
dotnet add package CryptoManager
```

---

## Quick Start

### 1. Register in Program.cs

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register with a direct key
builder.Services.AddCryptoManager("my-secret-key-min-16-chars");

// Or from an environment variable
// builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");

var app = builder.Build();
```

---

## Registration Options

### Option 1: Direct Key

```csharp
builder.Services.AddCryptoManager("my-secret-key-min-16-chars");
```

### Option 2: Environment Variable

```csharp
builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");
```

```bash
# macOS/Linux
export CRYPTO_ENCRYPTION_KEY="my-secret-key-min-16-chars"

# Windows
set CRYPTO_ENCRYPTION_KEY=my-secret-key-min-16-chars
```

### Option 3: With Additional Options

```csharp
builder.Services.AddCryptoManager("my-secret-key", options =>
{
    options.UseFixedIV = false;  // default: random IV per operation (recommended)
});
```

---

## Usage Examples

### Attribute-Based Object Encryption (Recommended)

Apply `[Encrypted]` to sensitive properties and let `IDataEncryptor` handle the rest.

```csharp
using CryptoManager.Core.Attributes;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;  // not encrypted

    [Encrypted]
    public string Email { get; set; } = string.Empty;

    [Encrypted]
    public string PhoneNumber { get; set; } = string.Empty;

    [Encrypted]
    public string SSN { get; set; } = string.Empty;

    [Encrypted]
    public DateTime BirthDate { get; set; }
}
```

```csharp
using CryptoManager.Data;

public class UserRepository
{
    private readonly IDataEncryptor _encryptor;
    private readonly IDbConnection _db;

    public UserRepository(IDataEncryptor encryptor, IDbConnection db)
    {
        _encryptor = encryptor;
        _db = db;
    }

    public async Task InsertAsync(User user)
    {
        // Automatically encrypts all [Encrypted] properties
        var encrypted = _encryptor.EncryptObject(user);
        await _db.ExecuteAsync("INSERT INTO Users ...", encrypted);
    }

    public async Task<User?> GetAsync(int id)
    {
        var row = await _db.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Id = @Id", new { Id = id });

        // Automatically decrypts all [Encrypted] properties
        return row != null ? _encryptor.DecryptObject(row) : null;
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        var rows = await _db.QueryAsync<User>("SELECT * FROM Users");
        return _encryptor.DecryptObjects(rows);  // Decrypt collection in one call
    }
}
```

### Direct Encryption/Decryption (ICryptoProvider)

```csharp
using CryptoManager.Cryptography.Interfaces;

public class TokenService
{
    private readonly ICryptoProvider _crypto;

    public TokenService(ICryptoProvider crypto)
    {
        _crypto = crypto;
    }

    public string Encrypt(string plainText)
    {
        return _crypto.Encrypt(plainText);  // Returns "IV_Base64:EncryptedData_Base64"
    }

    public string Decrypt(string encryptedText)
    {
        return _crypto.Decrypt(encryptedText);
    }
}
```

### Password Hashing (IHashProvider)

```csharp
using CryptoManager.Cryptography.Interfaces;

public class AuthService
{
    private readonly IHashProvider _hash;

    public AuthService(IHashProvider hash)
    {
        _hash = hash;
    }

    public string HashPassword(string password)
    {
        return _hash.ComputeHash(password);  // SHA-512
    }

    public bool VerifyPassword(string password, string storedHash)
    {
        return _hash.VerifyHash(password, storedHash);
    }
}
```

---

## Integration with CoreDAL

`CryptoManager` handles entity field encryption while `CoreDAL` manages DB connections and stored procedure execution.

```csharp
// Program.cs
builder.Services.AddCryptoManager("entity-encryption-key");  // entity field encryption
builder.Services.AddCoreDAL(builder.Configuration);          // DB connections + conn string encryption
```

```csharp
using CoreDAL.DataAccess.Executors;
using CryptoManager.Data;

public class UserRepository
{
    private readonly IProcedureExecutor _executor;  // CoreDAL — stored procedure execution
    private readonly IDataEncryptor _encryptor;     // CryptoManager — entity field encryption

    public UserRepository(IProcedureExecutor executor, IDataEncryptor encryptor)
    {
        _executor = executor;
        _encryptor = encryptor;
    }

    public async Task<User?> GetUserAsync(int userId)
    {
        var results = await _executor.ExecuteAsync<User, GetUserParam>(
            new GetUserParam { UserId = userId }
        );
        var user = results.FirstOrDefault();
        return user != null ? _encryptor.DecryptObject(user) : null;
    }
}
```

---

## Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `EncryptionKey` | string | **Required** | AES-256 key (minimum 16 characters) |
| `UseFixedIV` | bool | `false` | Use a fixed IV (not recommended for production) |
| `FixedIV` | string? | `null` | Base64-encoded fixed IV (16 bytes, required when `UseFixedIV = true`) |

---

## Supported Types for [Encrypted]

| Type | Example Use Case |
|------|-----------------|
| `string` | Email, phone, SSN, address |
| `int` | Account numbers |
| `long` | Card numbers |
| `decimal` | Financial balances |
| `DateTime` | Birth dates |

---

## Algorithm Details

| Property | Value |
|----------|-------|
| Encryption | AES-256-CBC |
| Padding | PKCS7 |
| Key Derivation | SHA256 |
| IV | Random per operation, prepended to ciphertext (`IV_Base64:Data_Base64`) |
| Hashing | SHA-512 |
| Library | .NET BCL (`System.Security.Cryptography`) |

> **Note**: `ICryptoProvider` ciphertext format is `IV_Base64:Data_Base64`.  
> The `ENC:IV_Base64:Data_Base64` format used for connection strings is managed by `CoreDAL.Security`'s `IConnectionStringProtector`.

---

## Error Handling

| Exception | When Thrown |
|-----------|-------------|
| `CryptoException` | Base class for all crypto errors |
| `EncryptionKeyException` | Key is missing or too short |
| `InvalidEncryptedDataException` | Ciphertext does not match expected `IV:Data` format |

```csharp
try
{
    var decrypted = _crypto.Decrypt(encryptedData);
}
catch (InvalidEncryptedDataException ex)
{
    // Malformed ciphertext
    _logger.LogError(ex, "Invalid encrypted data format.");
}
catch (EncryptionKeyException ex)
{
    // Key problem
    _logger.LogError(ex, "Encryption key error.");
}
catch (CryptoException ex)
{
    // General crypto error
    _logger.LogError(ex, "Cryptography operation failed.");
}
```

---

## Performance

- **Metadata Caching**: Reflection results cached in `ConcurrentDictionary` — >99% cache hit rate for repeated types
- **Benchmark**: 1,000 object encrypt/decrypt operations complete in <100ms

---

## Security Considerations

1. **Key Management**: Never hardcode `EncryptionKey` in source code or commit it to Git.
   - Development: [User Secrets](https://learn.microsoft.com/dotnet/core/tools/dotnet-user-secrets)
   - Production: Environment variables or Azure Key Vault / AWS Secrets Manager

2. **Column Size**: Encrypted values are significantly longer than plaintext. Use at least `VARCHAR(200)` or `NVARCHAR(MAX)` for encrypted columns.

3. **Searching Encrypted Fields**: Encrypted columns cannot be searched with `LIKE` or `=`. Use a separate hash column for lookup or perform filtering in application code.

4. **Key Backup**: Data encrypted with a lost key cannot be recovered.

---

## License

MIT License
