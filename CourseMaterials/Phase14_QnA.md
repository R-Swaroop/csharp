# Phase 14: Authentication & Authorization — Q&A Practice

> **Focus:** JWT tokens, Refresh Tokens, Claims, Policy-based Authorization, Middleware order.

---

## Q1: JWT Structure & Security

**Question:** What are the three components of a JWT, and can a client decrypt and read the payload?

**Answer:**

```text
JWT STRUCTURE:  Header.Payload.Signature

1. Header: Alg & Token Type (Base64Url encoded)
2. Payload: Claims like sub, email, roles, exp (Base64Url encoded)
3. Signature: HMACSHA256(Header + Payload, SecretKey)

⚠️ SECURITY TRAP:
Payload is Base64 ENCODED, NOT ENCRYPTED!
Anyone can decode a JWT payload at jwt.io and read claims.
NEVER store sensitive secrets (passwords, PINs, SSNs) inside JWT payload!
```

---

## Q2: Refresh Token Architecture

**Question:** Why do we use short-lived Access Tokens with long-lived Refresh Tokens instead of a single long-lived Access Token?

**Answer:**

```text
REFRESH TOKEN FLOW:
┌──────────┐                                      ┌──────────────┐
│  Client  │ ─── 1. Login (User/Pass) ──────────→ │  Auth Server │
│          │ ←── 2. AccessToken (15m expire) ──── │              │
│          │     + RefreshToken (7d in DB) ────── │              │
│          │                                      └──────────────┘
│          │
│          │ ─── 3. Call API with AccessToken ──→ ┌──────────────┐
│          │ ←── 4. 401 Unauthorized (Expired) ── │  Resource API│
│          │                                      └──────────────┘
│          │
│          │ ─── 5. POST /refresh (RefreshToken)→ ┌──────────────┐
│          │ ←── 6. New AccessToken + RefreshToken│  Auth Server │
└──────────┘                                      └──────────────┘

WHY:
• Access Token cannot be revoked without DB lookup on every request. Keeping it short-lived (15 min) limits damage if stolen.
• Refresh Token is checked against DB during refresh, allowing instant revocation if compromised.
```

---

## Q3: Custom Policy Authorization

**Question:** Implement a custom Authorization Policy requirement in ASP.NET Core that requires a user to be at least 18 years old.

**Answer:**

```csharp
// 1. Requirement
public class MinimumAgeRequirement : IAuthorizationRequirement
{
    public int MinimumAge { get; }
    public MinimumAgeRequirement(int age) => MinimumAge = age;
}

// 2. Handler
public class MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MinimumAgeRequirement requirement)
    {
        var dobClaim = context.User.FindFirst(c => c.Type == ClaimTypes.DateOfBirth);
        if (dobClaim == null) return Task.CompletedTask;

        var dob = DateTime.Parse(dobClaim.Value);
        var age = DateTime.Today.Year - dob.Year;

        if (age >= requirement.MinimumAge)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

// 3. Program.cs Registration
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AtLeast18", policy =>
        policy.Requirements.Add(new MinimumAgeRequirement(18)));
});
builder.Services.AddSingleton<IAuthorizationHandler, MinimumAgeHandler>();

// 4. Controller Usage
[Authorize(Policy = "AtLeast18")]
[HttpPost("apply-loan")]
public IActionResult ApplyLoan() => Ok("Application received");
```
