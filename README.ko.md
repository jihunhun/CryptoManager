# CryptoManager

.NET 8.0 애플리케이션을 위한 종합 암호화 관리 패키지입니다. AES256 암호화, SHA512 해싱, 자동 연결 문자열 암호화, 어트리뷰트 기반 데이터 암호화 기능을 제공합니다.

## 주요 기능

- **AES-256 암호화**: CBC 모드와 PKCS7 패딩을 사용한 안전한 암호화
- **SHA-512 해싱**: 비밀번호 및 민감한 데이터를 위한 암호화 해싱
- **연결 문자열 암호화**: appsettings.json의 연결 문자열 자동 암호화
- **어트리뷰트 기반 데이터 암호화**: `[Encrypted]` 어트리뷰트로 객체 속성 암호화/복호화
- **타입 지원**: string, int, long, decimal, DateTime
- **의존성 주입**: ASP.NET Core DI 완벽 통합
- **스레드 안전**: 최적의 성능을 위한 동시성 메타데이터 캐싱

## 설치 방법

```bash
dotnet add package CryptoManager
```

## 빠른 시작

### 1. 기본 설정

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// 직접 키를 제공하는 방법
builder.Services.AddCryptoManager("my-secret-key-at-least-16-chars");

// 환경 변수에서 읽는 방법
builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_ENCRYPTION_KEY");

// appsettings.json에서 읽는 방법
builder.Services.AddCryptoManager(builder.Configuration, "CryptoOptions");

var app = builder.Build();
```

### 2. 설정 파일 (appsettings.json)

```json
{
  "CryptoOptions": {
    "EncryptionKey": "여기에-암호화-키-입력",
    "UseFixedIV": false,
    "EnableAutoConnectionStringEncryption": true,
    "ConnectionStringConfigPath": "ConnectionStrings:Default"
  },
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=MyDb;User=sa;Password=1234"
  }
}
```

## 사용 예시

### 연결 문자열 암호화

연결 문자열은 첫 실행 시 자동으로 암호화됩니다:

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
        // 복호화된 연결 문자열 반환
        var connectionString = _encryptor.GetDecryptedConnectionString("ConnectionStrings:Default");

        // 연결 문자열 사용...
    }
}
```

**첫 실행 후 appsettings.json은 다음과 같이 변경됩니다:**

```json
{
  "ConnectionStrings": {
    "Default": "ENC:aGVsbG8=:ZW5jcnlwdGVkZGF0YQ=="
  }
}
```

### [Encrypted] 어트리뷰트를 사용한 데이터 암호화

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
    public string SSN { get; set; }  // 주민등록번호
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
        // 데이터베이스에 저장하기 전 암호화
        var encryptedUser = _encryptor.EncryptObject(user);

        return await _connection.ExecuteAsync(
            "INSERT INTO Users (Name, Email, PhoneNumber, SSN) VALUES (@Name, @Email, @PhoneNumber, @SSN)",
            encryptedUser
        );
    }

    public async Task<User> GetUser(int id)
    {
        // 데이터베이스에서 암호화된 데이터 가져오기
        var user = await _connection.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Id = @Id",
            new { Id = id }
        );

        // 복호화 후 반환
        return _encryptor.DecryptObject(user);
    }

    public async Task<List<User>> GetAllUsers()
    {
        var users = await _connection.QueryAsync<User>("SELECT * FROM Users");

        // 컬렉션 복호화
        return _encryptor.DecryptObjects(users).ToList();
    }
}
```

### 직접 암호화/복호화 사용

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

## DapperExtension과 함께 사용하기

CryptoManager는 독립적으로 동작하지만 DapperExtension과 함께 사용할 수 있습니다:

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// CryptoManager 설정
builder.Services.AddCryptoManager("my-encryption-key");

// 복호화된 연결 문자열 가져오기
var sp = builder.Services.BuildServiceProvider();
var encryptor = sp.GetRequiredService<IConnectionStringEncryptor>();
var connectionString = encryptor.GetDecryptedConnectionString("ConnectionStrings:Default");

// 복호화된 연결 문자열로 DapperExtension 설정
builder.Services.AddDapperProcedures(connectionString, DatabaseType.SqlServer);

var app = builder.Build();
```

```csharp
// 두 패키지를 함께 사용하는 서비스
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
        // DapperExtension으로 저장 프로시저 실행
        var result = await _procedureExecutor.ExecuteAsync<User, GetUserParameter>(
            new GetUserParameter { UserId = id }
        );

        // CryptoManager로 민감한 데이터 복호화
        return _dataEncryptor.DecryptObject(result.Data);
    }

    public async Task SaveUser(User user)
    {
        // CryptoManager로 민감한 데이터 암호화
        var encryptedUser = _dataEncryptor.EncryptObject(user);

        // DapperExtension으로 저장 프로시저 실행
        await _procedureExecutor.ExecuteAsync<SaveUserParameter>(
            new SaveUserParameter
            {
                Name = encryptedUser.Name,
                Email = encryptedUser.Email,
                PhoneNumber = encryptedUser.PhoneNumber,
                SSN = encryptedUser.SSN
            }
        );
    }
}
```

## 설정 옵션

| 옵션 | 타입 | 기본값 | 설명 |
|------|------|--------|------|
| `EncryptionKey` | string | 필수 | 암호화 키 (최소 16자) |
| `UseFixedIV` | bool | false | 고정 IV 사용 (보안상 권장하지 않음) |
| `FixedIV` | string | null | Base64 형식의 고정 IV (16바이트) |
| `EnableAutoConnectionStringEncryption` | bool | false | 연결 문자열 자동 암호화 활성화 |
| `ConnectionStringConfigPath` | string | null | 연결 문자열 설정 경로 |
| `AppSettingsPath` | string | "appsettings.json" | appsettings 파일 경로 |

## [Encrypted] 어트리뷰트 지원 타입

- `string` - 문자열 (이메일, 주소, 이름 등)
- `int` - 정수 (계좌번호 등)
- `long` - 긴 정수 (카드번호 등)
- `decimal` - 십진수 (금액 등)
- `DateTime` - 날짜/시간 (생년월일 등)

## 보안 고려사항

1. **키 관리**: 암호화 키를 소스 코드에 하드코딩하지 마세요. 환경 변수나 외부 키 관리 시스템을 사용하세요.

2. **IV (초기화 벡터)**: 기본적으로 각 암호화 작업마다 랜덤 IV가 생성되며, 암호화된 데이터와 함께 저장됩니다 (`IV:EncryptedData` 형식). 이것이 권장되는 방식입니다.

3. **연결 문자열 보안**: 암호화된 연결 문자열은 `ENC:` 프리픽스를 사용하여 평문과 구분됩니다.

4. **알고리즘 세부사항**:
   - 암호화: AES-256-CBC + PKCS7 패딩
   - 키 파생: SHA256
   - 해싱: SHA512

## 실전 사용 시나리오

### 시나리오 1: 회원 정보 암호화

```csharp
public class Member
{
    public int MemberId { get; set; }
    public string Name { get; set; }

    [Encrypted]
    public string Email { get; set; }

    [Encrypted]
    public string PhoneNumber { get; set; }

    [Encrypted]
    public string Address { get; set; }

    [Encrypted]
    public DateTime BirthDate { get; set; }
}

public class MemberService
{
    private readonly IDataEncryptor _encryptor;
    private readonly IDbConnection _db;

    public async Task RegisterMember(Member member)
    {
        // 개인정보 암호화 후 DB 저장
        var encrypted = _encryptor.EncryptObject(member);
        await _db.ExecuteAsync(
            "INSERT INTO Members (Name, Email, PhoneNumber, Address, BirthDate) VALUES (@Name, @Email, @PhoneNumber, @Address, @BirthDate)",
            encrypted
        );
    }

    public async Task<Member> GetMember(int memberId)
    {
        var member = await _db.QueryFirstOrDefaultAsync<Member>(
            "SELECT * FROM Members WHERE MemberId = @MemberId",
            new { MemberId = memberId }
        );

        // 개인정보 복호화 후 반환
        return _encryptor.DecryptObject(member);
    }
}
```

### 시나리오 2: 금융 데이터 암호화

```csharp
public class BankAccount
{
    public int AccountId { get; set; }
    public int UserId { get; set; }

    [Encrypted]
    public string AccountNumber { get; set; }

    [Encrypted]
    public decimal Balance { get; set; }

    [Encrypted]
    public string CardNumber { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class BankService
{
    private readonly IDataEncryptor _encryptor;
    private readonly IDbConnection _db;

    public async Task CreateAccount(BankAccount account)
    {
        // 계좌번호, 잔액, 카드번호 암호화
        var encrypted = _encryptor.EncryptObject(account);
        await _db.ExecuteAsync(
            "INSERT INTO BankAccounts (UserId, AccountNumber, Balance, CardNumber, CreatedAt) VALUES (@UserId, @AccountNumber, @Balance, @CardNumber, @CreatedAt)",
            encrypted
        );
    }

    public async Task<decimal> GetBalance(int accountId)
    {
        var account = await _db.QueryFirstOrDefaultAsync<BankAccount>(
            "SELECT * FROM BankAccounts WHERE AccountId = @AccountId",
            new { AccountId = accountId }
        );

        // 복호화하여 잔액 반환
        var decrypted = _encryptor.DecryptObject(account);
        return decrypted.Balance;
    }
}
```

### 시나리오 3: 비밀번호 해싱

```csharp
public class AuthService
{
    private readonly IHashProvider _hashProvider;
    private readonly IDbConnection _db;

    public async Task<bool> RegisterUser(string username, string password)
    {
        // 비밀번호 해싱
        var hashedPassword = _hashProvider.ComputeHash(password);

        await _db.ExecuteAsync(
            "INSERT INTO Users (Username, PasswordHash) VALUES (@Username, @PasswordHash)",
            new { Username = username, PasswordHash = hashedPassword }
        );

        return true;
    }

    public async Task<bool> Login(string username, string password)
    {
        var user = await _db.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT PasswordHash FROM Users WHERE Username = @Username",
            new { Username = username }
        );

        if (user == null) return false;

        // 비밀번호 검증
        return _hashProvider.VerifyHash(password, user.PasswordHash);
    }
}
```

### 시나리오 4: 환경별 설정

```csharp
// appsettings.Development.json
{
  "CryptoOptions": {
    "EncryptionKey": "development-key-16chars-minimum"
  },
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=DevDB;..."
  }
}

// appsettings.Production.json
{
  "CryptoOptions": {
    "EncryptionKey": "",  // 환경 변수에서 읽음
    "EnableAutoConnectionStringEncryption": true,
    "ConnectionStringConfigPath": "ConnectionStrings:Default"
  },
  "ConnectionStrings": {
    "Default": "ENC:..."  // 이미 암호화된 상태
  }
}

// Program.cs
var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsProduction())
{
    // 프로덕션: 환경 변수에서 키 읽기
    builder.Services.AddCryptoManagerFromEnvironment("CRYPTO_KEY");
}
else
{
    // 개발: appsettings에서 키 읽기
    builder.Services.AddCryptoManager(builder.Configuration, "CryptoOptions");
}
```

## 에러 처리

CryptoManager는 계층적 예외 시스템을 사용합니다:

- `CryptoException`: 모든 암호화 작업의 기본 예외
- `EncryptionKeyException`: 암호화 키 관련 문제
- `InvalidEncryptedDataException`: 유효하지 않은 암호화 데이터 형식

```csharp
try
{
    var decrypted = _cryptoProvider.Decrypt(encryptedData);
}
catch (InvalidEncryptedDataException ex)
{
    // 잘못된 형식 처리
    _logger.LogError(ex, "암호화된 데이터 형식이 올바르지 않습니다.");
}
catch (EncryptionKeyException ex)
{
    // 키 문제 처리
    _logger.LogError(ex, "암호화 키에 문제가 있습니다.");
}
catch (CryptoException ex)
{
    // 일반적인 암호화 오류 처리
    _logger.LogError(ex, "암호화 작업 중 오류가 발생했습니다.");
}
```

## 성능

- **메타데이터 캐싱**: 리플렉션 결과는 `ConcurrentDictionary`를 사용하여 스레드 안전하고 고성능 조회를 위해 캐시됩니다
- **벤치마크**: 1000개 객체 암호화 작업이 100ms 이내에 완료됩니다
- **캐시 히트율**: 반복되는 타입 작업에서 99% 이상

## 주의사항

1. **암호화된 데이터 길이**: 암호화된 문자열은 원본보다 훨씬 길어집니다. 데이터베이스 컬럼 크기를 충분히 크게 설정하세요.
   - 예: `VARCHAR(50)` → `VARCHAR(200)` 이상 권장

2. **검색 기능**: 암호화된 필드는 데이터베이스에서 직접 검색할 수 없습니다. 검색이 필요한 경우:
   - 별도의 인덱싱 전략 필요
   - 해싱을 사용한 검색 고려

3. **성능 고려**: 대량의 데이터를 암호화/복호화할 때는 배치 처리를 고려하세요.

4. **백업**: 암호화 키를 잃어버리면 데이터를 복구할 수 없습니다. 키를 안전하게 백업하세요.

## 라이선스

MIT License

## 기여

기여를 환영합니다! Pull Request를 제출하거나 이슈를 등록해 주세요.

## 지원

문제 및 질문은 GitHub 이슈 트래커를 사용해 주세요.
