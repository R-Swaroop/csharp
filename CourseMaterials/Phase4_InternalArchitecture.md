# Mastering ASP.NET Core Web API
## PHASE 4 – ASP.NET Core Internal Architecture

> **Principal Architect's Note:** Understanding the internal architecture of ASP.NET Core is what separates a junior developer from a senior architect. You can be productive without this knowledge, but you cannot diagnose production issues, optimize performance, or design enterprise middleware without it.

---

## 4.1 The Big Picture – How ASP.NET Core Works Internally

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                    ASP.NET CORE INTERNAL ARCHITECTURE                         │
│                                                                               │
│  ┌──────────────┐      ┌──────────────────────────────────────────────────┐  │
│  │   Client     │─────▶│              KESTREL (HTTP Server)               │  │
│  │ (Browser /   │◀─────│  Parses raw TCP bytes into HttpContext           │  │
│  │  Mobile App) │      └──────────────────────────────────────────────────┘  │
│  └──────────────┘                             │                               │
│                                               ▼                               │
│                          ┌────────────────────────────────────────────────┐  │
│                          │           MIDDLEWARE PIPELINE                   │  │
│                          │                                                 │  │
│                          │  ┌─────────────────────────────────────────┐   │  │
│                          │  │ 1. Exception Handling Middleware         │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 2. HTTPS Redirection Middleware          │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 3. Static Files Middleware               │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 4. Routing Middleware                    │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 5. Rate Limiting Middleware              │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 6. Authentication Middleware             │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 7. Authorization Middleware              │   │  │
│                          │  ├─────────────────────────────────────────┤   │  │
│                          │  │ 8. Controller Endpoint (Action Method)   │   │  │
│                          │  └─────────────────────────────────────────┘   │  │
│                          └────────────────────────────────────────────────┘  │
│                                               │                               │
│                          ┌────────────────────────────────────────────────┐  │
│                          │         DEPENDENCY INJECTION CONTAINER          │  │
│                          │   (Provides services to Middleware + Controllers)│  │
│                          └────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## 4.2 Kestrel – The Web Server

### What is Kestrel?
Kestrel is ASP.NET Core's built-in, cross-platform HTTP server. It is built on top of `libuv` (now `System.Net.Sockets`) and uses async I/O to handle thousands of concurrent connections efficiently.

### Why Kestrel?
The old ASP.NET required IIS on Windows. Kestrel runs everywhere – Windows, Linux, macOS, Docker – enabling true cross-platform deployment.

### Kestrel vs IIS:
```text
┌──────────────┬──────────────────────────┬──────────────────────────────┐
│ Feature      │ Kestrel                  │ IIS                          │
├──────────────┼──────────────────────────┼──────────────────────────────┤
│ OS Support   │ Windows, Linux, macOS    │ Windows only                 │
│ Performance  │ Very High (raw socket)   │ High (via AspNetCoreModule)  │
│ Config       │ Code (Program.cs)        │ GUI or applicationHost.config│
│ Internet use │ Behind reverse proxy     │ Directly internet-facing     │
│ Docker       │ ✅ Native                │ ❌ Windows containers only   │
└──────────────┴──────────────────────────┴──────────────────────────────┘
```

### Configuring Kestrel in Program.cs:
```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    // Listen on port 5000 for HTTP
    options.ListenLocalhost(5000);

    // Listen on port 5001 for HTTPS with a certificate
    options.ListenLocalhost(5001, listenOptions =>
    {
        listenOptions.UseHttps();
    });

    // Enterprise: Set limits to protect against DDoS
    options.Limits.MaxConcurrentConnections = 10_000;
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10 MB
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
});
```

---

## 4.3 Middleware Pipeline – The Core Concept

### What is Middleware?
Middleware components form a pipeline that processes HTTP requests and responses. Each middleware:
1. Receives the `HttpContext`
2. Can perform work **before** passing to the next middleware (e.g., validate auth)
3. Calls `await next(context)` to pass control to the next middleware
4. Can perform work **after** the next middleware completes (on the way back out)

### The Onion Model:
```text
                Request Direction →
─────────────────────────────────────────────────────────────────
Middleware A: Before │ Middleware B: Before │ Middleware C: Before │ Action
─────────────────────────────────────────────────────────────────
                     Response Direction ←
─────────────────────────────────────────────────────────────────
Middleware A: After  │ Middleware B: After  │ Middleware C: After  │
─────────────────────────────────────────────────────────────────
```

### Creating Custom Middleware:

```csharp
// Method 1: Inline using app.Use (for simple middleware)
app.Use(async (context, next) =>
{
    // Code here runs BEFORE the next middleware
    Console.WriteLine($"[{DateTime.UtcNow}] Request: {context.Request.Method} {context.Request.Path}");

    await next(context); // Call the next middleware

    // Code here runs AFTER the next middleware (on the way back)
    Console.WriteLine($"[{DateTime.UtcNow}] Response: {context.Response.StatusCode}");
});

// Method 2: Middleware Class (preferred for production – testable and reusable)
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    // RequestDelegate is a function that takes HttpContext → Task
    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        _logger.LogInformation("→ {Method} {Path}", context.Request.Method, context.Request.Path);

        await _next(context);

        stopwatch.Stop();
        _logger.LogInformation("← {StatusCode} in {Elapsed}ms",
            context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
    }
}

// Extension method for clean registration
public static class RequestLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
        => app.UseMiddleware<RequestLoggingMiddleware>();
}

// In Program.cs:
app.UseRequestLogging();
```

### Global Exception Handling Middleware (Production Pattern):
```csharp
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred. TraceId: {TraceId}",
                context.TraceIdentifier);

            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        // Map exception types to HTTP status codes
        var (statusCode, message) = exception switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, exception.Message),
            KeyNotFoundException => (StatusCodes.Status404NotFound, exception.Message),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (StatusCodes.Status500InternalServerError, "An internal server error occurred.")
        };

        context.Response.StatusCode = statusCode;

        // Return RFC 7807 Problem Details format
        var problem = new
        {
            type = $"https://httpstatuses.com/{statusCode}",
            title = message,
            status = statusCode,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsJsonAsync(problem);
    }
}
```

---

## 4.4 Dependency Injection – Advanced Patterns

### The DI Container Lifecycle:
```text
┌─────────────────────────────────────────────────────────────────────┐
│                    DI CONTAINER LIFECYCLE                            │
│                                                                      │
│  Singleton     ──────────────────────────────── (App Lifetime)      │
│                Created once, shared across all requests              │
│                                                                      │
│  Scoped        [─── Request 1 ───][─── Request 2 ───]               │
│                One per request, shared within request                │
│                                                                      │
│  Transient     [↑] [↑] [↑] [↑] [↑] [↑] [↑]                        │
│                New instance every time it is requested               │
└─────────────────────────────────────────────────────────────────────┘
```

### Captive Dependency Problem (Common Senior Interview Topic):
```csharp
// ❌ WRONG: A Singleton capturing a Scoped dependency
// The Scoped service is "captured" and lives for the Singleton's lifetime.
// This can cause data leakage between requests and race conditions.
builder.Services.AddSingleton<IPaymentProcessor, PaymentProcessor>();
// PaymentProcessor injects IDbContext (Scoped) → PROBLEM

// ✅ CORRECT: Inject IServiceScopeFactory into Singleton
public class PaymentProcessor : IPaymentProcessor
{
    private readonly IServiceScopeFactory _scopeFactory;

    public PaymentProcessor(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task Process(Payment payment)
    {
        // Create a scope manually to resolve Scoped services
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BankingDbContext>();
        // Use dbContext within this scope
    }
}
```

---

## 4.5 Configuration System

ASP.NET Core uses a hierarchical configuration system. Values from later sources override earlier ones.

```text
Configuration Loading Order (each overrides the previous):
┌────────────────────────────────────────────────────────────────┐
│ 1. appsettings.json                      (lowest priority)     │
│ 2. appsettings.{Environment}.json        (environment-specific)│
│ 3. User Secrets (Development only)       (local developer)     │
│ 4. Environment Variables                 (Docker, Kubernetes)  │
│ 5. Command-line arguments                (highest priority)    │
└────────────────────────────────────────────────────────────────┘
```

### Options Pattern (Enterprise Standard):
Instead of reading config directly with `IConfiguration["Key"]`, use the Options Pattern for strongly-typed configuration.

```csharp
// 1. Define a configuration class
public class JwtSettings
{
    // The section name in appsettings.json
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}

// 2. In appsettings.json:
// "JwtSettings": {
//   "SecretKey": "...",
//   "Issuer": "BankingApi",
//   "Audience": "BankingClients",
//   "ExpiryMinutes": 60
// }

// 3. In Program.cs – bind and register:
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));

// 4. Inject and use in a service:
public class TokenService
{
    private readonly JwtSettings _jwtSettings;

    // IOptions<T> gives access to the settings object.
    public TokenService(IOptions<JwtSettings> jwtOptions)
    {
        _jwtSettings = jwtOptions.Value;
    }

    public string GenerateToken(string userId)
    {
        // Use _jwtSettings.SecretKey etc.
    }
}
```

---

## 4.6 Routing and Endpoint Mapping

### Attribute Routing:
```csharp
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public class AccountsController : ControllerBase
{
    // GET api/v1/accounts
    [HttpGet]
    public IActionResult GetAll() => Ok();

    // GET api/v1/accounts/ACC-001
    [HttpGet("{accountNumber}")]
    public IActionResult GetByNumber([FromRoute] string accountNumber) => Ok();

    // GET api/v1/accounts/ACC-001/transactions?from=2024-01-01&page=1&pageSize=20
    [HttpGet("{accountNumber}/transactions")]
    public IActionResult GetTransactions(
        [FromRoute] string accountNumber,
        [FromQuery] DateTime from,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return Ok();
    }
}
```

### Route Constraints:
```csharp
// :int – must be an integer
[HttpGet("{id:int}")]

// :guid – must be a GUID
[HttpGet("{id:guid}")]

// :minlength(3) – minimum string length
[HttpGet("{code:minlength(3)}")]

// :range(1, 100) – must be between 1 and 100
[HttpGet("{page:range(1, 100)}")]

// :regex(...) – matches a regex pattern
[HttpGet("{accountNumber:regex(ACC-\\d{{6}})}")]
```

---

## 4.7 Model Binding and Validation

Model binding is the process of mapping HTTP request data to action method parameters.

```text
┌────────────────────────────────────────────────────────────────┐
│                   MODEL BINDING SOURCES                         │
├────────────────┬───────────────────────────────────────────────┤
│ [FromRoute]    │ URL path: /api/customers/{id}                  │
│ [FromQuery]    │ Query string: ?page=1&pageSize=10              │
│ [FromBody]     │ Request body (JSON/XML)                        │
│ [FromHeader]   │ HTTP header: X-Correlation-Id                  │
│ [FromForm]     │ Form data (file uploads)                       │
│ [FromServices] │ DI container (inject into action params)       │
└────────────────┴───────────────────────────────────────────────┘
```

### Validation with FluentValidation (Enterprise Standard):
DataAnnotations work for simple cases. For complex business rules, use **FluentValidation**:

```csharp
// Install: dotnet add package FluentValidation.AspNetCore

public class CreateCustomerDtoValidator : AbstractValidator<CreateCustomerDto>
{
    public CreateCustomerDtoValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .Length(2, 50).WithMessage("First name must be 2-50 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email address.");

        RuleFor(x => x.DateOfBirth)
            .NotEmpty()
            .Must(dob => dob < DateTime.UtcNow.AddYears(-18))
            .WithMessage("Customer must be at least 18 years old.");

        // Banking rule: Indian phone numbers
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^[6-9]\d{9}$")
            .WithMessage("Invalid Indian phone number.");
    }
}

// Register in Program.cs:
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
```

---

## 4.8 Action Filters

Filters intercept the MVC action execution pipeline. They run after routing but before/after action methods.

```text
┌───────────────────────────────────────────────────────────────────────┐
│                      FILTER PIPELINE                                   │
│                                                                         │
│  Authorization Filters                                                  │
│        ↓                                                                │
│  Resource Filters                                                       │
│        ↓                                                                │
│  Model Binding                                                          │
│        ↓                                                                │
│  Action Filters (Before) → Action Method → Action Filters (After)      │
│        ↓                                                                │
│  Exception Filters (if exception thrown)                                │
│        ↓                                                                │
│  Result Filters (Before) → Result Execution → Result Filters (After)   │
└───────────────────────────────────────────────────────────────────────┘
```

### Practical Action Filter – Request/Response Logging:
```csharp
public class ApiLoggingFilter : IAsyncActionFilter
{
    private readonly ILogger<ApiLoggingFilter> _logger;

    public ApiLoggingFilter(ILogger<ApiLoggingFilter> logger)
    {
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        // BEFORE the action
        var actionName = context.ActionDescriptor.DisplayName;
        _logger.LogInformation("Executing action: {Action}", actionName);

        var result = await next(); // Execute the action

        // AFTER the action
        if (result.Exception is not null && !result.ExceptionHandled)
        {
            _logger.LogError(result.Exception, "Action {Action} threw an exception", actionName);
        }
    }
}

// Register globally in Program.cs:
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiLoggingFilter>();
});
```

---

## 4.9 Rate Limiting (ASP.NET Core 8+)

Rate limiting protects your API from abuse and ensures fair resource allocation.

```csharp
// In Program.cs
builder.Services.AddRateLimiter(options =>
{
    // Fixed window: Allow max 100 requests per minute per IP
    options.AddFixedWindowLimiter("FixedWindow", limiterOptions =>
    {
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.PermitLimit = 100;
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 10;
    });

    // Sliding window: Smoother rate limiting
    options.AddSlidingWindowLimiter("SlidingWindow", limiterOptions =>
    {
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.PermitLimit = 100;
        limiterOptions.SegmentsPerWindow = 6;
    });

    // Return 429 Too Many Requests
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// In middleware pipeline:
app.UseRateLimiter();

// Apply to a controller:
[EnableRateLimiting("FixedWindow")]
[ApiController]
public class TransactionsController : ControllerBase { }
```

---

## 4.10 Health Checks

Health checks expose endpoints that monitoring systems (Kubernetes, Azure Monitor) use to determine if the app is healthy.

```csharp
// Install: Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore

// In Program.cs:
builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("DefaultConnection")!,
        name: "sql-server",
        tags: ["database", "sql"])
    .AddMongoDb(
        mongodbConnectionString: builder.Configuration.GetConnectionString("MongoDb")!,
        name: "mongodb",
        tags: ["database", "nosql"])
    .AddCheck("self", () => HealthCheckResult.Healthy("API is running"), tags: ["api"]);

// Expose health check endpoints:
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse // JSON response
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("api") // Only self check
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("database") // DB checks
});
```

---

## 4.11 Background Services (IHostedService)

Background services run long-running tasks in the background while the API is running.

### Example: Interest Calculation Background Service:
```csharp
public class InterestCalculationBackgroundService : BackgroundService
{
    private readonly ILogger<InterestCalculationBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public InterestCalculationBackgroundService(
        ILogger<InterestCalculationBackgroundService> logger,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Interest Calculation Service started.");

        // Loop until the application is shutting down
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Create a new DI scope for each iteration
                using var scope = _scopeFactory.CreateScope();
                var interestService = scope.ServiceProvider.GetRequiredService<IInterestService>();

                await interestService.CalculateDailyInterestAsync();

                _logger.LogInformation("Daily interest calculation completed at {Time}", DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during interest calculation");
            }

            // Wait 24 hours before next run
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}

// Register in Program.cs:
builder.Services.AddHostedService<InterestCalculationBackgroundService>();
```

---

## 4.12 Response Compression

```csharp
// In Program.cs:
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true; // Compress HTTPS responses too
    options.Providers.Add<BrotliCompressionProvider>(); // Best compression ratio
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Optimal;
});

// In middleware pipeline (MUST be before UseStaticFiles):
app.UseResponseCompression();
```

---

## 4.13 Complete Phase 4 Demo Project

Create `Phase4.Architecture` to demonstrate all these concepts together. Key file: `Program.cs`:

```csharp
using Microsoft.AspNetCore.RateLimiting;
using Phase4.Architecture.Middleware;
using Phase4.Architecture.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Services ─────────────────────────────────────────────────────────────
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiLoggingFilter>();
});

builder.Services.AddOpenApi();
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);

builder.Services.AddRateLimiter(o =>
{
    o.AddFixedWindowLimiter("Fixed", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 60;
    });
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddHostedService<SampleBackgroundService>();

// Options Pattern
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));

// ─── Build ─────────────────────────────────────────────────────────────────
var app = builder.Build();

// ─── Middleware Pipeline ───────────────────────────────────────────────────
// 1. Global exception handler (MUST be first to catch all downstream errors)
app.UseMiddleware<GlobalExceptionMiddleware>();

// 2. Request/Response logging
app.UseRequestLogging();

// 3. Swagger (Dev only)
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// 4. HTTPS Redirect
app.UseHttpsRedirection();

// 5. Response Compression
app.UseResponseCompression();

// 6. Rate Limiting
app.UseRateLimiter();

// 7. Routing
app.UseRouting();

// 8. Authentication (Phase 14 will add JWT here)
// app.UseAuthentication();

// 9. Authorization
app.UseAuthorization();

// 10. Map endpoints
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
```

---

## 4.14 Interview Questions (Phase 4)

**Beginner:**
1. What is middleware in ASP.NET Core?
2. What is Kestrel?
3. What is the Options Pattern used for?

**Intermediate:**
1. What is the correct order for `UseAuthentication()` and `UseAuthorization()` in the pipeline, and why?
2. Explain the difference between a Filter and Middleware. When would you use each?
3. What is the Captive Dependency problem? How do you avoid it?

**Senior/Architect:**
1. Design a global exception handling strategy for an enterprise banking API. What information should be logged vs. returned in the response?
2. How would you implement rate limiting differently for authenticated vs. anonymous users? (Answer: Use a policy with a key resolver based on `context.User.Identity.Name` or IP.)
3. How does the Kestrel I/O model work internally, and why is it more scalable than IIS for high-concurrency scenarios?

---

> Phase 4 Complete. Continue to Phase 5.
