# CryptoManager v2.0

.NET 8.0 애플리케이션을 위한 **엔티티 암호화** 전용 패키지입니다.  
AES-256 암호화, SHA-512 해싱, 어트리뷰트 기반 객체 필드 자동 암복호화 기능을 제공합니다.

> **v2.0 변경사항**: 연결 문자열 암호화 기능이 [`CoreDAL.Security`](https://github.com/your-repo/CoreDAL)로 이전되었습니다.  
> DB 연결 문자열 암호화는 `CoreDAL` 패키지를 사용하세요. `CryptoManager`는 이제 **DB에 저장되는 개인정보·민감 필드 암호화**에 특화됩니다.

---

## 주요 기능

- **AES-256 암호화** (`ICryptoProvider`): CBC 모드, PKCS7 패딩, 랜덤 IV
- **SHA-512 해싱** (`IHashProvider`): 비밀번호, 검증 토큰 등
- **어트리뷰트 기반 객체 암복호화** (`IDataEncryptor`): `[Encrypted]` 어트리뷰트 하나로 자동 처리
- **지원 타입**: `string`, `int`, `long`, `decimal`, `DateTime`
- **스레드 안전**: `ConcurrentDictionary` 기반 리플렉션 메타데이터 캐싱

---

## 설치

```bash
dotnet add package CryptoManager
```

---

## 빠른 시작

### 1. Program.cs 등록

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// 직접 키 지정
builder.Services.AddCryptoManager("my-secret-key-min-16-chars");

// 또는 환경 변수에서 키 읽기
// builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");
```

---

## DI 등록 옵션

### 방법 1: 직접 키 지정

```csharp
builder.Services.AddCryptoManager("my-secret-key-min-16-chars");
```

### 방법 2: 환경 변수에서 키 읽기

```csharp
builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");
```

환경 변수를 설정합니다.

```bash
# macOS/Linux
export CRYPTO_ENCRYPTION_KEY="my-secret-key-min-16-chars"

# Windows
set CRYPTO_ENCRYPTION_KEY=my-secret-key-min-16-chars
```

### 방법 3: 추가 옵션 설정

```csharp
builder.Services.AddCryptoManager("my-secret-key", options =>
{
    options.UseFixedIV = false;  // 기본값: 랜덤 IV (권장)
});
```

---

## 사용 예시

### [Encrypted] 어트리뷰트 기반 객체 암복호화

가장 권장되는 사용 방식입니다. 모델 클래스에 `[Encrypted]`만 붙이면 `IDataEncryptor`가 자동 처리합니다.

```csharp
using CryptoManager.Core.Attributes;

public class Patient
{
    public int PatientId { get; set; }
    public string Name { get; set; } = string.Empty;  // 암호화 안 함

    [Encrypted]
    public string ResidentNumber { get; set; } = string.Empty;  // 주민등록번호

    [Encrypted]
    public string PhoneNumber { get; set; } = string.Empty;

    [Encrypted]
    public string Address { get; set; } = string.Empty;

    [Encrypted]
    public DateTime BirthDate { get; set; }  // DateTime도 지원
}
```

```csharp
using CryptoManager.Data;

public class PatientRepository
{
    private readonly IDataEncryptor _encryptor;
    private readonly IDbConnection _db;

    public PatientRepository(IDataEncryptor encryptor, IDbConnection db)
    {
        _encryptor = encryptor;
        _db = db;
    }

    public async Task InsertAsync(Patient patient)
    {
        // [Encrypted] 필드를 자동으로 암호화
        var encrypted = _encryptor.EncryptObject(patient);
        await _db.ExecuteAsync("INSERT INTO Patients ...", encrypted);
    }

    public async Task<Patient?> GetAsync(int id)
    {
        var row = await _db.QueryFirstOrDefaultAsync<Patient>(
            "SELECT * FROM Patients WHERE PatientId = @Id", new { Id = id });

        // [Encrypted] 필드를 자동으로 복호화
        return row != null ? _encryptor.DecryptObject(row) : null;
    }

    public async Task<IEnumerable<Patient>> GetAllAsync()
    {
        var rows = await _db.QueryAsync<Patient>("SELECT * FROM Patients");
        return _encryptor.DecryptObjects(rows);  // 컬렉션 일괄 복호화
    }
}
```

### 직접 문자열 암호화/복호화 (ICryptoProvider)

```csharp
using CryptoManager.Cryptography.Interfaces;

public class TokenService
{
    private readonly ICryptoProvider _crypto;

    public TokenService(ICryptoProvider crypto)
    {
        _crypto = crypto;
    }

    public string EncryptToken(string token)
    {
        return _crypto.Encrypt(token);  // "IV_Base64:EncryptedData_Base64"
    }

    public string DecryptToken(string encryptedToken)
    {
        return _crypto.Decrypt(encryptedToken);
    }
}
```

### 비밀번호 해싱 (IHashProvider)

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
        return _hash.ComputeHash(password);  // SHA-512 해시
    }

    public bool VerifyPassword(string password, string storedHash)
    {
        return _hash.VerifyHash(password, storedHash);
    }
}
```

---

## CoreDAL과 함께 사용하기

`CryptoManager`는 엔티티 필드 암복호화, `CoreDAL`은 DB 연결 및 저장 프로시저 실행을 각각 담당합니다.

```csharp
// Program.cs
builder.Services.AddCryptoManager("entity-encryption-key");    // 엔티티 암호화
builder.Services.AddCoreDAL(builder.Configuration);            // DB 연결 + 연결 문자열 암호화
```

```csharp
using CoreDAL.DataAccess.Executors;
using CryptoManager.Data;

public class UserRepository
{
    private readonly IProcedureExecutor _executor;   // CoreDAL — 저장 프로시저 실행
    private readonly IDataEncryptor _encryptor;      // CryptoManager — 엔티티 암복호화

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

    public async Task InsertUserAsync(User user)
    {
        var encrypted = _encryptor.EncryptObject(user);
        await _executor.ExecuteNonQueryAsync(
            new InsertUserParam
            {
                Name = encrypted.Name,
                Email = encrypted.Email,
                Phone = encrypted.PhoneNumber
            }
        );
    }
}
```

---

## 설정 옵션

| 옵션 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| `EncryptionKey` | string | **필수** | AES-256 암호화 키 (최소 16자) |
| `UseFixedIV` | bool | `false` | 고정 IV 사용 여부 (기본: 랜덤 IV 권장) |
| `FixedIV` | string? | `null` | Base64 인코딩된 고정 IV (16바이트, UseFixedIV = true 시 필요) |

---

## [Encrypted] 어트리뷰트 지원 타입

| 타입 | 예시 |
|------|------|
| `string` | 이메일, 주소, 이름, 주민번호 |
| `int` | 계좌번호 등 숫자 |
| `long` | 카드번호 등 긴 숫자 |
| `decimal` | 금액 |
| `DateTime` | 생년월일 |

---

## 알고리즘 세부사항

| 항목 | 값 |
|------|-----|
| 암호화 알고리즘 | AES-256-CBC |
| 패딩 | PKCS7 |
| 키 파생 | SHA256 |
| IV | 연산마다 랜덤 생성, 암호문 앞에 포함 (`IV_Base64:Data_Base64`) |
| 해싱 | SHA-512 |
| 라이브러리 | .NET BCL (`System.Security.Cryptography`) |

> **참고**: `ICryptoProvider`의 암호문 형식은 `IV_Base64:Data_Base64`입니다.  
> 연결 문자열에 사용되는 `ENC:IV_Base64:Data_Base64` 형식은 `CoreDAL.Security`의 `IConnectionStringProtector`가 관리합니다.

---

## 에러 처리

CryptoManager는 계층적 예외 시스템을 제공합니다.

| 예외 | 발생 조건 |
|------|-----------|
| `CryptoException` | 모든 암호화 오류의 기본 클래스 |
| `EncryptionKeyException` | 키가 없거나 너무 짧을 때 |
| `InvalidEncryptedDataException` | 잘못된 암호문 형식 (`IV:Data` 아님) |

```csharp
try
{
    var decrypted = _crypto.Decrypt(encryptedData);
}
catch (InvalidEncryptedDataException ex)
{
    _logger.LogError(ex, "암호문 형식이 올바르지 않습니다.");
}
catch (EncryptionKeyException ex)
{
    _logger.LogError(ex, "암호화 키에 문제가 있습니다.");
}
catch (CryptoException ex)
{
    _logger.LogError(ex, "암호화 처리 중 오류가 발생했습니다.");
}
```

---

## 성능

- **메타데이터 캐싱**: 리플렉션 결과를 `ConcurrentDictionary`로 캐시 — 반복 처리에서 99% 이상 캐시 히트
- **벤치마크**: 1,000개 객체 암호화 100ms 이내

---

## 보안 고려사항

1. **키 관리**: `EncryptionKey`를 소스코드나 Git에 직접 넣지 마세요.
   - 개발: [User Secrets](https://learn.microsoft.com/dotnet/core/tools/dotnet-user-secrets)
   - 운영: 환경 변수 또는 Azure Key Vault / AWS Secrets Manager

2. **암호화된 컬럼 크기**: 암호화 후 원본보다 훨씬 길어집니다 (최소 `VARCHAR(200)` 이상 권장).

3. **암호화된 필드 검색**: 암호화된 컬럼은 `LIKE`, `=` 검색이 불가능합니다. 검색이 필요한 경우 별도 해시 컬럼을 관리하거나 애플리케이션에서 필터링하세요.

4. **키 백업**: 암호화 키를 잃으면 데이터를 복구할 수 없습니다.

---

## 라이선스

MIT License
