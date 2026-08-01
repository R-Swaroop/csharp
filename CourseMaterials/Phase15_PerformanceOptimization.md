# Mastering ASP.NET Core Web API
## PHASE 15 – Performance Optimization: Building High-Throughput Banking APIs

> **Principal Architect's Note:** A banking API that handles 1,000 requests/second today may need to handle 50,000/second next year. Performance is engineered, not hoped for. This phase covers every layer: from HTTP caching to database query optimization to horizontal scaling. These are the exact techniques used by real banking applications.

---

## 15.1 The Performance Measurement Mindset

> "Premature optimization is the root of all evil." – Donald Knuth
> "But never optimize blindly – measure first."

### Baseline First:
```text
PERFORMANCE INVESTIGATION PROCESS:

1. Establish baseline (current p50, p95, p99 latency, throughput)
2. Identify the bottleneck (CPU? Memory? DB? Network?)
3. Form a hypothesis ("I think query X is slow")
4. Implement the fix
5. Measure again
6. Compare results
7. Document findings

Tools:
  - k6, Apache JMeter, Bombardier → Load testing
  - dotnet-trace, dotnet-counters → CPU and memory profiling
  - SQL Server Profiler / Query Store → Database bottlenecks
  - Application Insights, Datadog → Production monitoring
```

---

## 15.2 Asynchronous Programming

Blocking threads kills scalability. ASP.NET Core can handle thousands of concurrent requests with thread pool threads—but only if none of them are blocked.

```csharp
// ❌ BAD: Blocking synchronous call wastes a thread during I/O
[HttpGet("accounts/{id}")]
public IActionResult GetAccount(int id)
{
    var account = _dbContext.Accounts.Find(id);  // BLOCKS a thread during DB query!
    return Ok(account);
}

// ✅ GOOD: Async releases the thread during I/O – handles more concurrent requests
[HttpGet("accounts/{id}")]
public async Task<IActionResult> GetAccount(int id, CancellationToken ct)
{
    var account = await _dbContext.Accounts.FindAsync(id, ct);  // Thread released!
    return Ok(account);
}

// ─── CANCELLATION TOKENS – CRITICAL FOR BANKING ───────────────────────────
// When a client disconnects mid-request, cancel the DB query immediately.
// Without this, the query keeps running even though no one needs the result.

[HttpGet("transactions")]
public async Task<IActionResult> GetTransactions(
    [FromQuery] string accountNumber,
    CancellationToken ct)  // ASP.NET Core binds this automatically to request cancellation
{
    try
    {
        var transactions = await _dbContext.Transactions
            .Where(t => t.Account.AccountNumber == accountNumber)
            .ToListAsync(ct);  // Pass ct to cancel if client disconnects

        return Ok(transactions);
    }
    catch (OperationCanceledException)
    {
        // Client disconnected – this is normal, not an error
        return StatusCode(499, "Client closed request.");
    }
}

// ─── PARALLEL EXECUTION – Run independent tasks concurrently ──────────────
public async Task<CustomerDashboard> GetDashboardAsync(int customerId, CancellationToken ct)
{
    // ❌ SLOW: Sequential – total time = 50ms + 80ms + 60ms = 190ms
    var accounts     = await _accountRepo.GetByCustomerIdAsync(customerId, ct);
    var loans        = await _loanRepo.GetByCustomerIdAsync(customerId, ct);
    var notifications = await _notificationRepo.GetUnreadAsync(customerId, ct);

    // ✅ FAST: Parallel – total time ≈ max(50ms, 80ms, 60ms) = 80ms
    var accountsTask      = _accountRepo.GetByCustomerIdAsync(customerId, ct);
    var loansTask         = _loanRepo.GetByCustomerIdAsync(customerId, ct);
    var notificationsTask = _notificationRepo.GetUnreadAsync(customerId, ct);

    await Task.WhenAll(accountsTask, loansTask, notificationsTask);

    return new CustomerDashboard(
        Accounts:      accountsTask.Result,
        Loans:         loansTask.Result,
        Notifications: notificationsTask.Result);
}
```

---

## 15.3 Response Caching

### HTTP Cache Headers:
```csharp
// Cache-Control header tells browsers and CDNs how to cache responses.

// Static data that almost never changes (currency list)
[HttpGet("currencies")]
[ResponseCache(Duration = 86400, VaryByHeader = "Accept-Language")]  // 24 hours
public async Task<IActionResult> GetCurrencies()
{
    var currencies = await _currencyService.GetAllAsync();
    return Ok(currencies);
}

// Data that changes infrequently (interest rates – updated daily)
[HttpGet("interest-rates")]
[ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]  // 1 hour
public async Task<IActionResult> GetInterestRates()
{
    var rates = await _rateService.GetCurrentRatesAsync();
    return Ok(rates);
}

// Personal data – NEVER cache publicly (must be user-specific)
[HttpGet("accounts/{number}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize]
public async Task<IActionResult> GetAccount([FromRoute] string number, CancellationToken ct)
{
    var result = await _mediator.Send(new GetAccountQuery(number), ct);
    return result.IsSuccess ? Ok(result.Value) : NotFound();
}
```

### Output Caching (ASP.NET Core 7+):
```csharp
// Program.cs:
builder.Services.AddOutputCache(options =>
{
    // Default policy: cache for 60 seconds
    options.AddBasePolicy(builder => builder.Expire(TimeSpan.FromSeconds(60)));

    // Named policy for interest rates
    options.AddPolicy("InterestRates", builder =>
        builder.Expire(TimeSpan.FromHours(1))
               .Tag("interest-rates"));
});

app.UseOutputCache();

// On endpoint:
[HttpGet("interest-rates")]
[OutputCache(PolicyName = "InterestRates")]
public async Task<IActionResult> GetInterestRates() { /* ... */ }

// Invalidate cache when rates change (e.g., after admin update):
public class UpdateInterestRateCommandHandler : IRequestHandler<UpdateInterestRateCommand, Result>
{
    private readonly IOutputCacheStore _cacheStore;

    public UpdateInterestRateCommandHandler(IOutputCacheStore cacheStore) => _cacheStore = cacheStore;

    public async Task<Result> Handle(UpdateInterestRateCommand request, CancellationToken ct)
    {
        // Update the rates in DB...

        // Invalidate the cache tag so new data is served
        await _cacheStore.EvictByTagAsync("interest-rates", ct);

        return Result.Success();
    }
}
```

---

## 15.4 In-Memory Caching with IMemoryCache

```csharp
using Microsoft.Extensions.Caching.Memory;

// Registration: builder.Services.AddMemoryCache();

public class InterestRateCacheService : IInterestRateCacheService
{
    private readonly IMemoryCache _cache;
    private readonly IInterestRateRepository _repository;
    private readonly ILogger<InterestRateCacheService> _logger;

    private const string CacheKey = "interest_rates";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    public InterestRateCacheService(
        IMemoryCache cache,
        IInterestRateRepository repository,
        ILogger<InterestRateCacheService> logger)
    {
        _cache      = cache;
        _repository = repository;
        _logger     = logger;
    }

    public async Task<Dictionary<string, decimal>> GetRatesAsync(CancellationToken ct = default)
    {
        // Cache-Aside Pattern: Check cache → if miss, load from DB → store in cache
        if (_cache.TryGetValue(CacheKey, out Dictionary<string, decimal>? rates) && rates is not null)
        {
            _logger.LogDebug("Interest rates served from cache.");
            return rates;
        }

        _logger.LogInformation("Cache miss for interest rates. Loading from database.");
        rates = await _repository.GetCurrentRatesAsync(ct);

        // Cache with absolute expiry AND sliding expiry
        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(CacheDuration)
            .SetSlidingExpiration(TimeSpan.FromMinutes(10))  // Reset timer on each access
            .SetPriority(CacheItemPriority.High)
            .RegisterPostEvictionCallback((key, value, reason, state) =>
            {
                _logger.LogInformation("Cache evicted: Key={Key}, Reason={Reason}", key, reason);
            });

        _cache.Set(CacheKey, rates, cacheOptions);
        return rates;
    }

    public void InvalidateRates()
    {
        _cache.Remove(CacheKey);
        _logger.LogInformation("Interest rates cache invalidated.");
    }
}
```

---

## 15.5 Distributed Caching with Redis

For multi-instance deployments (multiple API servers), in-memory caches are NOT shared. Redis is a distributed, shared cache.

```powershell
dotnet add package StackExchange.Redis
dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
```

```csharp
// Program.cs
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration         = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName          = "Banking_";
    options.ConfigurationOptions  = new StackExchange.Redis.ConfigurationOptions
    {
        ConnectTimeout    = 5000,
        SyncTimeout       = 5000,
        AbortOnConnectFail = false  // Don't crash if Redis is temporarily unavailable
    };
});

// Implementation:
public class RedisCustomerCacheService : ICustomerCacheService
{
    private readonly IDistributedCache _cache;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public RedisCustomerCacheService(IDistributedCache cache) => _cache = cache;

    public async Task<CustomerDto?> GetAsync(string customerNumber, CancellationToken ct = default)
    {
        var cacheKey = $"customer:{customerNumber}";
        var json     = await _cache.GetStringAsync(cacheKey, ct);

        return json is null ? null : JsonSerializer.Deserialize<CustomerDto>(json, JsonOptions);
    }

    public async Task SetAsync(string customerNumber, CustomerDto dto, CancellationToken ct = default)
    {
        var cacheKey = $"customer:{customerNumber}";
        var json     = JsonSerializer.Serialize(dto);

        await _cache.SetStringAsync(cacheKey, json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
            SlidingExpiration               = TimeSpan.FromMinutes(5)
        }, ct);
    }

    public async Task RemoveAsync(string customerNumber, CancellationToken ct = default)
    {
        await _cache.RemoveAsync($"customer:{customerNumber}", ct);
    }
}
```

---

## 15.6 Database Query Performance

### Connection Resiliency:
```csharp
// EF Core with SQL Server retry-on-failure (essential for cloud deployments)
builder.Services.AddDbContext<BankingDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount:    5,
                maxRetryDelay:    TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);

            sqlOptions.CommandTimeout(30);  // 30 second query timeout
        })
    .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())  // Never in production!
    .LogTo(Console.WriteLine, LogLevel.Warning));

// DbContext Pooling (reuse DbContext instances – 30-50% faster startup)
builder.Services.AddDbContextPool<BankingDbContext>(options =>
    options.UseSqlServer(connectionString), poolSize: 128);
```

### Compiled Queries (for hot paths):
```csharp
// Compiled queries pre-compile the LINQ → SQL translation.
// Use for frequently executed queries on hot paths.

public class AccountRepository : IAccountRepository
{
    // Static compiled query – created once at startup
    private static readonly Func<BankingDbContext, string, Task<Account?>> GetByNumberQuery =
        EF.CompileAsyncQuery((BankingDbContext ctx, string number) =>
            ctx.Accounts
               .AsNoTracking()
               .FirstOrDefault(a => a.AccountNumber == number));

    private readonly BankingDbContext _context;

    public AccountRepository(BankingDbContext context) => _context = context;

    public async Task<Account?> GetByAccountNumberAsync(string number, CancellationToken ct = default)
    {
        // Uses the pre-compiled query – no re-translation overhead
        return await GetByNumberQuery(_context, number);
    }
}
```

### Projection and Pagination (avoid N+1 and over-fetching):
```csharp
// ─── PROJECTION: Select only needed columns ────────────────────────────────
public async Task<IEnumerable<CustomerSummaryDto>> GetCustomerSummariesAsync(CancellationToken ct)
{
    return await _context.Customers
        .AsNoTracking()
        .Where(c => c.IsActive)
        .Select(c => new CustomerSummaryDto(
            c.Id,
            c.CustomerNumber,
            c.FirstName + " " + c.LastName,
            c.Email,
            c.Accounts.Count(a => a.IsActive),
            c.Accounts.Where(a => a.IsActive).Sum(a => a.Balance)))
        .OrderBy(c => c.CustomerNumber)
        .ToListAsync(ct);
    // The projection is sent to SQL Server as a query – no C# processing of all columns
}

// ─── KEYSET PAGINATION (better than Skip/Take for large datasets) ──────────
// OFFSET/FETCH (Skip/Take) gets slow on large tables because SQL must scan
// all rows before the requested page.
// KEYSET pagination uses the last seen ID to start from.

[HttpGet("transactions")]
public async Task<IActionResult> GetTransactions(
    [FromQuery] string accountNumber,
    [FromQuery] int? lastId = null,
    [FromQuery] int pageSize = 50,
    CancellationToken ct = default)
{
    var query = _context.Transactions
        .AsNoTracking()
        .Where(t => t.Account.AccountNumber == accountNumber);

    if (lastId.HasValue)
        query = query.Where(t => t.Id < lastId.Value);  // Start after last seen ID

    var transactions = await query
        .OrderByDescending(t => t.Id)
        .Take(pageSize)
        .Select(t => new TransactionDto(
            t.Id,
            t.TransactionReference,
            t.TransactionDate,
            t.Amount,
            t.BalanceAfterTransaction))
        .ToListAsync(ct);

    var nextLastId = transactions.Any() ? transactions.Last().Id : (int?)null;

    return Ok(new
    {
        Items      = transactions,
        NextCursor = nextLastId,
        HasMore    = transactions.Count == pageSize
    });
}
```

---

## 15.7 Rate Limiting

```csharp
// ASP.NET Core 7+ built-in Rate Limiting
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Fixed window: 100 requests per minute per IP address
    options.AddFixedWindowLimiter("fixed-per-ip", config =>
    {
        config.PermitLimit         = 100;
        config.Window              = TimeSpan.FromMinutes(1);
        config.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        config.QueueLimit          = 10;
    });

    // Sliding window: smoother, prevents burst
    options.AddSlidingWindowLimiter("sliding-auth", config =>
    {
        config.PermitLimit         = 5;
        config.Window              = TimeSpan.FromMinutes(1);
        config.SegmentsPerWindow   = 6;  // 6 x 10-second segments
    });

    // Token bucket: allows short bursts
    options.AddTokenBucketLimiter("token-bucket", config =>
    {
        config.TokenLimit          = 100;
        config.ReplenishmentPeriod = TimeSpan.FromSeconds(1);
        config.TokensPerPeriod     = 10;
        config.AutoReplenishment   = true;
    });

    // Concurrency limiter: max 10 concurrent requests
    options.AddConcurrencyLimiter("concurrency", config =>
    {
        config.PermitLimit = 10;
        config.QueueLimit  = 5;
    });

    // Per-user rate limiting (after authentication)
    options.AddPolicy("per-user", context =>
    {
        var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: userId ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1000,
                Window      = TimeSpan.FromHours(1)
            });
    });

    // Custom rejection response
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            Error      = "Too many requests. Please slow down.",
            RetryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                         ? retryAfter.TotalSeconds
                         : 60
        }, ct);
    };
});

app.UseRateLimiter();

// Apply to specific endpoints:
[HttpPost("{accountNumber}/transfer")]
[EnableRateLimiting("per-user")]  // User-level rate limit on transfers
[Authorize]
public async Task<IActionResult> Transfer(/* ... */)
```

---

## 15.8 Response Compression

```csharp
// Compress large JSON responses (API responses can be large)
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;  // Safe for APIs where you control both ends
    options.Providers.Add<BrotliCompressionProvider>();   // Best compression ratio
    options.Providers.Add<GzipCompressionProvider>();     // Widely supported
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        new[] { "application/json" });
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    options.Level = System.IO.Compression.CompressionLevel.Fastest);

app.UseResponseCompression();  // Must be before static files and routing
```

---

## 15.9 Span<T> and Memory-Efficient String Processing

```csharp
// For high-frequency parsing operations (transaction reference parsing, account number validation):

public static class AccountNumberParser
{
    // ❌ BAD: Creates string allocations
    public static bool IsValid(string accountNumber)
    {
        var parts = accountNumber.Split('-');
        return parts.Length == 2 && parts[0] == "ACC" && int.TryParse(parts[1], out _);
    }

    // ✅ GOOD: Zero allocation with ReadOnlySpan<char>
    public static bool IsValidFast(ReadOnlySpan<char> accountNumber)
    {
        var dashIndex = accountNumber.IndexOf('-');
        if (dashIndex != 3) return false;

        var prefix = accountNumber[..dashIndex];         // "ACC" – no allocation
        var number = accountNumber[(dashIndex + 1)..];   // "000001" – no allocation

        return prefix.SequenceEqual("ACC") && long.TryParse(number, out _);
    }
}

// Usage in a hot path (validating thousands of account numbers per second):
public bool ValidateAccountNumber(string accountNumber)
    => AccountNumberParser.IsValidFast(accountNumber.AsSpan());
```

---

## 15.10 Minimal APIs for High-Performance Endpoints

For ultra-performance endpoints (health checks, simple lookups) – Minimal APIs skip MVC overhead.

```csharp
// In Program.cs – register a high-performance ping/health endpoint
app.MapGet("/ping", () => "pong")
   .AllowAnonymous()
   .WithTags("Health");

// High-performance balance check endpoint (skip MVC, skip model binding overhead)
app.MapGet("/api/v1/accounts/{accountNumber}/balance",
    async (string accountNumber,
           IApplicationDbContext dbContext,
           CancellationToken ct) =>
{
    var balance = await dbContext.Accounts
        .AsNoTracking()
        .Where(a => a.AccountNumber == accountNumber && a.IsActive)
        .Select(a => a.Balance.Amount)
        .FirstOrDefaultAsync(ct);

    return balance == default
        ? Results.NotFound(new { Error = "Account not found." })
        : Results.Ok(new { AccountNumber = accountNumber, Balance = balance });
})
.RequireAuthorization()
.WithName("GetAccountBalance")
.Produces<BalanceResponse>()
.Produces(404);
```

---

## 15.11 Performance Metrics with Health Checks

```csharp
// Program.cs
builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("DefaultConnection")!,
        name: "sql-server",
        failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy,
        tags: new[] { "database", "critical" })
    .AddRedis(
        builder.Configuration.GetConnectionString("Redis")!,
        name: "redis",
        tags: new[] { "cache" })
    .AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: new[] { "messaging" });

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse  // Requires AspNetCore.HealthChecks.UI.Client
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false  // Liveness: just check the app is running (no dependencies)
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("critical")  // Readiness: check critical deps
});
```

---

## 15.12 Performance Optimization Summary

```text
LAYER-BY-LAYER OPTIMIZATION CHECKLIST:

HTTP LAYER:
✅ Enable response compression (Brotli/Gzip)
✅ Use HTTP/2 (multiplexing, header compression)
✅ Set appropriate Cache-Control headers on static data
✅ Implement output caching for semi-static data
✅ Use rate limiting to protect from abuse

ASP.NET CORE LAYER:
✅ Use async/await everywhere (no blocking calls)
✅ Pass CancellationToken to all I/O operations
✅ Use Minimal APIs for simple, high-frequency endpoints
✅ Reduce middleware pipeline for hot paths

APPLICATION LAYER:
✅ Run independent operations in parallel (Task.WhenAll)
✅ Use distributed caching (Redis) for shared cached data
✅ Implement circuit breaker for external service calls

DATABASE LAYER:
✅ Use AsNoTracking() for all read-only queries
✅ Project to DTOs in the query (never load more than needed)
✅ Use compiled queries for hot paths
✅ Implement proper indexing strategy
✅ Use keyset pagination for large datasets
✅ Enable connection pooling and retry logic
✅ Use DbContextPool instead of new DbContext per request
```

---

## 15.13 Interview Questions (Phase 15)

**Beginner:**
1. What is the difference between `IMemoryCache` and `IDistributedCache`?
2. What does `AsNoTracking()` do in EF Core and why does it improve performance?
3. What is response compression and why is it useful for APIs?

**Intermediate:**
1. Explain the Cache-Aside pattern. How do you handle cache invalidation?
2. What is a compiled query in EF Core? When should you use one?
3. What are the four rate limiting algorithms in ASP.NET Core? What are their trade-offs?

**Senior/Architect:**
1. Your banking API experiences "thundering herd" – when the cache expires, 10,000 concurrent requests hit the database simultaneously. How do you solve this? (Cache Stampede / Mutex Lock / Probabilistic Early Expiry)
2. Explain keyset pagination. Why is it better than offset pagination for 100M-row transaction tables?
3. Design a caching strategy for a banking API that has: customer data (changes rarely), account balance (changes on every transaction), interest rates (changes daily).

---

> Phase 15 Complete. Continue to Phase 16.
