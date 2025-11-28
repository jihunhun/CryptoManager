# CryptoManager

A comprehensive cryptography management package for .NET 8.0 applications providing AES256 encryption, SHA512 hashing, automatic connection string encryption, and attribute-based data encryption.

## Features

- **AES-256 Encryption**: Secure encryption with CBC mode and PKCS7 padding
- **SHA-512 Hashing**: Cryptographic hashing for passwords and sensitive data
- **Connection String Encryption**: Automatic encryption of connection strings in appsettings.json
- **Attribute-Based Data Encryption**: Encrypt/decrypt object properties with `[Encrypted]` attribute
- **Type Support**: string, int, long, decimal, DateTime
- **Dependency Injection**: Full ASP.NET Core DI integration
- **Thread-Safe**: Concurrent metadata caching for optimal performance

## Installation

```bash
dotnet add package CryptoManager
```

## Quick Start

### 1. Basic Setup

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// Add CryptoManager with direct key
builder.Services.AddCryptoManager("my-secret-key-at-least-16-chars");

// Or from environment variable
builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");

// Or from appsettings.json
builder.Services.AddCryptoManager(builder.Configuration, "CryptoOptions");

var app = builder.Build();
```

### 2. Configuration (appsettings.json)

```json
{
  "CryptoOptions": {
    "EncryptionKey": "your-encryption-key-here",
    "UseFixedIV": false,
    "EnableAutoConnectionStringEncryption": true,
    "ConnectionStringConfigPath": "ConnectionStrings:Default"
  },
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=MyDb;User=sa;Password=1234"
  }
}
```

## Usage Examples

### Connection String Encryption

The connection string will be automatically encrypted on first run:

```csharp
public class MyService
{
    private readonly IConnectionStringEncryptor _encryptor;

    public MyService(IConnectionStringEncryptor encryptor)
    {
        _encryptor = encryptor;
    }

    public void Connect()
    {
        // Returns decrypted connection string
        var connectionString = _encryptor.GetDecryptedConnectionString("ConnectionStrings:Default");

        // Use connection string...
    }
}
```

**After first run, appsettings.json will look like:**

```json
{
  "ConnectionStrings": {
    "Default": "ENC:aGVsbG8=:ZW5jcnlwdGVkZGF0YQ=="
  }
}
```

### Data Encryption with [Encrypted] Attribute

```csharp
public class User
{
    public int Id { get; set; }
    public string Name { get; set; }

    [Encrypted]
    public string Email { get; set; }

    [Encrypted]
    public string PhoneNumber { get; set; }

    [Encrypted]
    public string SSN { get; set; }  // Social Security Number
}

public class UserRepository
{
    private readonly IDataEncryptor _encryptor;
    private readonly IDbConnection _connection;

    public UserRepository(IDataEncryptor encryptor, IDbConnection connection)
    {
        _encryptor = encryptor;
        _connection = connection;
    }

    public async Task<int> InsertUser(User user)
    {
        // Encrypt before saving to database
        var encryptedUser = _encryptor.EncryptObject(user);

        return await _connection.ExecuteAsync(
            "INSERT INTO Users (Name, Email, PhoneNumber, SSN) VALUES (@Name, @Email, @PhoneNumber, @SSN)",
            encryptedUser
        );
    }

    public async Task<User> GetUser(int id)
    {
        // Retrieve encrypted data from database
        var user = await _connection.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Id = @Id",
            new { Id = id }
        );

        // Decrypt before returning
        return _encryptor.DecryptObject(user);
    }

    public async Task<List<User>> GetAllUsers()
    {
        var users = await _connection.QueryAsync<User>("SELECT * FROM Users");

        // Decrypt collection
        return _encryptor.DecryptObjects(users).ToList();
    }
}
```

### Direct Encryption/Decryption

```csharp
public class SecurityService
{
    private readonly ICryptoProvider _cryptoProvider;
    private readonly IHashProvider _hashProvider;

    public SecurityService(ICryptoProvider cryptoProvider, IHashProvider hashProvider)
    {
        _cryptoProvider = cryptoProvider;
        _hashProvider = hashProvider;
    }

    public string EncryptData(string plainText)
    {
        return _cryptoProvider.Encrypt(plainText);
    }

    public string DecryptData(string encryptedText)
    {
        return _cryptoProvider.Decrypt(encryptedText);
    }

    public string HashPassword(string password)
    {
        return _hashProvider.ComputeHash(password);
    }

    public bool VerifyPassword(string password, string hash)
    {
        return _hashProvider.VerifyHash(password, hash);
    }
}
```

## Integration with DapperExtension

CryptoManager works independently but can be used alongside DapperExtension:

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// Setup CryptoManager
builder.Services.AddCryptoManager("my-encryption-key");

// Get decrypted connection string
var sp = builder.Services.BuildServiceProvider();
var encryptor = sp.GetRequiredService<IConnectionStringEncryptor>();
var connectionString = encryptor.GetDecryptedConnectionString("ConnectionStrings:Default");

// Setup DapperExtension with decrypted connection string
builder.Services.AddDapperProcedures(connectionString, DatabaseType.SqlServer);

var app = builder.Build();
```

```csharp
// Service using both packages
public class UserService
{
    private readonly IProcedureExecutor _procedureExecutor;  // DapperExtension
    private readonly IDataEncryptor _dataEncryptor;          // CryptoManager

    public UserService(IProcedureExecutor procedureExecutor, IDataEncryptor dataEncryptor)
    {
        _procedureExecutor = procedureExecutor;
        _dataEncryptor = dataEncryptor;
    }

    public async Task<User> GetEncryptedUser(int id)
    {
        // Execute stored procedure via DapperExtension
        var result = await _procedureExecutor.ExecuteAsync<User, GetUserParameter>(
            new GetUserParameter { UserId = id }
        );

        // Decrypt sensitive data via CryptoManager
        return _dataEncryptor.DecryptObject(result.Data);
    }
}
```

## Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `EncryptionKey` | string | Required | Encryption key (min 16 characters) |
| `UseFixedIV` | bool | false | Use fixed IV (less secure) |
| `FixedIV` | string | null | Fixed IV in Base64 (16 bytes) |
| `EnableAutoConnectionStringEncryption` | bool | false | Auto-encrypt connection strings |
| `ConnectionStringConfigPath` | string | null | Config path for connection string |
| `AppSettingsPath` | string | "appsettings.json" | Path to appsettings file |

## Supported Types for [Encrypted] Attribute

- `string`
- `int`
- `long`
- `decimal`
- `DateTime`

## Security Considerations

1. **Key Management**: Never hardcode encryption keys in source code. Use environment variables or external key management systems.

2. **IV (Initialization Vector)**: By default, a random IV is generated for each encryption operation and stored with the encrypted data (`IV:EncryptedData` format). This is the recommended approach.

3. **Connection String Security**: Encrypted connection strings use the prefix `ENC:` to differentiate from plaintext.

4. **Algorithm Details**:
   - Encryption: AES-256-CBC with PKCS7 padding
   - Key Derivation: SHA256
   - Hashing: SHA512

## Error Handling

CryptoManager uses a hierarchical exception system:

- `CryptoException`: Base exception for all crypto operations
- `EncryptionKeyException`: Issues with encryption keys
- `InvalidEncryptedDataException`: Invalid encrypted data format

```csharp
try
{
    var decrypted = _cryptoProvider.Decrypt(encryptedData);
}
catch (InvalidEncryptedDataException ex)
{
    // Handle invalid format
}
catch (CryptoException ex)
{
    // Handle general crypto errors
}
```

## Performance

- **Metadata Caching**: Reflection results are cached using `ConcurrentDictionary` for thread-safe, high-performance lookups
- **Benchmark**: 1000 object encryption operations complete in < 100ms
- **Cache Hit Rate**: > 99% for repeated type operations

## License

MIT License

## Contributing

Contributions are welcome! Please feel free to submit pull requests or open issues.

## Support

For issues and questions, please use the GitHub issue tracker.
