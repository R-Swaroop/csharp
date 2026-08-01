# Mastering ASP.NET Core Web API
## PHASE 10 – Design Patterns: Proven Solutions to Recurring Problems

> **Principal Architect's Note:** Design patterns are not about memorizing 23 GoF patterns. They are about recognizing recurring problem shapes and applying proven solutions. The best architects recognize which pattern fits a problem and know when NOT to use a pattern. This phase covers the most important patterns for enterprise .NET development, with banking examples.

---

## 10.1 What Are Design Patterns?

Design patterns are reusable solutions to commonly occurring problems in software design. They were catalogued by the "Gang of Four" (GoF) in 1994: Creational, Structural, and Behavioral.

```text
┌──────────────────────────────────────────────────────────────────────┐
│                    DESIGN PATTERN CATEGORIES                          │
├──────────────────────┬───────────────────────────────────────────────┤
│ CREATIONAL           │ HOW OBJECTS ARE CREATED                        │
│                      │ Singleton, Factory, Abstract Factory,          │
│                      │ Builder, Prototype                             │
├──────────────────────┼───────────────────────────────────────────────┤
│ STRUCTURAL           │ HOW OBJECTS ARE COMPOSED                       │
│                      │ Adapter, Decorator, Facade, Proxy,             │
│                      │ Composite, Bridge, Flyweight                   │
├──────────────────────┼───────────────────────────────────────────────┤
│ BEHAVIORAL           │ HOW OBJECTS COMMUNICATE                        │
│                      │ Strategy, Observer, Mediator, Command,         │
│                      │ Chain of Responsibility, State, Template Method│
└──────────────────────┴───────────────────────────────────────────────┘
```

---

## 10.2 CREATIONAL PATTERNS

### 10.2.1 Singleton Pattern

**Problem:** You need exactly one instance of a class shared across the entire application lifetime (configuration, connection pool, cache).

**Banking Example:** A rate limiter that tracks API call counts across all requests must be shared globally.

```csharp
// ─── THREAD-SAFE SINGLETON (C# Modern Approach) ────────────────────────────

// Option A: Using static constructor (inherently thread-safe in C#)
public sealed class InterestRateCache
{
    // sealed prevents inheritance (Singleton should not be inherited)
    // static readonly field – CLR guarantees single initialization
    private static readonly InterestRateCache _instance = new InterestRateCache();

    // Dictionary of account type → interest rate
    private readonly Dictionary<string, decimal> _rates;
    private DateTime _lastUpdated;

    // Private constructor prevents external instantiation
    private InterestRateCache()
    {
        _rates = new Dictionary<string, decimal>
        {
            { "Savings",       3.50m },
            { "Current",       0.00m },
            { "FixedDeposit",  6.50m }
        };
        _lastUpdated = DateTime.UtcNow;
    }

    // Global access point
    public static InterestRateCache Instance => _instance;

    public decimal GetRate(string accountType)
    {
        if (_rates.TryGetValue(accountType, out var rate))
            return rate;
        throw new ArgumentException($"Unknown account type: {accountType}");
    }

    public void UpdateRates(Dictionary<string, decimal> newRates)
    {
        // Thread-safe update
        lock (_rates)
        {
            foreach (var kv in newRates)
                _rates[kv.Key] = kv.Value;
            _lastUpdated = DateTime.UtcNow;
        }
    }
}

// ─── SINGLETON VIA ASP.NET CORE DI (PREFERRED FOR WEB APPS) ──────────────
// In modern ASP.NET Core, use DI Singleton instead of static Singleton.
// This is testable, respects DI, and is still one instance per application.

public interface IInterestRateService
{
    decimal GetCurrentRate(string accountType);
}

public class InterestRateService : IInterestRateService
{
    private readonly Dictionary<string, decimal> _rates;

    public InterestRateService()
    {
        _rates = new Dictionary<string, decimal>
        {
            { "Savings",      3.50m },
            { "Current",      0.00m },
            { "FixedDeposit", 6.50m }
        };
    }

    public decimal GetCurrentRate(string accountType)
        => _rates.GetValueOrDefault(accountType, 0m);
}

// In Program.cs:
builder.Services.AddSingleton<IInterestRateService, InterestRateService>();
// ONE instance for all requests! Thread-safe since dictionary is only read.

// ─── WHEN NOT TO USE SINGLETON ────────────────────────────────────────────
// ❌ Never: Services with mutable shared state without synchronization
// ❌ Never: Services that use Scoped dependencies (Captive Dependency)
// ❌ Never: DbContext (EF Core is NOT thread-safe)
```

---

### 10.2.2 Factory Pattern

**Problem:** Object creation logic is complex or you need to decouple object creation from usage.

**Banking Example:** Creating different types of account objects based on the account type requested.

```csharp
// ─── SIMPLE FACTORY ────────────────────────────────────────────────────────

public interface IAccount
{
    string AccountType { get; }
    decimal MinimumBalance { get; }
    decimal InterestRate { get; }
    bool CanWithdraw(decimal amount);
}

public class SavingsAccount : IAccount
{
    public string AccountType => "Savings";
    public decimal MinimumBalance => 500m;
    public decimal InterestRate => 3.5m;
    public bool CanWithdraw(decimal amount) => Balance - amount >= MinimumBalance;
    public decimal Balance { get; set; }
}

public class CurrentAccount : IAccount
{
    public string AccountType => "Current";
    public decimal MinimumBalance => 0m;
    public decimal InterestRate => 0m;
    public bool CanWithdraw(decimal amount) => true; // Overdraft allowed
    public decimal Balance { get; set; }
}

public class FixedDepositAccount : IAccount
{
    public string AccountType => "FixedDeposit";
    public decimal MinimumBalance => 10000m;
    public decimal InterestRate => 6.5m;
    public DateTime MaturityDate { get; set; }
    public bool CanWithdraw(decimal amount) => DateTime.UtcNow >= MaturityDate;
    public decimal Balance { get; set; }
}

// The Factory
public interface IAccountFactory
{
    IAccount Create(AccountType accountType, decimal initialDeposit);
}

public class AccountFactory : IAccountFactory
{
    public IAccount Create(AccountType accountType, decimal initialDeposit)
    {
        return accountType switch
        {
            AccountType.Savings => new SavingsAccount { Balance = initialDeposit },
            AccountType.Current => new CurrentAccount { Balance = initialDeposit },
            AccountType.FixedDeposit => new FixedDepositAccount
            {
                Balance = initialDeposit,
                MaturityDate = DateTime.UtcNow.AddYears(1)
            },
            _ => throw new ArgumentException($"Unknown account type: {accountType}")
        };
    }
}

// Usage in AccountService:
public class AccountService
{
    private readonly IAccountFactory _factory;

    public AccountService(IAccountFactory factory) => _factory = factory;

    public IAccount OpenAccount(AccountType type, decimal initialDeposit)
    {
        var account = _factory.Create(type, initialDeposit);
        // validate, persist, etc.
        return account;
    }
}
```

---

### 10.2.3 Builder Pattern

**Problem:** An object has many optional parameters and constructors become unwieldy ("telescoping constructor" anti-pattern).

**Banking Example:** Building a complex loan application with many optional fields.

```csharp
// ─── BUILDER PATTERN ───────────────────────────────────────────────────────

public class LoanApplication
{
    // Required fields
    public int CustomerId { get; private set; }
    public decimal LoanAmount { get; private set; }
    public LoanType LoanType { get; private set; }
    public int TenureMonths { get; private set; }

    // Optional fields
    public string? CollateralDescription { get; private set; }
    public decimal? CollateralValue { get; private set; }
    public string? CoApplicantNationalId { get; private set; }
    public string? PurposeDescription { get; private set; }
    public bool IsSubsidyRequested { get; private set; }

    private LoanApplication() { }

    // Fluent Builder (inner class)
    public class Builder
    {
        private readonly LoanApplication _application = new LoanApplication();

        public Builder ForCustomer(int customerId)
        {
            _application.CustomerId = customerId;
            return this;
        }

        public Builder WithAmount(decimal amount)
        {
            _application.LoanAmount = amount;
            return this;
        }

        public Builder OfType(LoanType type)
        {
            _application.LoanType = type;
            return this;
        }

        public Builder WithTenure(int months)
        {
            _application.TenureMonths = months;
            return this;
        }

        // Optional – builder returns 'this' for fluent chaining
        public Builder WithCollateral(string description, decimal value)
        {
            _application.CollateralDescription = description;
            _application.CollateralValue = value;
            return this;
        }

        public Builder WithCoApplicant(string nationalId)
        {
            _application.CoApplicantNationalId = nationalId;
            return this;
        }

        public Builder WithPurpose(string description)
        {
            _application.PurposeDescription = description;
            return this;
        }

        public Builder RequestSubsidy()
        {
            _application.IsSubsidyRequested = true;
            return this;
        }

        // Build validates and returns the final object
        public LoanApplication Build()
        {
            if (_application.CustomerId == 0)
                throw new InvalidOperationException("Customer ID is required.");
            if (_application.LoanAmount <= 0)
                throw new InvalidOperationException("Loan amount must be positive.");
            if (_application.TenureMonths <= 0)
                throw new InvalidOperationException("Tenure must be positive.");

            return _application;
        }
    }
}

// Usage – clean, readable, self-documenting:
var application = new LoanApplication.Builder()
    .ForCustomer(customerId: 101)
    .WithAmount(500_000m)
    .OfType(LoanType.Home)
    .WithTenure(months: 240)
    .WithCollateral("Residential Property, Plot No. 45", collateralValue: 1_500_000m)
    .WithPurpose("Purchase of residential flat in Bengaluru")
    .RequestSubsidy()
    .Build();
```

---

## 10.3 STRUCTURAL PATTERNS

### 10.3.1 Adapter Pattern

**Problem:** Two classes have incompatible interfaces but need to work together.

**Banking Example:** Integrating a legacy payment gateway that has a SOAP-style interface with your modern REST API.

```csharp
// Legacy Payment Gateway Interface (cannot be changed)
public interface ILegacyPaymentGateway
{
    PaymentResult ProcessPayment(string accountNo, double amount, string currencyCode);
    bool RefundPayment(string transactionId, double refundAmount);
}

// Your modern application's expected interface
public interface IPaymentProcessor
{
    Task<PaymentResponse> ProcessAsync(PaymentRequest request, CancellationToken ct = default);
    Task<bool> RefundAsync(string transactionId, decimal amount, CancellationToken ct = default);
}

// The Adapter converts the legacy interface to the modern one
public class LegacyPaymentGatewayAdapter : IPaymentProcessor
{
    private readonly ILegacyPaymentGateway _legacyGateway;
    private readonly ILogger<LegacyPaymentGatewayAdapter> _logger;

    public LegacyPaymentGatewayAdapter(ILegacyPaymentGateway legacyGateway,
                                       ILogger<LegacyPaymentGatewayAdapter> logger)
    {
        _legacyGateway = legacyGateway;
        _logger = logger;
    }

    public async Task<PaymentResponse> ProcessAsync(PaymentRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("Processing payment via legacy gateway for amount {Amount}", request.Amount);

            // Adapt: modern decimal → legacy double
            // Adapt: modern Task-based async → legacy synchronous
            var result = await Task.Run(() =>
                _legacyGateway.ProcessPayment(
                    request.AccountNumber,
                    (double)request.Amount,          // decimal → double adaptation
                    request.Currency), ct);

            // Adapt legacy result to modern response
            return new PaymentResponse
            {
                IsSuccess       = result.Success,
                TransactionId   = result.TransactionReference,
                ErrorMessage    = result.Success ? null : result.ErrorMessage
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Legacy gateway payment failed.");
            return new PaymentResponse { IsSuccess = false, ErrorMessage = "Payment processing failed." };
        }
    }

    public async Task<bool> RefundAsync(string transactionId, decimal amount, CancellationToken ct = default)
    {
        return await Task.Run(() =>
            _legacyGateway.RefundPayment(transactionId, (double)amount), ct);
    }
}
```

---

### 10.3.2 Decorator Pattern

**Problem:** Add behavior to an object at runtime without modifying its class. Supports the Open/Closed principle.

**Banking Example:** Add caching, logging, and retry logic to a repository without modifying it.

```csharp
// Base interface
public interface IAccountRepository
{
    Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default);
    Task UpdateAsync(Account account, CancellationToken ct = default);
}

// Base implementation
public class SqlAccountRepository : IAccountRepository
{
    private readonly BankingDbContext _context;
    public SqlAccountRepository(BankingDbContext context) => _context = context;

    public async Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default)
        => await _context.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, ct);

    public async Task UpdateAsync(Account account, CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// Decorator 1: Adds caching
public class CachedAccountRepository : IAccountRepository
{
    private readonly IAccountRepository _inner;       // The decorated repository
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public CachedAccountRepository(IAccountRepository inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default)
    {
        var cacheKey = $"account:{accountNumber}";

        if (_cache.TryGetValue(cacheKey, out Account? cachedAccount))
        {
            return cachedAccount;
        }

        var account = await _inner.GetByAccountNumberAsync(accountNumber, ct);

        if (account is not null)
            _cache.Set(cacheKey, account, CacheDuration);

        return account;
    }

    public async Task UpdateAsync(Account account, CancellationToken ct = default)
    {
        await _inner.UpdateAsync(account, ct);
        // Invalidate cache when data changes
        _cache.Remove($"account:{account.AccountNumber}");
    }
}

// Decorator 2: Adds logging
public class LoggedAccountRepository : IAccountRepository
{
    private readonly IAccountRepository _inner;
    private readonly ILogger<LoggedAccountRepository> _logger;

    public LoggedAccountRepository(IAccountRepository inner, ILogger<LoggedAccountRepository> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default)
    {
        _logger.LogDebug("Fetching account: {AccountNumber}", accountNumber);
        var result = await _inner.GetByAccountNumberAsync(accountNumber, ct);
        _logger.LogDebug("Account {AccountNumber} {Found}", accountNumber, result is null ? "NOT FOUND" : "found");
        return result;
    }

    public async Task UpdateAsync(Account account, CancellationToken ct = default)
    {
        _logger.LogInformation("Updating account: {AccountNumber}, Balance: {Balance}",
            account.AccountNumber, account.Balance);
        await _inner.UpdateAsync(account, ct);
    }
}

// Registration: Stack decorators in Program.cs using Scrutor library
// dotnet add package Scrutor

builder.Services.AddScoped<IAccountRepository, SqlAccountRepository>();
builder.Services.Decorate<IAccountRepository, CachedAccountRepository>();
builder.Services.Decorate<IAccountRepository, LoggedAccountRepository>();
// Pipeline: LoggedAccountRepository → CachedAccountRepository → SqlAccountRepository
```

---

### 10.3.3 Facade Pattern

**Problem:** A subsystem has many complex components. Provide a simple unified interface.

**Banking Example:** Account opening involves many subsystems (credit check, KYC, notification, document generation). A Facade simplifies this for the controller.

```csharp
// Complex subsystems
public interface ICreditCheckService   { Task<CreditScore> GetScoreAsync(string nationalId); }
public interface IKycVerificationService { Task<KycResult> VerifyAsync(string nationalId, string documentType); }
public interface IAccountNumberService { Task<string> GenerateAsync(AccountType type); }
public interface IWelcomeEmailService  { Task SendAsync(Customer customer, Account account); }
public interface IDebitCardService     { Task<DebitCard> IssueAsync(Account account); }

// The Facade – simple interface hiding all complexity
public interface IAccountOpeningFacade
{
    Task<AccountOpeningResult> OpenAccountAsync(OpenAccountRequest request, CancellationToken ct = default);
}

public class AccountOpeningFacade : IAccountOpeningFacade
{
    private readonly ICreditCheckService _creditCheck;
    private readonly IKycVerificationService _kyc;
    private readonly IAccountNumberService _accountNumberGen;
    private readonly IAccountRepository _accountRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IWelcomeEmailService _welcomeEmail;
    private readonly IDebitCardService _debitCard;
    private readonly ILogger<AccountOpeningFacade> _logger;

    public AccountOpeningFacade(
        ICreditCheckService creditCheck,
        IKycVerificationService kyc,
        IAccountNumberService accountNumberGen,
        IAccountRepository accountRepository,
        ICustomerRepository customerRepository,
        IWelcomeEmailService welcomeEmail,
        IDebitCardService debitCard,
        ILogger<AccountOpeningFacade> logger)
    {
        _creditCheck      = creditCheck;
        _kyc              = kyc;
        _accountNumberGen = accountNumberGen;
        _accountRepository = accountRepository;
        _customerRepository = customerRepository;
        _welcomeEmail     = welcomeEmail;
        _debitCard        = debitCard;
        _logger           = logger;
    }

    // Single method hides 7 subsystem interactions
    public async Task<AccountOpeningResult> OpenAccountAsync(
        OpenAccountRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation("Starting account opening process for Customer {CustomerId}", request.CustomerId);

        // Step 1: Verify customer exists
        var customer = await _customerRepository.GetByIdAsync(request.CustomerId, ct)
            ?? throw new KeyNotFoundException($"Customer {request.CustomerId} not found.");

        // Step 2: KYC Verification
        var kyc = await _kyc.VerifyAsync(customer.NationalId, "Aadhaar");
        if (!kyc.IsVerified)
            return AccountOpeningResult.Failed("KYC verification failed: " + kyc.FailureReason);

        // Step 3: Credit check (for certain account types)
        if (request.AccountType == AccountType.Current)
        {
            var creditScore = await _creditCheck.GetScoreAsync(customer.NationalId);
            if (creditScore.Score < 600)
                return AccountOpeningResult.Failed("Credit score insufficient for Current Account.");
        }

        // Step 4: Generate account number
        var accountNumber = await _accountNumberGen.GenerateAsync(request.AccountType);

        // Step 5: Create account
        var account = new Account
        {
            AccountNumber = accountNumber,
            AccountType   = request.AccountType,
            Balance       = request.InitialDeposit,
            CustomerId    = request.CustomerId,
            IsActive      = true
        };
        await _accountRepository.AddAsync(account, ct);

        // Step 6: Send welcome email (fire and forget – don't fail account opening)
        _ = Task.Run(async () =>
        {
            try { await _welcomeEmail.SendAsync(customer, account); }
            catch (Exception ex) { _logger.LogError(ex, "Welcome email failed for account {Number}", accountNumber); }
        }, CancellationToken.None);

        // Step 7: Issue debit card
        var debitCard = await _debitCard.IssueAsync(account);

        _logger.LogInformation("Account {AccountNumber} opened successfully", accountNumber);

        return AccountOpeningResult.Succeeded(account, debitCard);
    }
}

// The Controller is now beautifully simple:
[HttpPost]
public async Task<IActionResult> OpenAccount([FromBody] OpenAccountRequest request, CancellationToken ct)
{
    var result = await _facade.OpenAccountAsync(request, ct);
    return result.IsSuccess ? Ok(result) : BadRequest(result.FailureReason);
}
```

---

## 10.4 BEHAVIORAL PATTERNS

### 10.4.1 Strategy Pattern

**Problem:** Multiple algorithms/behaviors exist and you want to switch between them at runtime.

**Banking Example:** Different interest calculation strategies for different loan types.

```csharp
// Strategy interface
public interface IInterestCalculationStrategy
{
    decimal CalculateMonthlyEmi(decimal principal, decimal annualRate, int tenureMonths);
    decimal CalculateTotalInterest(decimal principal, decimal annualRate, int tenureMonths);
}

// Concrete Strategy 1: Flat Rate (simple interest)
public class FlatRateStrategy : IInterestCalculationStrategy
{
    public decimal CalculateMonthlyEmi(decimal principal, decimal annualRate, int tenureMonths)
    {
        var totalInterest = CalculateTotalInterest(principal, annualRate, tenureMonths);
        return (principal + totalInterest) / tenureMonths;
    }

    public decimal CalculateTotalInterest(decimal principal, decimal annualRate, int tenureMonths)
        => principal * (annualRate / 100m) * (tenureMonths / 12m);
}

// Concrete Strategy 2: Reducing Balance (compound interest – standard for home loans)
public class ReducingBalanceStrategy : IInterestCalculationStrategy
{
    public decimal CalculateMonthlyEmi(decimal principal, decimal annualRate, int tenureMonths)
    {
        var monthlyRate = annualRate / 12m / 100m;

        if (monthlyRate == 0) return principal / tenureMonths;

        // Standard EMI formula: P * r * (1+r)^n / ((1+r)^n - 1)
        var onePlusR = 1 + monthlyRate;
        var power    = (decimal)Math.Pow((double)onePlusR, tenureMonths);
        return Math.Round(principal * monthlyRate * power / (power - 1), 2);
    }

    public decimal CalculateTotalInterest(decimal principal, decimal annualRate, int tenureMonths)
    {
        var emi = CalculateMonthlyEmi(principal, annualRate, tenureMonths);
        return (emi * tenureMonths) - principal;
    }
}

// Context: uses the strategy
public class LoanCalculatorService
{
    private readonly Dictionary<LoanType, IInterestCalculationStrategy> _strategies;

    public LoanCalculatorService(IEnumerable<IInterestCalculationStrategy> strategies)
    {
        _strategies = new Dictionary<LoanType, IInterestCalculationStrategy>
        {
            { LoanType.Personal, new FlatRateStrategy() },
            { LoanType.Home,     new ReducingBalanceStrategy() },
            { LoanType.Car,      new ReducingBalanceStrategy() },
            { LoanType.Education, new FlatRateStrategy() }
        };
    }

    public LoanCalculationResult Calculate(LoanType type, decimal principal, decimal rate, int months)
    {
        if (!_strategies.TryGetValue(type, out var strategy))
            throw new ArgumentException($"No strategy for loan type: {type}");

        return new LoanCalculationResult
        {
            MonthlyEmi     = strategy.CalculateMonthlyEmi(principal, rate, months),
            TotalInterest  = strategy.CalculateTotalInterest(principal, rate, months),
            TotalPayable   = principal + strategy.CalculateTotalInterest(principal, rate, months)
        };
    }
}
```

---

### 10.4.2 Observer Pattern

**Problem:** Multiple parts of the system need to react to events without being tightly coupled.

**Banking Example:** When a transaction occurs, notify fraud detection, send SMS, update balance in cache.

```csharp
// Event (the message)
public record TransactionCompletedEvent(
    string AccountNumber,
    decimal Amount,
    TransactionType Type,
    decimal NewBalance,
    DateTime OccurredAt);

// Observer interface
public interface ITransactionEventHandler
{
    Task HandleAsync(TransactionCompletedEvent evt, CancellationToken ct = default);
}

// Observer 1: Fraud Detection
public class FraudDetectionHandler : ITransactionEventHandler
{
    private readonly IFraudDetectionService _fraudService;

    public FraudDetectionHandler(IFraudDetectionService fraudService)
        => _fraudService = fraudService;

    public async Task HandleAsync(TransactionCompletedEvent evt, CancellationToken ct = default)
    {
        if (evt.Amount > 100_000m) // Large transaction threshold
            await _fraudService.AnalyzeAsync(evt.AccountNumber, evt.Amount, ct);
    }
}

// Observer 2: SMS Notification
public class SmsNotificationHandler : ITransactionEventHandler
{
    private readonly ISmsProvider _smsProvider;

    public SmsNotificationHandler(ISmsProvider smsProvider) => _smsProvider = smsProvider;

    public async Task HandleAsync(TransactionCompletedEvent evt, CancellationToken ct = default)
    {
        var message = $"A/c {evt.AccountNumber[-4..]}: {evt.Type} of ₹{evt.Amount:N0}. Balance: ₹{evt.NewBalance:N0}.";
        await _smsProvider.SendAsync(message, ct);
    }
}

// Observer 3: Balance Cache Invalidation
public class CacheInvalidationHandler : ITransactionEventHandler
{
    private readonly IMemoryCache _cache;

    public CacheInvalidationHandler(IMemoryCache cache) => _cache = cache;

    public Task HandleAsync(TransactionCompletedEvent evt, CancellationToken ct = default)
    {
        _cache.Remove($"account:{evt.AccountNumber}");
        return Task.CompletedTask;
    }
}

// Publisher / Event Dispatcher
public class TransactionEventPublisher
{
    private readonly IEnumerable<ITransactionEventHandler> _handlers;
    private readonly ILogger<TransactionEventPublisher> _logger;

    public TransactionEventPublisher(
        IEnumerable<ITransactionEventHandler> handlers,
        ILogger<TransactionEventPublisher> logger)
    {
        _handlers = handlers;
        _logger = logger;
    }

    public async Task PublishAsync(TransactionCompletedEvent evt, CancellationToken ct = default)
    {
        var tasks = _handlers.Select(async handler =>
        {
            try { await handler.HandleAsync(evt, ct); }
            catch (Exception ex)
            {
                // Don't fail the main transaction if a handler fails
                _logger.LogError(ex, "Handler {Handler} failed for event {Event}",
                    handler.GetType().Name, evt);
            }
        });

        await Task.WhenAll(tasks);
    }
}

// Registration in Program.cs:
builder.Services.AddScoped<ITransactionEventHandler, FraudDetectionHandler>();
builder.Services.AddScoped<ITransactionEventHandler, SmsNotificationHandler>();
builder.Services.AddScoped<ITransactionEventHandler, CacheInvalidationHandler>();
builder.Services.AddScoped<TransactionEventPublisher>();
```

---

### 10.4.3 Chain of Responsibility Pattern

**Problem:** Process a request through a chain of handlers, where each handler decides to handle it or pass it on.

**Banking Example:** Loan approval chain – Relationship Manager → Branch Manager → Regional Manager → HO.

```csharp
// Handler interface
public abstract class LoanApprovalHandler
{
    protected LoanApprovalHandler? _nextHandler;
    public abstract string HandlerName { get; }
    public abstract decimal MaxApprovalLimit { get; }

    public LoanApprovalHandler SetNext(LoanApprovalHandler next)
    {
        _nextHandler = next;
        return next;
    }

    public virtual async Task<ApprovalResult> HandleAsync(LoanApplication application,
                                                           CancellationToken ct = default)
    {
        if (application.LoanAmount <= MaxApprovalLimit)
        {
            return ApprovalResult.Approved($"Approved by {HandlerName}");
        }

        if (_nextHandler is not null)
        {
            return await _nextHandler.HandleAsync(application, ct);
        }

        return ApprovalResult.Rejected($"Loan amount {application.LoanAmount:C} exceeds maximum approval limit.");
    }
}

// Concrete Handlers
public class RelationshipManagerHandler : LoanApprovalHandler
{
    public override string HandlerName => "Relationship Manager";
    public override decimal MaxApprovalLimit => 100_000m;
}

public class BranchManagerHandler : LoanApprovalHandler
{
    public override string HandlerName => "Branch Manager";
    public override decimal MaxApprovalLimit => 500_000m;
}

public class RegionalManagerHandler : LoanApprovalHandler
{
    public override string HandlerName => "Regional Manager";
    public override decimal MaxApprovalLimit => 5_000_000m;
}

public class HeadOfficeHandler : LoanApprovalHandler
{
    public override string HandlerName => "Head Office Credit Committee";
    public override decimal MaxApprovalLimit => decimal.MaxValue;
}

// Build the chain:
public class LoanApprovalChainFactory
{
    public LoanApprovalHandler Build()
    {
        var rm      = new RelationshipManagerHandler();
        var branch  = new BranchManagerHandler();
        var regional = new RegionalManagerHandler();
        var ho      = new HeadOfficeHandler();

        // Wire the chain: RM → Branch → Regional → HO
        rm.SetNext(branch).SetNext(regional).SetNext(ho);

        return rm; // Return the first handler in the chain
    }
}

// Usage:
var chain = _chainFactory.Build();
var result = await chain.HandleAsync(loanApplication);
// Loan of ₹200,000 → RM can't approve (>100k) → Branch Manager approves (≤500k)
// Loan of ₹3,000,000 → RM, Branch, Regional can't approve → HO approves
```

---

### 10.4.4 Mediator Pattern

**Problem:** Many objects communicating directly with each other creates a complex web of dependencies. A mediator centralizes communication.

**Banking Example:** MediatR for decoupling commands/queries in a banking API (preview of Phase 12).

```csharp
// Install: dotnet add package MediatR

// Command (a request that changes state)
public record CreateCustomerCommand(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateTime DateOfBirth) : IRequest<Result<CustomerDto>>;

// Command Handler
public class CreateCustomerCommandHandler
    : IRequestHandler<CreateCustomerCommand, Result<CustomerDto>>
{
    private readonly ICustomerRepository _repository;
    private readonly IAuditLogRepository _auditLog;
    private readonly ILogger<CreateCustomerCommandHandler> _logger;

    public CreateCustomerCommandHandler(
        ICustomerRepository repository,
        IAuditLogRepository auditLog,
        ILogger<CreateCustomerCommandHandler> logger)
    {
        _repository = repository;
        _auditLog   = auditLog;
        _logger     = logger;
    }

    public async Task<Result<CustomerDto>> Handle(
        CreateCustomerCommand command, CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            FirstName   = command.FirstName,
            LastName    = command.LastName,
            Email       = command.Email,
            PhoneNumber = command.PhoneNumber,
            DateOfBirth = command.DateOfBirth
        };

        var created = await _repository.AddAsync(customer, cancellationToken);

        await _auditLog.InsertAsync(new AuditLog
        {
            EntityType  = "Customer",
            EntityId    = created.Id.ToString(),
            Action      = "Created",
            NewValues   = System.Text.Json.JsonSerializer.Serialize(created)
        }, cancellationToken);

        _logger.LogInformation("Customer {Id} created via MediatR", created.Id);

        return Result<CustomerDto>.Success(new CustomerDto(
            created.Id, created.CustomerNumber, created.FullName,
            created.Email, created.PhoneNumber, created.IsActive, created.CreatedAt));
    }
}

// Controller using MediatR (no direct dependency on service!):
[ApiController]
public class CustomersController : ControllerBase
{
    private readonly IMediator _mediator;

    public CustomersController(IMediator mediator) => _mediator = mediator;

    [HttpPost]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerCommand command,
                                                    CancellationToken ct)
    {
        var result = await _mediator.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : BadRequest(result.Error);
    }
}
```

---

## 10.5 Repository Pattern

Already covered extensively in Phase 7. Key points:
- Abstracts data access from business logic.
- Enables unit testing with mock repositories.
- Implemented via `IRepository<T>` + concrete `Repository<T>` classes.

---

## 10.6 Specification Pattern

**Problem:** Query logic (filter conditions) scattered across repositories becomes hard to maintain.

```csharp
// Generic Specification
public interface ISpecification<T>
{
    Expression<Func<T, bool>> Criteria { get; }
    List<Expression<Func<T, object>>> Includes { get; }
}

public abstract class BaseSpecification<T> : ISpecification<T>
{
    public Expression<Func<T, bool>> Criteria { get; private set; } = null!;
    public List<Expression<Func<T, object>>> Includes { get; } = new();

    protected void AddCriteria(Expression<Func<T, bool>> criteria) => Criteria = criteria;
    protected void AddInclude(Expression<Func<T, object>> include) => Includes.Add(include);
}

// Concrete Specifications:
public class ActiveCustomersSpecification : BaseSpecification<Customer>
{
    public ActiveCustomersSpecification()
    {
        AddCriteria(c => c.IsActive);
        AddInclude(c => c.Accounts);
    }
}

public class HighValueCustomersSpecification : BaseSpecification<Customer>
{
    public HighValueCustomersSpecification(decimal minimumBalance)
    {
        AddCriteria(c => c.IsActive && c.Accounts.Any(a => a.Balance >= minimumBalance));
        AddInclude(c => c.Accounts);
    }
}

// Repository uses specification:
public async Task<IEnumerable<Customer>> GetBySpecificationAsync(ISpecification<Customer> spec,
                                                                  CancellationToken ct = default)
{
    var query = _context.Customers.AsQueryable();

    if (spec.Criteria is not null)
        query = query.Where(spec.Criteria);

    foreach (var include in spec.Includes)
        query = query.Include(include);

    return await query.AsNoTracking().ToListAsync(ct);
}

// Usage:
var highValueCustomers = await _customerRepository.GetBySpecificationAsync(
    new HighValueCustomersSpecification(minimumBalance: 500_000m));
```

---

## 10.7 Interview Questions (Phase 10)

**Beginner:**
1. What is the difference between the Factory and Builder patterns?
2. What problem does the Facade pattern solve?
3. What is the Strategy pattern and when would you use it?

**Intermediate:**
1. Explain the Decorator pattern. How does it differ from inheritance?
2. How does the Chain of Responsibility pattern work in a loan approval system?
3. What is the difference between Observer and Mediator patterns?

**Senior/Architect:**
1. In a high-traffic banking API, where would you apply the Decorator pattern for caching? What are the cache invalidation challenges?
2. How does MediatR implement the Mediator pattern? What are Pipeline Behaviors and why are they useful?
3. When is the Singleton pattern dangerous in ASP.NET Core? How does the DI container's Singleton lifetime help?

---

> Phase 10 Complete. Continue to Phase 11 – Clean Architecture.
