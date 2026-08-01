# Phase 15: Performance Optimization — Q&A Practice

> **Focus:** Distributed Caching (Redis), IHttpClientFactory, Response Compression, Async performance, Rate Limiting.

---

## Q1: IHttpClientFactory vs Direct HttpClient Instantiation

**Question:** What is wrong with instantiating `new HttpClient()` inside a controller or service method?

**Answer:**

```csharp
// ❌ BAD — Socket Exhaustion!
public async Task<string> GetExternalData()
{
    using var client = new HttpClient(); // Creates a new socket on EVERY request!
    return await client.GetStringAsync("https://api.partner.com/data");
}
```

```text
SOCKET EXHAUSTION ISSUE:
Even after disposing HttpClient, the underlying OS TCP socket stays in TIME_WAIT state for 240 seconds.
Under high load (1000 req/sec), available sockets run out → System.Net.Sockets.SocketException: Address already in use.

✅ SOLUTION: Use IHttpClientFactory
// Program.cs
builder.Services.AddHttpClient("PartnerApi", client =>
{
    client.BaseAddress = new Uri("https://api.partner.com/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

// Service
public class PartnerService
{
    private readonly IHttpClientFactory _factory;
    public PartnerService(IHttpClientFactory factory) => _factory = factory;

    public async Task<string> GetDataAsync()
    {
        var client = _factory.CreateClient("PartnerApi"); // Manages socket pool efficiently!
        return await client.GetStringAsync("data");
    }
}
```

---

## Q2: Distributed Caching with Redis

**Question:** Implement Cache-Aside Pattern with `IDistributedCache` for an expensive database call.

**Answer:**

```csharp
public async Task<CustomerDto?> GetCustomerAsync(int id)
{
    string cacheKey = $"customer:{id}";

    // 1. Try get from Redis cache
    var cachedData = await _cache.GetStringAsync(cacheKey);
    if (!string.IsNullOrEmpty(cachedData))
    {
        return JsonSerializer.Deserialize<CustomerDto>(cachedData);
    }

    // 2. Cache miss — Query DB
    var customer = await _dbRepository.GetByIdAsync(id);
    if (customer == null) return null;

    var dto = _mapper.Map<CustomerDto>(customer);

    // 3. Store in Redis with Sliding Expiration
    var options = new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1),
        SlidingExpiration = TimeSpan.FromMinutes(10)
    };
    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(dto), options);

    return dto;
}
```

---

## Q3: Response Compression

**Question:** How do you enable Gzip/Brotli response compression in ASP.NET Core API?

**Answer:**

```csharp
// Program.cs
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true; // Compression over HTTPS
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Fastest;
});

var app = builder.Build();

app.UseResponseCompression(); // Must be placed before static files/routing
```
