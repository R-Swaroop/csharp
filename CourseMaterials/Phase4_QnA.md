# Phase 4: ASP.NET Core Internal Architecture — Q&A Practice

> **Focus:** Kestrel, middleware pipeline, DI lifetimes, captive dependency, HttpContext, filters.

---

## Q1: Kestrel vs IIS

**Question:** Your team deploys a .NET Core API to a Linux Docker container. Can you use IIS? What do you use instead?

**Answer:**
**No!** IIS is Windows-only. Use **Kestrel** — it's the built-in, cross-platform HTTP server.

```text
DEPLOYMENT SCENARIOS:
┌──────────────────────────────────────────────────────┐
│ Windows (IIS + Kestrel):                             │
│ ┌──────────┐     ┌─────────────┐     ┌──────────┐   │
│ │ Internet │ ──→ │    IIS      │ ──→ │ Kestrel  │   │
│ │          │     │ (Reverse    │     │ (.NET    │   │
│ │          │     │  Proxy)     │     │  app)    │   │
│ └──────────┘     └─────────────┘     └──────────┘   │
│                                                      │
│ Linux/Docker (Nginx + Kestrel):                      │
│ ┌──────────┐     ┌─────────────┐     ┌──────────┐   │
│ │ Internet │ ──→ │   Nginx     │ ──→ │ Kestrel  │   │
│ │          │     │ (Reverse    │     │ (.NET    │   │
│ │          │     │  Proxy)     │     │  app)    │   │
│ └──────────┘     └─────────────┘     └──────────┘   │
│                                                      │
│ ⚠️ NEVER expose Kestrel directly to the internet!   │
│    Always put a reverse proxy in front (IIS/Nginx)   │
│    for: SSL termination, load balancing, caching     │
└──────────────────────────────────────────────────────┘
```

---

## Q2: Middleware Pipeline — The Onion Model

**Question:** What's the console output for a request to `GET /api/test`?

```csharp
app.Use(async (context, next) =>
{
    Console.WriteLine("A - Before");
    await next(context);
    Console.WriteLine("A - After");
});

app.Use(async (context, next) =>
{
    Console.WriteLine("B - Before");
    await next(context);
    Console.WriteLine("B - After");
});

app.Run(async context =>
{
    Console.WriteLine("C - Terminal");
    await context.Response.WriteAsync("Hello");
});
```

**Answer:**
```
A - Before
B - Before
C - Terminal
B - After
A - After
```

```text
THE ONION MODEL:
┌──────────────────────────────────────────────────────┐
│              REQUEST →                                │
│  ┌──────────────────────────────────────────────┐    │
│  │ Middleware A: Before                          │    │
│  │  ┌──────────────────────────────────────┐    │    │
│  │  │ Middleware B: Before                  │    │    │
│  │  │  ┌──────────────────────────────┐    │    │    │
│  │  │  │ Terminal (C): Writes response │    │    │    │
│  │  │  └──────────────────────────────┘    │    │    │
│  │  │ Middleware B: After                  │    │    │
│  │  └──────────────────────────────────────┘    │    │
│  │ Middleware A: After                          │    │
│  └──────────────────────────────────────────────┘    │
│              ← RESPONSE                               │
│                                                      │
│ app.Use()  = Pass-through (calls next)               │
│ app.Run()  = Terminal (no next, ends pipeline)       │
│ app.Map()  = Branches pipeline based on path         │
└──────────────────────────────────────────────────────┘
```

---

## Q3: Short-Circuiting Middleware

**Question:** What happens when `app.Use` does NOT call `await next()`?

```csharp
app.Use(async (context, next) =>
{
    if (!context.Request.Headers.ContainsKey("X-Api-Key"))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("API Key missing");
        return;  // ← No next()!
    }
    await next(context);
});

app.MapControllers();
```

**Answer:**
The pipeline is **short-circuited**. If the header is missing, the response is sent immediately — `MapControllers()` never executes. The controller action never runs.

```text
SHORT-CIRCUIT:
┌────────────────────────────────────────────┐
│ Request WITHOUT X-Api-Key header:          │
│                                            │
│ API Key Middleware → 401 "API Key missing" │
│                  ↑ STOPS HERE              │
│                  │                         │
│ MapControllers   │ NEVER REACHED           │
│                                            │
│ Request WITH X-Api-Key header:             │
│                                            │
│ API Key Middleware → next() →              │
│ MapControllers → Controller Action ✅       │
└────────────────────────────────────────────┘
```

This is how authentication, rate limiting, and IP blocking middleware work — they reject invalid requests before reaching controllers.

---

## Q4: Custom Middleware Class

**Question:** Convert this inline middleware to a class-based middleware:

```csharp
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    await next(context);
    stopwatch.Stop();
    Console.WriteLine($"{context.Request.Path} took {stopwatch.ElapsedMilliseconds}ms");
});
```

**Answer:**

```csharp
// RequestTimingMiddleware.cs
public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _logger;

    // Constructor runs ONCE (middleware is Singleton!)
    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // InvokeAsync runs PER REQUEST
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        await _next(context);  // Call next middleware

        stopwatch.Stop();
        _logger.LogInformation(
            "{Method} {Path} responded {StatusCode} in {Elapsed}ms",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }
}

// Extension method for clean registration
public static class RequestTimingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestTiming(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestTimingMiddleware>();
    }
}

// Program.cs
app.UseRequestTiming();
```

```text
MIDDLEWARE CLASS RULES:
┌──────────────────────────────────────────────────────┐
│ 1. Constructor receives RequestDelegate _next        │
│    → Also receives DI services (logger, etc.)       │
│                                                      │
│ 2. Must have InvokeAsync(HttpContext) method          │
│    → Called once per request                         │
│                                                      │
│ 3. Middleware is SINGLETON lifetime!                  │
│    → ⚠️ Never inject Scoped services in constructor │
│    → Inject Scoped services in InvokeAsync instead  │
│                                                      │
│ 4. Must call _next(context) to continue pipeline     │
│    (unless short-circuiting)                         │
└──────────────────────────────────────────────────────┘
```

---

## Q5: DI Service Lifetimes

**Question:** What's the output?

```csharp
public class MyService
{
    public Guid Id { get; } = Guid.NewGuid();
}

// Registration:
builder.Services.AddSingleton<MyService>();   // Service A
builder.Services.AddScoped<MyService>();       // Service B
builder.Services.AddTransient<MyService>();    // Service C
```

If two requests come in and each resolves the service twice within the same request, how many unique `Id` values will you see?

**Answer:**

```text
SERVICE LIFETIMES VISUALIZED:

                    Request 1         Request 2
                  Resolve  Resolve  Resolve  Resolve
                   #1       #2       #1       #2
┌───────────┬──────────────────────────────────────┐
│ SINGLETON │  ID: aaa     aaa      aaa      aaa   │
│           │  (Same instance FOREVER)              │
│           │  Created: 1 time total                │
├───────────┼──────────────────────────────────────┤
│ SCOPED    │  ID: bbb     bbb      ccc      ccc   │
│           │  (Same within request, new per request)│
│           │  Created: 2 times (1 per request)     │
├───────────┼──────────────────────────────────────┤
│ TRANSIENT │  ID: ddd     eee      fff      ggg   │
│           │  (New instance EVERY time resolved)   │
│           │  Created: 4 times total               │
└───────────┴──────────────────────────────────────┘

WHEN TO USE EACH:
┌──────────────┬──────────────────────────────────────┐
│ Singleton    │ Configuration, caching, logging,      │
│              │ IHttpClientFactory, thread-safe only! │
├──────────────┼──────────────────────────────────────┤
│ Scoped       │ DbContext, UnitOfWork,                │
│              │ request-specific services              │
├──────────────┼──────────────────────────────────────┤
│ Transient    │ Lightweight, stateless services,      │
│              │ validators, formatters                │
└──────────────┴──────────────────────────────────────┘
```

---

## Q6: The Captive Dependency Problem ⚠️

**Question:** What's wrong with this registration?

```csharp
services.AddSingleton<ICacheService, CacheService>();
services.AddScoped<IDbContext, AppDbContext>();

public class CacheService
{
    private readonly IDbContext _db;
    public CacheService(IDbContext db)
    {
        _db = db; // What happens here?
    }
}
```

**Answer:**
**Captive Dependency!** The Singleton captures a Scoped service and holds it forever.

```text
CAPTIVE DEPENDENCY EXPLAINED:

APPLICATION LIFETIME
┌──────────────────────────────────────────────────────┐
│ SINGLETON: CacheService (created ONCE at startup)    │
│    ↓ depends on                                      │
│ SCOPED: DbContext (should live per request)          │
│                                                      │
│ Request 1    Request 2    Request 3                  │
│ ┌─────────┐ ┌─────────┐ ┌─────────┐                 │
│ │DbContext│ │DbContext│ │DbContext│                  │
│ │   #1    │ │   #2    │ │   #3    │                  │
│ └────┬────┘ └─────────┘ └─────────┘                  │
│      │                                                │
│      └──────► CacheService holds                     │
│               DbContext #1 FOREVER                    │
│               DbContext #2, #3 created                │
│               but CacheService never gets them!       │
│                                                      │
│ PROBLEM: After Request 1, DbContext #1 is DISPOSED   │
│          CacheService still references it → 💥        │
│          ObjectDisposedException!                     │
└──────────────────────────────────────────────────────┘
```

**Complete Dependency Safety Matrix:**

```text
                    DEPENDENCY (Child)
            Singleton  Scoped  Transient
C  Singleton    ✅       ❌       ⚠️
O                     CAPTIVE!  Loses transient
N  Scoped       ✅       ✅       ✅
S
U  Transient    ✅       ⚠️       ✅
M                     Risky if
E                     outside scope
R
```

**Fix Options:**

```csharp
// Option 1: Use IServiceScopeFactory
public class CacheService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CacheService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task RefreshCacheAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Use db safely within this scope
    }
}

// Option 2: Make CacheService Scoped instead
services.AddScoped<ICacheService, CacheService>();
```

**.NET Core Safety Net:** In Development mode, .NET detects this:
```
InvalidOperationException: Cannot consume scoped service 'AppDbContext'
from singleton 'CacheService'.
```

---

## Q7: Singleton → Transient Captive Dependency

**Question:** Is this safe?

```csharp
services.AddSingleton<IBackgroundWorker, BackgroundWorker>();
services.AddTransient<IEmailSender, SmtpEmailSender>();

public class BackgroundWorker
{
    private readonly IEmailSender _sender;
    public BackgroundWorker(IEmailSender sender) { _sender = sender; }
}
```

**Answer:**
**⚠️ Not ideal!** The Transient `IEmailSender` is injected once into the Singleton. It **loses its transient behavior** — it becomes effectively Singleton too.

```text
SINGLETON → TRANSIENT PROBLEM:

┌──────────────────────────────────────────────────────┐
│ SINGLETON: BackgroundWorker (created ONCE)           │
│    ↓ depends on                                      │
│ TRANSIENT: SmtpEmailSender (should be fresh each use)│
│                                                      │
│ ┌─────────────────────────┐                          │
│ │ BackgroundWorker        │                          │
│ │  ┌──────────────────┐   │                          │
│ │  │ SmtpEmailSender  │   │ ← Created ONCE with     │
│ │  │ (stuck forever!) │   │   BackgroundWorker       │
│ │  └──────────────────┘   │                          │
│ └─────────────────────────┘                          │
│                                                      │
│ If SmtpEmailSender has internal state (connection    │
│ pool, counters), that state is now SHARED and never  │
│ reset — potential memory leaks and stale connections! │
└──────────────────────────────────────────────────────┘
```

---

## Q8: Scoped → Singleton (Safe!)

**Question:** Why is this perfectly safe?

```csharp
services.AddScoped<IUserService, UserService>();
services.AddSingleton<ILogger<UserService>, Logger<UserService>>();

public class UserService
{
    private readonly ILogger<UserService> _logger;
    public UserService(ILogger<UserService> logger) { _logger = logger; }
}
```

**Answer:**

```text
SCOPED → SINGLETON: SAFE ✅

REQUEST 1                REQUEST 2
┌──────────────┐        ┌──────────────┐
│ UserService  │        │ UserService  │
│ (Request 1)  │        │ (Request 2)  │
│      ↓       │        │      ↓       │
│  ┌───────────┴────────┴───────────┐  │
│  │       Logger (Singleton)       │  │
│  │    Lives for entire app life   │  │
│  │    ✅ Always available         │  │
│  └────────────────────────────────┘  │
└──────────────┘        └──────────────┘

WHY SAFE:
• Singleton outlives the Scoped service
• When UserService is disposed, Logger still exists
• No disposal issue — Singleton is never disposed
  until app shutdown
```

---

## Q9: Transient → Scoped (Risky!)

**Question:** When does Transient → Scoped become dangerous?

**Answer:**

```text
TRANSIENT → SCOPED: RISKY ⚠️

INSIDE A REQUEST: ✅ Safe
┌──────────────────────────────────────┐
│ Request 1 (has a scope)              │
│  ┌──────────────┐                    │
│  │ TRANSIENT    │                    │
│  │ EmailService │ → Scoped DbContext │
│  └──────────────┘   ✅ Scope exists  │
└──────────────────────────────────────┘

OUTSIDE A REQUEST: ❌ Dangerous
┌──────────────────────────────────────┐
│ Background Job (NO request scope)    │
│  ┌──────────────┐                    │
│  │ TRANSIENT    │                    │
│  │ ReportGen    │ → Scoped DbContext │
│  └──────────────┘   ❌ NO SCOPE!    │
│                     Exception! 💥    │
└──────────────────────────────────────┘

FIX: Use IServiceScopeFactory in background jobs
using var scope = _scopeFactory.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
```

---

## Q10: HttpContext

**Question:** Can you access `HttpContext` from a service class? How?

**Answer:**

```csharp
// ❌ WRONG — HttpContext doesn't exist in services
public class AuditService
{
    public void Log(string action)
    {
        var userId = HttpContext.User.Identity.Name; // ❌ Compile error!
    }
}

// ✅ CORRECT — Use IHttpContextAccessor
services.AddHttpContextAccessor(); // Register in Program.cs

public class AuditService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void Log(string action)
    {
        var userId = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        var ip = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress;
        // Log audit trail with user info
    }
}
```

```text
HttpContext ACCESS RULES:
┌──────────────────────────────────────────────────────┐
│ Controllers    → this.HttpContext          (direct)  │
│ Middleware     → context parameter         (direct)  │
│ Services       → IHttpContextAccessor      (inject)  │
│ Background     → ❌ NO HttpContext exists!            │
│   tasks        → Pass data explicitly instead        │
│                                                      │
│ ⚠️ HttpContext is NOT thread-safe!                   │
│    Don't pass it between threads or store it.       │
└──────────────────────────────────────────────────────┘
```

---

## Q11: Action Filters

**Question:** What's the execution order of these filters?

```csharp
// Global filter
builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalLogFilter>();
});

// Controller filter
[ServiceFilter(typeof(AuditFilter))]
public class AccountsController : ControllerBase
{
    // Action filter
    [TypeFilter(typeof(ValidationFilter))]
    [HttpPost]
    public IActionResult Create(AccountDto dto) { ... }
}
```

**Answer:**

```text
FILTER EXECUTION ORDER (Pipeline):

        REQUEST →
┌──────────────────────────────────────────────────────┐
│ 1. Authorization Filters    (check permissions)      │
│ 2. Resource Filters         (caching, short-circuit) │
│ 3. Action Filters           (before/after action)    │
│    ├── Global: GlobalLogFilter.OnActionExecuting     │
│    ├── Controller: AuditFilter.OnActionExecuting     │
│    └── Action: ValidationFilter.OnActionExecuting    │
│ 4. ═══════ ACTION EXECUTES ═══════                   │
│    ├── Action: ValidationFilter.OnActionExecuted     │
│    ├── Controller: AuditFilter.OnActionExecuted      │
│    └── Global: GlobalLogFilter.OnActionExecuted      │
│ 5. Exception Filters        (handle exceptions)      │
│ 6. Result Filters           (before/after result)    │
└──────────────────────────────────────────────────────┘
        ← RESPONSE

Order: Global → Controller → Action (in)
       Action → Controller → Global (out)
```

---

## Q12: Middleware vs Filters

**Question:** When do you use middleware vs filters?

**Answer:**

```text
MIDDLEWARE vs FILTERS:
┌──────────────────────┬──────────────────────────────┐
│ MIDDLEWARE            │ FILTERS                      │
├──────────────────────┼──────────────────────────────┤
│ Runs on ALL requests │ Only on controller actions   │
│ Pipeline-level       │ MVC-level                    │
│ No access to MVC     │ Full access to ActionContext │
│ context/models       │ ModelState, ActionResult     │
│                      │                              │
│ USE FOR:             │ USE FOR:                     │
│ • Logging all reqs   │ • Model validation           │
│ • Authentication     │ • Audit logging per action   │
│ • Rate limiting      │ • Response caching per action│
│ • CORS               │ • Custom authorization       │
│ • Exception handling │ • Input transformation       │
│ • Request timing     │ • Action-specific logic      │
└──────────────────────┴──────────────────────────────┘

Rule of thumb:
  Cross-cutting (all requests) → Middleware
  MVC-specific (actions/controllers) → Filters
```

---

## Q13: Options Pattern

**Question:** What's the difference between `IOptions<T>`, `IOptionsSnapshot<T>`, and `IOptionsMonitor<T>`?

**Answer:**

```csharp
// All three read configuration, but differ in lifetime:

public class MyService
{
    // IOptions<T> — Singleton, reads config ONCE at startup
    public MyService(IOptions<JwtSettings> options)
    {
        var secret = options.Value.SecretKey; // Same value forever
    }

    // IOptionsSnapshot<T> — Scoped, re-reads each request
    public MyService(IOptionsSnapshot<JwtSettings> options)
    {
        var secret = options.Value.SecretKey; // Fresh each request
    }

    // IOptionsMonitor<T> — Singleton, but detects changes
    public MyService(IOptionsMonitor<JwtSettings> options)
    {
        var secret = options.CurrentValue.SecretKey;
        options.OnChange(newSettings =>
        {
            // React to config file changes in real-time!
        });
    }
}
```

```text
OPTIONS PATTERN COMPARISON:
┌──────────────────────┬───────────┬──────────┬──────────────┐
│                      │ IOptions  │ IOptions │ IOptions     │
│                      │ <T>       │ Snapshot │ Monitor<T>   │
├──────────────────────┼───────────┼──────────┼──────────────┤
│ Lifetime             │ Singleton │ Scoped   │ Singleton    │
│ Reads config         │ Once      │ Per req  │ On change    │
│ Supports reload      │ ❌        │ ✅       │ ✅           │
│ Change notification  │ ❌        │ ❌       │ ✅ OnChange  │
│ Use in Singleton svc │ ✅        │ ❌       │ ✅           │
│ Use in Scoped svc    │ ✅        │ ✅       │ ✅           │
└──────────────────────┴───────────┴──────────┴──────────────┘

Default recommendation:
  Singleton services → IOptionsMonitor<T>
  Scoped services    → IOptionsSnapshot<T>
  Static config      → IOptions<T>
```

---

## Q14: Middleware Injection Trap

**Question:** Why does this middleware crash?

```csharp
public class BadMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDbContext _db; // ❌ Injected in constructor

    public BadMiddleware(RequestDelegate next, IDbContext db)
    {
        _next = next;
        _db = db;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var users = await _db.Users.ToListAsync(); // 💥 Disposed!
        await _next(context);
    }
}
```

**Answer:**
Middleware is **Singleton** — it's created once. But `IDbContext` is **Scoped** — it's created per request. This is the captive dependency again!

```csharp
// ✅ Fix: Inject Scoped services in InvokeAsync, not constructor
public class GoodMiddleware
{
    private readonly RequestDelegate _next;

    public GoodMiddleware(RequestDelegate next) // Only Singleton deps here
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IDbContext db)
    {
        // db is resolved from the request's scope — safe!
        var users = await db.Users.ToListAsync();
        await _next(context);
    }
}
```

```text
MIDDLEWARE DI RULES:
┌──────────────────────────────────────────────────────┐
│ Constructor (runs ONCE):                             │
│   ✅ RequestDelegate, ILogger, IOptions              │
│   ❌ DbContext, IUserService (Scoped services)       │
│                                                      │
│ InvokeAsync (runs PER REQUEST):                      │
│   ✅ Any service — resolved from request scope       │
│   ✅ DbContext, Scoped services (injected as params) │
└──────────────────────────────────────────────────────┘
```

---

## Q15: ValidateScopes

**Question:** How do you detect captive dependencies automatically?

**Answer:**

```csharp
// Program.cs — enabled by default in Development!
var builder = WebApplication.CreateBuilder(args);

// Explicitly enable scope validation:
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;   // Detect captive dependencies
    options.ValidateOnBuild = true;  // Detect missing registrations at startup
});
```

```text
ValidateScopes + ValidateOnBuild:
┌──────────────────────────────────────────────────────┐
│ ValidateScopes = true:                               │
│   → Throws InvalidOperationException if Singleton    │
│     tries to consume Scoped service                  │
│   → "Cannot consume scoped service 'X' from          │
│      singleton 'Y'"                                  │
│                                                      │
│ ValidateOnBuild = true:                              │
│   → At app.Build(), validates ALL registrations      │
│   → Catches missing services BEFORE first request    │
│   → "No service for type 'IAccountService'"          │
│                                                      │
│ ⚠️ Both are ON by default in Development             │
│    Both are OFF in Production (performance)          │
│                                                      │
│ RECOMMENDATION: Enable both in CI/CD tests too       │
│    to catch issues before deployment!                │
└──────────────────────────────────────────────────────┘
```
