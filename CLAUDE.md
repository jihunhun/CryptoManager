# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

CryptoManager is a .NET 8.0 NuGet package providing AES-256 encryption, SHA-512 hashing, automatic connection string encryption, and attribute-based data encryption for .NET applications. This is a library package intended for distribution via NuGet.

## Build and Development Commands

```bash
# Build the project
dotnet build

# Build for Release (creates NuGet package)
dotnet build -c Release

# Create NuGet package
dotnet pack -c Release

# Clean build artifacts
dotnet clean

# Restore NuGet packages
dotnet restore
```

## Core Architecture

### Three-Layer Encryption System

1. **Cryptography Layer** ([Cryptography/](Cryptography/))
   - `AesCryptoProvider`: Implements AES-256-CBC encryption with PKCS7 padding
   - `ShaHashProvider`: Implements SHA-512 hashing for passwords
   - Uses format `IV:EncryptedData` where both parts are Base64 encoded
   - Key derivation: SHA256 hash of the encryption key

2. **Data Encryption Layer** ([Data/](Data/))
   - `DataEncryptor`: Handles object-level encryption using `[Encrypted]` attribute
   - `EncryptedPropertyRegistry`: Thread-safe metadata cache using `ConcurrentDictionary`
   - Supports types: `string`, `int`, `long`, `decimal`, `DateTime`
   - Converts values to string before encryption, stores encrypted string in property

3. **Connection String Layer** ([ConnectionString/](ConnectionString/))
   - `ConnectionStringEncryptor`: Auto-encrypts connection strings in appsettings.json
   - Detects plaintext vs encrypted using `ENC:` prefix
   - Reads/modifies appsettings.json using `System.Text.Json.Nodes`
   - First access encrypts plaintext and saves, subsequent access decrypts

### Dependency Injection Setup

All services are registered via `ServiceCollectionExtensions`:
- `CryptoOptions`: Singleton (configuration)
- `ICryptoProvider`, `IHashProvider`: Singleton (stateless cryptography)
- `EncryptedPropertyRegistry`: Singleton (metadata cache)
- `IDataEncryptor`, `IConnectionStringEncryptor`: Scoped (request-specific)

### Critical Implementation Details

1. **Data Encryption Flow**:
   - When encrypting: Property value → Convert to string → Encrypt → Store as encrypted string
   - When decrypting: Read encrypted string → Decrypt → Convert back to original type
   - Properties MUST be string type after encryption (they hold encrypted Base64 data)

2. **Connection String Auto-Encryption**:
   - First call to `GetDecryptedConnectionString()`: Encrypts plaintext, saves to file with `ENC:` prefix, returns plaintext
   - Subsequent calls: Detects `ENC:` prefix, decrypts, returns plaintext
   - Directly modifies appsettings.json file on disk

3. **Metadata Caching**:
   - `EncryptedPropertyRegistry` caches reflection results per type
   - Cache key: Type object
   - Scans properties once per type for `[Encrypted]` attribute
   - Thread-safe via `ConcurrentDictionary`

4. **Error Handling Hierarchy**:
   - `CryptoException`: Base exception
   - `EncryptionKeyException`: Key validation/derivation errors
   - `InvalidEncryptedDataException`: Malformed encrypted data

## Configuration

The library is configured via `CryptoOptions` with three registration methods:

```csharp
// Direct key
builder.Services.AddCryptoManager("encryption-key");

// From environment variable
builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");

// From appsettings.json
builder.Services.AddCryptoManager(builder.Configuration, "CryptoOptions");
```

### CryptoOptions Properties

- `EncryptionKey` (required): Min 16 characters
- `UseFixedIV` (default: false): Use same IV for all operations (less secure)
- `FixedIV`: Base64 encoded 16-byte IV (only if UseFixedIV = true)
- `EnableAutoConnectionStringEncryption` (default: false): Auto-encrypt on first access
- `ConnectionStringConfigPath`: Config path like "ConnectionStrings:Default"
- `AppSettingsPath`: Custom appsettings.json location (defaults to base directory)

## Package Information

- **Target Framework**: .NET 8.0
- **Package ID**: CryptoManager
- **Current Version**: 1.0.0 (update in [CryptoManager.csproj](CryptoManager.csproj))
- **Key Dependencies**:
  - Microsoft.Extensions.DependencyInjection.Abstractions 8.0.0
  - Microsoft.Extensions.Configuration.* 8.0.0
  - System.Text.Json 8.0.5

## Integration Notes

This package is designed to work alongside other data access libraries (e.g., DapperExtension). Common pattern:
1. Register CryptoManager services
2. Use `IConnectionStringEncryptor` to get decrypted connection string
3. Pass decrypted string to other libraries (Dapper, Entity Framework, etc.)
4. Use `IDataEncryptor` to encrypt/decrypt entity properties before/after database operations

## Security Considerations

- **Never hardcode encryption keys** - use environment variables or key management systems
- **Random IV by default** - each encryption generates unique IV (recommended)
- **Format**: `IV:EncryptedData` ensures IV is stored with ciphertext
- **Database columns**: Encrypted strings are ~2-3x longer than plaintext - size columns accordingly
- **No searchability**: Encrypted fields cannot be queried in database - requires application-level decryption
