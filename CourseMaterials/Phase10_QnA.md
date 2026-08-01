# Phase 10: Design Patterns — Q&A Practice

> **Focus:** Patterns in .NET Core API context — Singleton, Factory, Strategy, Repository, Decorator, Observer.

---

## Q1: Singleton Pattern in .NET Core

**Question:** You need a thread-safe in-memory cache. How does DI replace the traditional Singleton pattern?

**Answer:**

```csharp
// ❌ Traditional Singleton (don't do this in .NET Core)
public class AppCache
{
    private static AppCache? _instance;
    private static readonly object _lock = new();
    private readonly ConcurrentDictionary<string, object> _cache = new();

    private AppCache() { }

    public static AppCache Instance
    {
        get { lock (_lock) { return _instance ??= new AppCache(); } }
    }
}

// ✅ .NET Core way — DI handles Singleton for you
services.AddSingleton<IAppCache, AppCache>();

public class AppCache : IAppCache
{
    private readonly ConcurrentDictionary<string, object> _cache = new();
    public void Set(string key, object value) => _cache[key] = value;
    public T? Get<T>(string key) => _cache.TryGetValue(key, out var v) ? (T)v : default;
}
```

```text
DI REPLACES SINGLETON PATTERN:
┌──────────────────────────────────────────────────────┐
│ Traditional Singleton:                               │
│   → Static instance, lock, private constructor      │
│   → Hard to test (global state)                     │
│   → Hard to swap implementation                    │
│                                                      │
│ DI Singleton:                                        │
│   → services.AddSingleton<ICache, Cache>()           │
│   → Easy to test (mock ICache)                      │
│   → Easy to swap (change registration)              │
│   → Thread-safe creation by default                 │
│                                                      │
│ RULE: In .NET Core, use DI instead of               │
│       implementing the Singleton pattern manually    │
└──────────────────────────────────────────────────────┘
```

---

## Q2: Factory Pattern

**Question:** You need to create different notification senders based on the notification type (Email, SMS, Push). How?

**Answer:**

```csharp
public interface INotificationSender
{
    Task SendAsync(string recipient, string message);
}

public class EmailSender : INotificationSender { ... }
public class SmsSender : INotificationSender { ... }
public class PushNotificationSender : INotificationSender { ... }

// Factory
public interface INotificationFactory
{
    INotificationSender Create(NotificationType type);
}

public class NotificationFactory : INotificationFactory
{
    private readonly IServiceProvider _provider;

    public NotificationFactory(IServiceProvider provider) { _provider = provider; }

    public INotificationSender Create(NotificationType type) => type switch
    {
        NotificationType.Email => _provider.GetRequiredService<EmailSender>(),
        NotificationType.Sms => _provider.GetRequiredService<SmsSender>(),
        NotificationType.Push => _provider.GetRequiredService<PushNotificationSender>(),
        _ => throw new ArgumentException($"Unknown type: {type}")
    };
}

// Registration
services.AddTransient<EmailSender>();
services.AddTransient<SmsSender>();
services.AddTransient<PushNotificationSender>();
services.AddSingleton<INotificationFactory, NotificationFactory>();
```

```text
FACTORY PATTERN:
┌──────────────────────────────────────────────────────┐
│ Client: "I need a notification sender"               │
│    ↓                                                 │
│ Factory: "What type? Email? SMS? Push?"              │
│    ↓                                                 │
│ Returns correct implementation                       │
│                                                      │
│ Client doesn't know which concrete class is created! │
│ Adding new type = new class + update factory         │
│ (Even better: use DI keyed services in .NET 8+)     │
└──────────────────────────────────────────────────────┘
```

---

## Q3: Strategy Pattern

**Question:** Different interest calculation strategies for different account types. How to implement cleanly?

**Answer:**

```csharp
public interface IInterestCalculator
{
    string AccountType { get; }
    decimal Calculate(decimal balance, int months);
}

public class SavingsInterest : IInterestCalculator
{
    public string AccountType => "Savings";
    public decimal Calculate(decimal balance, int months)
        => balance * 0.04m * months / 12; // 4% annual
}

public class FixedDepositInterest : IInterestCalculator
{
    public string AccountType => "FD";
    public decimal Calculate(decimal balance, int months)
        => balance * 0.07m * months / 12; // 7% annual
}

// Service uses strategy via DI
public class InterestService
{
    private readonly Dictionary<string, IInterestCalculator> _calculators;

    public InterestService(IEnumerable<IInterestCalculator> calculators)
    {
        _calculators = calculators.ToDictionary(c => c.AccountType);
    }

    public decimal CalculateInterest(string accountType, decimal balance, int months)
    {
        if (!_calculators.TryGetValue(accountType, out var calculator))
            throw new NotFoundException($"No calculator for {accountType}");
        return calculator.Calculate(balance, months);
    }
}

// Registration — adding new strategy = new class + register
services.AddSingleton<IInterestCalculator, SavingsInterest>();
services.AddSingleton<IInterestCalculator, FixedDepositInterest>();
services.AddSingleton<InterestService>();
```

```text
STRATEGY PATTERN:
┌──────────────────────────────────────────────────────┐
│ Problem: Different algorithms for different cases    │
│ Solution: Each algorithm in its own class            │
│                                                      │
│ InterestService                                      │
│   ├─ SavingsInterest (4%)                           │
│   ├─ FixedDepositInterest (7%)                      │
│   └─ RecurringDepositInterest (6.5%)  ← New!        │
│                                                      │
│ Adding new strategy:                                 │
│   1. Create class implementing IInterestCalculator  │
│   2. Register in DI                                 │
│   3. Done! No existing code modified (OCP!)         │
└──────────────────────────────────────────────────────┘
```

---

## Q4: Decorator Pattern

**Question:** You want to add caching to your repository WITHOUT modifying the repository code. How?

**Answer:**

```csharp
// Original repository
public class CustomerRepository : ICustomerRepository
{
    public async Task<Customer?> GetByIdAsync(int id)
        => await _context.Customers.FindAsync(id);
}

// Decorator — adds caching on top
public class CachedCustomerRepository : ICustomerRepository
{
    private readonly ICustomerRepository _inner;
    private readonly IMemoryCache _cache;

    public CachedCustomerRepository(ICustomerRepository inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<Customer?> GetByIdAsync(int id)
    {
        var key = $"customer_{id}";
        if (_cache.TryGetValue(key, out Customer? cached))
            return cached;

        var customer = await _inner.GetByIdAsync(id); // Call original
        if (customer != null)
            _cache.Set(key, customer, TimeSpan.FromMinutes(5));
        return customer;
    }
}

// Registration — wrap original with decorator
services.AddScoped<CustomerRepository>();
services.AddScoped<ICustomerRepository>(sp =>
    new CachedCustomerRepository(
        sp.GetRequiredService<CustomerRepository>(),
        sp.GetRequiredService<IMemoryCache>()));
```

```text
DECORATOR PATTERN:
┌──────────────────────────────────────────────────────┐
│ Service → ICustomerRepository                        │
│               ↓                                      │
│   CachedCustomerRepository (Decorator)               │
│     - Check cache → found? Return cached             │
│     - Not found? ↓                                   │
│   CustomerRepository (Original)                      │
│     - Query database → return entity                 │
│                                                      │
│ Key benefit: CustomerRepository doesn't know         │
│ about caching. Caching is a separate concern.        │
│ Can stack decorators: Cache → Logging → Retry → DB   │
└──────────────────────────────────────────────────────┘
```

---

## Q5: Mediator Pattern (MediatR)

**Question:** How does MediatR implement the Mediator pattern?

**Answer:**

```csharp
// Without MediatR: Controller depends on N services
public class AccountController
{
    private readonly IAccountService _accountService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly IValidationService _validationService;
    // Constructor explosion!
}

// With MediatR: Controller depends on ONE thing
public class AccountController
{
    private readonly IMediator _mediator;

    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer(TransferCommand command)
    {
        var result = await _mediator.Send(command); // That's it!
        return Ok(result);
    }
}
```

```text
MEDIATOR PATTERN:
┌──────────────────────────────────────────────────────┐
│ WITHOUT MEDIATOR:                                    │
│ Controller → AccountService                          │
│            → NotificationService                     │
│            → AuditService                            │
│            → ValidationService                       │
│ (Tight coupling, constructor overload)               │
│                                                      │
│ WITH MEDIATOR:                                       │
│ Controller → IMediator → TransferCommandHandler      │
│                       → (Pipeline Behaviors)         │
│                       → ValidationBehavior           │
│                       → LoggingBehavior              │
│ (Loose coupling, clean controller)                   │
└──────────────────────────────────────────────────────┘
```

---

## Q6: Repository vs Service — What Goes Where?

**Question:** Which layer should contain each piece of logic?

| Logic | Repository or Service? |
|-------|----------------------|
| `_context.Customers.FindAsync(id)` | ? |
| Check if customer has sufficient balance | ? |
| Calculate transfer fee | ? |
| `_context.SaveChangesAsync()` | ? |
| Send notification after transfer | ? |

**Answer:**

| Logic | Layer | Why |
|-------|-------|-----|
| FindAsync(id) | **Repository** | Pure data access |
| Check balance | **Service** | Business rule |
| Calculate fee | **Service** | Business logic |
| SaveChangesAsync | **Service** (via UoW) | Transaction boundary |
| Send notification | **Service** | Orchestration |

```text
LAYER BOUNDARIES:
┌──────────────────────────────────────────────────────┐
│ REPOSITORY: "I know HOW to talk to the database"     │
│   → CRUD operations only                            │
│   → No business decisions                           │
│   → Returns entities                                │
│                                                      │
│ SERVICE: "I know the BUSINESS RULES"                 │
│   → Orchestrates repositories                       │
│   → Makes decisions (sufficient balance? limit ok?)  │
│   → Manages transactions                            │
│   → Calls external services (email, payment)         │
│   → Maps entities ↔ DTOs                            │
└──────────────────────────────────────────────────────┘
```
