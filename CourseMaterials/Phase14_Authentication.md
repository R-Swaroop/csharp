# Mastering ASP.NET Core Web API
## PHASE 14 – Authentication & Authorization: Securing Enterprise Banking APIs

> **Principal Architect's Note:** Security is not a feature—it is a non-negotiable requirement for banking applications. A single authentication bypass can expose millions of customer accounts. This phase teaches you JWT, Refresh Tokens, Roles, Policies, and the complete OAuth2/OpenID Connect flow as implemented in enterprise banking systems.

---

## 14.1 Authentication vs Authorization

```text
┌──────────────────────────────────────────────────────────────────────────┐
│  AUTHENTICATION: "Who are you?"                                           │
│  → Verify the identity of the caller (JWT validation)                    │
│  → Happens BEFORE authorization                                           │
│  → Sets HttpContext.User (ClaimsPrincipal)                               │
│                                                                           │
│  AUTHORIZATION: "What can you do?"                                        │
│  → Checks if the authenticated caller has permission to access a resource │
│  → Based on Roles, Claims, or Policies                                    │
│  → [Authorize(Roles = "Teller")] or [Authorize(Policy = "CanTransfer")]  │
└──────────────────────────────────────────────────────────────────────────┘
```

---

## 14.2 JWT (JSON Web Token) – Deep Dive

### JWT Structure:
```text
A JWT consists of three Base64URL-encoded parts separated by dots:

HEADER.PAYLOAD.SIGNATURE

HEADER (algorithm and token type):
{
  "alg": "HS256",  // HMAC SHA-256
  "typ": "JWT"
}

PAYLOAD (claims – statements about the user):
{
  "sub": "123",                    // Subject (user Id)
  "email": "rajesh@bank.com",
  "role": ["Customer", "Teller"],  // Roles
  "iss": "BankingApi",             // Issuer
  "aud": "BankingClients",         // Audience
  "exp": 1717200000,               // Expiry (Unix timestamp)
  "iat": 1717196400,               // Issued At
  "jti": "3f2a9c1b-..."            // JWT ID (unique per token)
}

SIGNATURE (prevents tampering):
HMACSHA256(base64(header) + "." + base64(payload), secret)

⚠ The payload is BASE64 encoded, NOT encrypted.
  Anyone can decode it. NEVER put passwords or sensitive data in JWT payload.
```

---

## 14.3 JWT Authentication Setup

### NuGet Packages:
```powershell
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add package System.IdentityModel.Tokens.Jwt
```

### JWT Settings (appsettings.json):
```json
{
  "JwtSettings": {
    "SecretKey": "BankingApiSecretKey256BitsLong!VerySecure!!Do_Not_Change_In_Prod",
    "Issuer": "BankingApi",
    "Audience": "BankingClients",
    "AccessTokenExpiryMinutes": 15,
    "RefreshTokenExpiryDays": 7
  }
}
```

### JwtSettings.cs:
```csharp
namespace BankingCA.Application.Common;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenExpiryMinutes { get; set; } = 15;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}
```

### Token Service:
```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BankingCA.Application.Common;
using BankingCA.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BankingCA.Infrastructure.Services;

public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
}

public class TokenService : ITokenService
{
    private readonly JwtSettings _jwtSettings;

    public TokenService(IOptions<JwtSettings> jwtOptions)
    {
        _jwtSettings = jwtOptions.Value;
    }

    public string GenerateAccessToken(User user)
    {
        // Build the signing key from the secret
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Claims – encode user information into the token
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
            new("customerId",     user.CustomerId?.ToString() ?? string.Empty),
            new("employeeId",     user.EmployeeId?.ToString() ?? string.Empty),
            new("branchCode",     user.BranchCode ?? string.Empty),
        };

        // Add all user roles as separate claims
        foreach (var role in user.Roles)
            claims.Add(new(ClaimTypes.Role, role));

        var token = new JwtSecurityToken(
            issuer:             _jwtSettings.Issuer,
            audience:           _jwtSettings.Audience,
            claims:             claims,
            notBefore:          DateTime.UtcNow,
            expires:            DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Refresh tokens are random, opaque strings stored in the database.
    // They are NOT JWTs – no information inside them.
    public string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    // Validates an EXPIRED access token to extract claims for refresh flow.
    // We validate everything EXCEPT the expiry.
    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidIssuer              = _jwtSettings.Issuer,
            ValidateAudience         = true,
            ValidAudience            = _jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = key,
            ValidateLifetime         = false  // ← Accept expired tokens for refresh
        };

        try
        {
            var principal = new JwtSecurityTokenHandler()
                .ValidateToken(token, validationParameters, out var validatedToken);

            // Ensure the token used HS256 – reject if different algorithm used (algorithm confusion attack)
            if (validatedToken is not JwtSecurityToken jwtToken ||
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
                return null;

            return principal;
        }
        catch
        {
            return null;
        }
    }
}
```

---

## 14.4 Auth Controller – Login and Refresh

```csharp
using BankingCA.Application.Auth.Commands.Login;
using BankingCA.Application.Auth.Commands.Refresh;
using BankingCA.Application.Auth.Commands.Logout;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingCA.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    // POST api/v1/auth/login
    [HttpPost("login")]
    [AllowAnonymous]  // This endpoint must be accessible without a token
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginCommand command, CancellationToken ct)
    {
        var result = await _mediator.Send(command, ct);

        if (!result.IsSuccess)
            return Unauthorized(new { result.Error });

        // Refresh token stored as HttpOnly cookie (not accessible via JavaScript – XSS protection)
        Response.Cookies.Append("refreshToken", result.Value!.RefreshToken, new CookieOptions
        {
            HttpOnly  = true,      // Not accessible via document.cookie (XSS protection)
            Secure    = true,      // Only sent over HTTPS
            SameSite  = SameSiteMode.Strict,  // CSRF protection
            Expires   = DateTimeOffset.UtcNow.AddDays(7)
        });

        // Return access token in response body (stored in memory by the client, NOT localStorage)
        return Ok(new
        {
            result.Value.AccessToken,
            result.Value.ExpiresAt,
            result.Value.User
        });
    }

    // POST api/v1/auth/refresh
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var refreshToken = Request.Cookies["refreshToken"];

        if (string.IsNullOrEmpty(refreshToken))
            return Unauthorized(new { Error = "Refresh token not found." });

        var command = new RefreshTokenCommand(request.ExpiredAccessToken, refreshToken);
        var result  = await _mediator.Send(command, ct);

        if (!result.IsSuccess)
        {
            // Clear the invalid refresh token cookie
            Response.Cookies.Delete("refreshToken");
            return Unauthorized(new { result.Error });
        }

        // Issue new refresh token cookie
        Response.Cookies.Append("refreshToken", result.Value!.NewRefreshToken, new CookieOptions
        {
            HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict,
            Expires  = DateTimeOffset.UtcNow.AddDays(7)
        });

        return Ok(new { result.Value.NewAccessToken });
    }

    // POST api/v1/auth/logout
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var userId = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;

        if (userId is not null)
            await _mediator.Send(new LogoutCommand(int.Parse(userId)), ct);

        Response.Cookies.Delete("refreshToken");
        return NoContent();
    }
}
```

### Login Command Handler:
```csharp
public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IRefreshTokenRepository refreshTokenRepository)
    {
        _userRepository          = userRepository;
        _passwordHasher          = passwordHasher;
        _tokenService            = tokenService;
        _refreshTokenRepository  = refreshTokenRepository;
    }

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken ct)
    {
        // 1. Find user
        var user = await _userRepository.GetByEmailAsync(request.Email.ToLower(), ct);

        if (user is null || !user.IsActive)
            return Result<LoginResponse>.Failure("Invalid credentials.", "INVALID_CREDENTIALS");

        // 2. Verify password (bcrypt/Argon2 – never store plaintext!)
        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            // Increment failed login count (for account lockout)
            await _userRepository.IncrementFailedLoginAsync(user.Id, ct);
            return Result<LoginResponse>.Failure("Invalid credentials.", "INVALID_CREDENTIALS");
        }

        // 3. Check account lockout (after 5 failed attempts)
        if (user.FailedLoginCount >= 5 && user.LockedUntil > DateTime.UtcNow)
            return Result<LoginResponse>.Failure(
                $"Account locked until {user.LockedUntil:HH:mm UTC}.", "ACCOUNT_LOCKED");

        // 4. Generate tokens
        var accessToken  = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        // 5. Save refresh token to database
        await _refreshTokenRepository.SaveAsync(new RefreshToken
        {
            Token      = refreshToken,
            UserId     = user.Id,
            ExpiresAt  = DateTime.UtcNow.AddDays(7),
            CreatedAt  = DateTime.UtcNow,
            IpAddress  = request.IpAddress
        }, ct);

        // 6. Reset failed login count
        await _userRepository.ResetFailedLoginAsync(user.Id, ct);

        return Result<LoginResponse>.Success(new LoginResponse(
            AccessToken:  accessToken,
            RefreshToken: refreshToken,
            ExpiresAt:    DateTime.UtcNow.AddMinutes(15),
            User: new UserDto(user.Id, user.FullName, user.Email, user.Roles)));
    }
}
```

---

## 14.5 JWT Middleware Registration

### In Program.cs:
```csharp
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer           = true,
        ValidIssuer              = jwtSettings.Issuer,

        ValidateAudience         = true,
        ValidAudience            = jwtSettings.Audience,

        ValidateIssuerSigningKey = true,
        IssuerSigningKey         = new SymmetricSecurityKey(
                                       Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),

        ValidateLifetime         = true,
        ClockSkew                = TimeSpan.Zero,  // No grace period for expired tokens
    };

    // Handle 401 responses (return JSON, not HTML redirect)
    options.Events = new JwtBearerEvents
    {
        OnChallenge = async context =>
        {
            context.HandleResponse();
            context.Response.StatusCode  = 401;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                Error = "You are not authorized. Please provide a valid access token."
            });
        },
        OnForbidden = async context =>
        {
            context.Response.StatusCode  = 403;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                Error = "You do not have permission to access this resource."
            });
        }
    };
});

// Middleware pipeline (ORDER IS CRITICAL!):
app.UseAuthentication();  // MUST come before UseAuthorization
app.UseAuthorization();
```

---

## 14.6 Roles and Policies

### Banking User Roles:
```text
Admin       – Full system access
Manager     – Branch-level access, loan approval
Teller      – Counter operations (deposit, withdrawal)
Customer    – Self-service (own accounts only)
Auditor     – Read-only access to all data
System      – Background services
```

### Policy-Based Authorization:
```csharp
// Register authorization policies in Program.cs
builder.Services.AddAuthorization(options =>
{
    // Role-based policy
    options.AddPolicy("TellerOrAbove", policy =>
        policy.RequireRole("Teller", "Manager", "Admin"));

    // Claim-based policy: Transfer only allowed if customer has verified identity
    options.AddPolicy("CanTransfer", policy =>
        policy.RequireRole("Customer")
              .RequireClaim("kycVerified", "true"));

    // Custom policy: Can approve loans only if Manager at the correct branch
    options.AddPolicy("CanApproveLoan", policy =>
        policy.RequireRole("Manager", "Admin")
              .RequireClaim("branchCode"));

    // Minimum age requirement (custom handler)
    options.AddPolicy("Over18", policy =>
        policy.AddRequirements(new MinimumAgeRequirement(18)));
});

// Custom Authorization Requirement + Handler:
public record MinimumAgeRequirement(int MinimumAge) : IAuthorizationRequirement;

public class MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MinimumAgeRequirement requirement)
    {
        var dateOfBirthClaim = context.User.FindFirst("dateOfBirth");

        if (dateOfBirthClaim is null)
            return Task.CompletedTask;  // Requirement not met

        if (DateTime.TryParse(dateOfBirthClaim.Value, out var dob))
        {
            var age = DateTime.UtcNow.Year - dob.Year;
            if (age >= requirement.MinimumAge)
                context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
```

### Applying Authorization on Controllers:
```csharp
[ApiController]
[Route("api/v1/accounts")]
[Authorize]  // All endpoints require authentication by default
public class AccountsController : ControllerBase
{
    // GET /accounts/{number} – Customer can only see their OWN account
    [HttpGet("{accountNumber}")]
    [Authorize(Roles = "Customer,Teller,Manager,Admin")]
    public async Task<IActionResult> GetAccount([FromRoute] string accountNumber, CancellationToken ct)
    {
        // Resource-based authorization: check ownership
        var customerId = int.Parse(User.FindFirst("customerId")?.Value ?? "0");

        var query  = new GetAccountQuery(accountNumber);
        var result = await _mediator.Send(query, ct);

        if (!result.IsSuccess) return NotFound();

        // If Customer role, verify they own the account
        if (User.IsInRole("Customer") && result.Value!.CustomerId != customerId)
            return Forbid();  // 403 Forbidden (account exists but they don't own it)

        return Ok(result.Value);
    }

    // POST /accounts/{number}/deposit – Teller or above only
    [HttpPost("{accountNumber}/deposit")]
    [Authorize(Policy = "TellerOrAbove")]
    public async Task<IActionResult> Deposit(
        [FromRoute] string accountNumber,
        [FromBody] DepositRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var command = new DepositCommand(accountNumber, request.Amount, request.Description, idempotencyKey);
        var result  = await _mediator.Send(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error });
    }

    // Admin only
    [HttpDelete("{accountNumber}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CloseAccount([FromRoute] string accountNumber, CancellationToken ct)
    {
        var result = await _mediator.Send(new CloseAccountCommand(accountNumber), ct);
        return result.IsSuccess ? NoContent() : BadRequest(new { result.Error });
    }
}
```

---

## 14.7 Securing Swagger UI with JWT

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Banking API", Version = "v1" });

    // Add JWT Bearer security definition to Swagger
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name         = "Authorization",
        In           = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type         = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme       = "Bearer",
        Description  = "Enter 'Bearer {your-token}'"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
```

---

## 14.8 API Key Authentication (for B2B integrations)

```csharp
// For machine-to-machine communication (e.g., partner bank integrations)
// where OAuth2 is overkill.

public class ApiKeyAuthenticationHandler
    : AuthenticationHandler<ApiKeyAuthenticationSchemeOptions>
{
    private const string ApiKeyHeader = "X-Api-Key";
    private readonly IApiKeyValidator _apiKeyValidator;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder,
        IApiKeyValidator apiKeyValidator)
        : base(options, logger, encoder)
    {
        _apiKeyValidator = apiKeyValidator;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyHeader, out var apiKeyValues))
            return AuthenticateResult.Fail("API Key header missing.");

        var apiKey = apiKeyValues.FirstOrDefault();
        var validKey = await _apiKeyValidator.ValidateAsync(apiKey!);

        if (validKey is null)
            return AuthenticateResult.Fail("Invalid API Key.");

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, validKey.PartnerName),
            new Claim(ClaimTypes.Role, "PartnerApi"),
            new Claim("partnerId", validKey.PartnerId.ToString())
        };

        var identity   = new ClaimsIdentity(claims, Scheme.Name);
        var principal  = new ClaimsPrincipal(identity);
        var ticket     = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }
}

// Register in Program.cs:
builder.Services.AddAuthentication()
    .AddScheme<ApiKeyAuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
        "ApiKey", options => { });
```

---

## 14.9 Authentication Flow Diagram

```text
┌─────────────────────────────────────────────────────────────────────────────┐
│                     COMPLETE JWT AUTH FLOW                                   │
│                                                                               │
│  INITIAL LOGIN:                                                               │
│  Client ──POST /auth/login──▶ AuthController                                 │
│               { email, password }      │                                      │
│                                        │ Validate credentials                 │
│                                        │ Generate AccessToken (15 min)        │
│                                        │ Generate RefreshToken (7 days)       │
│                                        │ Store RefreshToken in DB             │
│  Client ◀──200 OK─────────────────────┘                                      │
│    { accessToken: "eyJ..." }                                                  │
│    Cookie: refreshToken=xxxx (HttpOnly, Secure)                               │
│                                                                               │
│  AUTHENTICATED REQUESTS:                                                      │
│  Client ──GET /accounts/ACC-001──▶ AccountsController                        │
│    Header: Authorization: Bearer eyJ...    │                                  │
│                                            │ JwtBearer middleware validates   │
│                                            │ Signature, Issuer, Audience,     │
│                                            │ Expiry → Sets HttpContext.User   │
│                                            │ Authorization middleware checks  │
│                                            │ Roles / Policies                 │
│  Client ◀──200 OK─────────────────────────┘                                  │
│                                                                               │
│  TOKEN REFRESH (when access token expires):                                   │
│  Client ──POST /auth/refresh──▶ AuthController                               │
│    Body: { expiredAccessToken: "eyJ..." }                                     │
│    Cookie: refreshToken=xxxx                                                  │
│                                            │ Validate refresh token in DB    │
│                                            │ Extract userId from expired JWT  │
│                                            │ Generate new AccessToken         │
│                                            │ Rotate RefreshToken (new one)    │
│                                            │ Delete old RefreshToken from DB  │
│  Client ◀──200 OK─────────────────────────┘                                  │
│    { newAccessToken: "eyJ..." }                                               │
│    Cookie: refreshToken=yyyy (new)                                            │
│                                                                               │
│  LOGOUT:                                                                      │
│  Client ──POST /auth/logout──▶ AuthController                                │
│                                            │ Delete all refresh tokens for   │
│                                            │ this user from DB                │
│                                            │ Clear cookie                     │
│  Client ◀──204 No Content─────────────────┘                                  │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 14.10 Security Best Practices Checklist

```text
✅ Access tokens: short expiry (15 minutes)
✅ Refresh tokens: stored as HttpOnly cookies (not localStorage)
✅ Refresh tokens: stored hashed in database (not plaintext)
✅ Refresh token rotation: issue a new refresh token on every refresh
✅ All endpoints use HTTPS only
✅ JWT signature uses HS256 minimum (prefer RS256 for multi-service)
✅ Validate algorithm header (prevent algorithm confusion attacks)
✅ Use ClockSkew = TimeSpan.Zero (no grace period)
✅ Never put sensitive data (passwords, PINs) in JWT payload
✅ Implement account lockout after N failed attempts
✅ Log all authentication events (login, logout, failed attempts)
✅ Implement CORS policy to restrict allowed origins
✅ Use [AllowAnonymous] explicitly on public endpoints only

❌ Never store refresh tokens in localStorage (XSS vulnerable)
❌ Never use "none" algorithm in JWT
❌ Never use long-lived access tokens (use short access + long refresh)
❌ Never log JWT tokens (they are credentials)
```

---

## 14.11 Interview Questions (Phase 14)

**Beginner:**
1. What is the difference between Authentication and Authorization?
2. What are the three parts of a JWT token?
3. What is a refresh token? Why is it needed?

**Intermediate:**
1. Why should refresh tokens be stored in HttpOnly cookies rather than localStorage?
2. Explain the JWT refresh flow step by step.
3. What is the difference between Role-based and Policy-based authorization?

**Senior/Architect:**
1. Explain the "algorithm confusion" attack on JWT. How do you prevent it?
2. How would you implement centralized authentication for 10 microservices? (OAuth2 + OpenID Connect, API Gateway pattern)
3. Design a system to revoke a JWT token immediately (before expiry). What are the trade-offs? (Token blacklist in Redis, Sliding expiry, Reference tokens)

---

> Phase 14 Complete. Continue to Phase 15.
