# Phase 9: SOLID Principles — Q&A Practice

> **Focus:** Spot the violation, refactor the code, real .NET Core API examples.

---

## Q1: Spot the SRP Violation

**Question:** What's wrong with this service?

```csharp
public class CustomerService
{
    public async Task<Customer> CreateCustomerAsync(CreateCustomerDto dto)
    {
        // Validate input
        if (string.IsNullOrEmpty(dto.Name)) throw new Exception("Name required");
        if (!dto.Email.Contains("@")) throw new Exception("Invalid email");

        // Save to database
        var customer = new Customer { Name = dto.Name, Email = dto.Email };
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        // Send welcome email
        var smtpClient = new SmtpClient("smtp.gmail.com");
        var message = new MailMessage("noreply@bank.com", dto.Email, "Welcome!", "...");
        await smtpClient.SendAsync(message);

        // Log to file
        File.AppendAllText("log.txt", $"Customer {dto.Name} created at {DateTime.Now}");

        return customer;
    }
}
```

**Answer:**
This class has **4 reasons to change** — violates SRP!

```text
SRP VIOLATIONS:
┌──────────────────────────────────────────────────────┐
│ CustomerService has 4 responsibilities:              │
│                                                      │
│ 1. INPUT VALIDATION    → Extract to Validator        │
│ 2. DATABASE ACCESS     → Extract to Repository       │
│ 3. EMAIL SENDING       → Extract to IEmailService    │
│ 4. LOGGING             → Extract to ILogger          │
│                                                      │
│ "A class should have only ONE reason to change"      │
│                                                      │
│ If email provider changes → CustomerService changes  │
│ If logging format changes → CustomerService changes  │
│ If validation rules change → CustomerService changes │
│ ALL WRONG — only DB logic should change this service │
└──────────────────────────────────────────────────────┘
```

```csharp
// ✅ Refactored — each class has ONE responsibility
public class CustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IEmailService _emailService;
    private readonly ILogger<CustomerService> _logger;

    public async Task<Customer> CreateCustomerAsync(CreateCustomerDto dto)
    {
        // Validation handled by FluentValidation (auto-validated by pipeline)
        var customer = new Customer { Name = dto.Name, Email = dto.Email };
        await _repository.AddAsync(customer);

        await _emailService.SendWelcomeEmailAsync(dto.Email);
        _logger.LogInformation("Customer {Name} created", dto.Name);

        return customer;
    }
}
```

---

## Q2: Open/Closed Principle — Spot the Violation

**Question:** How do you add a new payment method without modifying existing code?

```csharp
// ❌ Violates OCP — must modify this for every new payment method!
public class PaymentProcessor
{
    public decimal CalculateFee(string paymentType, decimal amount)
    {
        switch (paymentType)
        {
            case "CreditCard": return amount * 0.03m;
            case "DebitCard": return amount * 0.01m;
            case "UPI": return 0m;
            // Adding "NetBanking" means modifying THIS class!
            default: throw new Exception("Unknown payment type");
        }
    }
}
```

**Answer:**

```csharp
// ✅ Follows OCP — add new classes, never modify existing
public interface IPaymentMethod
{
    string Type { get; }
    decimal CalculateFee(decimal amount);
}

public class CreditCardPayment : IPaymentMethod
{
    public string Type => "CreditCard";
    public decimal CalculateFee(decimal amount) => amount * 0.03m;
}

public class UpiPayment : IPaymentMethod
{
    public string Type => "UPI";
    public decimal CalculateFee(decimal amount) => 0m;
}

// Adding "NetBanking" = create new class, register in DI
// ZERO changes to existing code!
public class NetBankingPayment : IPaymentMethod
{
    public string Type => "NetBanking";
    public decimal CalculateFee(decimal amount) => 5m;
}

// Usage with DI:
public class PaymentProcessor
{
    private readonly IEnumerable<IPaymentMethod> _methods;

    public PaymentProcessor(IEnumerable<IPaymentMethod> methods)
    {
        _methods = methods;
    }

    public decimal CalculateFee(string type, decimal amount)
    {
        var method = _methods.FirstOrDefault(m => m.Type == type)
            ?? throw new NotFoundException($"Payment method {type} not found");
        return method.CalculateFee(amount);
    }
}
```

```text
OCP PRINCIPLE:
┌──────────────────────────────────────────────────────┐
│ OPEN for extension:                                  │
│   → Add new payment methods by creating new classes │
│   → Register in DI container                        │
│   → No existing code modified                       │
│                                                      │
│ CLOSED for modification:                             │
│   → PaymentProcessor class never changes            │
│   → Existing payment methods untouched              │
│   → No risk of breaking working code                │
└──────────────────────────────────────────────────────┘
```

---

## Q3: Liskov Substitution Principle

**Question:** What's the LSP violation here?

```csharp
public interface IAccount
{
    decimal GetBalance();
    void Withdraw(decimal amount);
    void Deposit(decimal amount);
}

public class SavingsAccount : IAccount
{
    public decimal GetBalance() => _balance;
    public void Withdraw(decimal amount) { _balance -= amount; }
    public void Deposit(decimal amount) { _balance += amount; }
}

public class FixedDepositAccount : IAccount
{
    public decimal GetBalance() => _balance;
    public void Withdraw(decimal amount)
    {
        throw new NotSupportedException("Cannot withdraw from FD!"); // ❌ LSP Violation!
    }
    public void Deposit(decimal amount) { _balance += amount; }
}
```

**Answer:**
`FixedDepositAccount` can't be substituted for `IAccount` because `Withdraw` throws an exception — code that works with `IAccount` will break unexpectedly!

```csharp
// ✅ Fix — segregate interfaces (also applies ISP)
public interface IAccount
{
    decimal GetBalance();
}

public interface IWithdrawable
{
    void Withdraw(decimal amount);
}

public interface IDepositable
{
    void Deposit(decimal amount);
}

public class SavingsAccount : IAccount, IWithdrawable, IDepositable { ... }
public class FixedDepositAccount : IAccount, IDepositable { ... } // No Withdraw!
```

```text
LSP RULE:
┌──────────────────────────────────────────────────────┐
│ If a function accepts IAccount, ANY implementation   │
│ must work without the caller knowing the difference: │
│                                                      │
│ void ProcessAccount(IAccount account)                │
│ {                                                    │
│     account.Withdraw(100); // Must work for ALL!    │
│ }                                                    │
│                                                      │
│ ProcessAccount(new SavingsAccount());     // ✅ Works│
│ ProcessAccount(new FixedDepositAccount()); // 💥 Boom│
│                                                      │
│ RED FLAGS of LSP violation:                          │
│   • throw new NotImplementedException()              │
│   • throw new NotSupportedException()                │
│   • Empty method bodies (no-op)                      │
│   • Type-checking with "is" or "as"                  │
└──────────────────────────────────────────────────────┘
```

---

## Q4: Interface Segregation Principle

**Question:** What's wrong with this interface?

```csharp
public interface IRepository<T>
{
    Task<T?> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
    Task<int> CountAsync();
    Task<bool> ExistsAsync(int id);
    Task BulkInsertAsync(IEnumerable<T> entities);
    Task ExecuteStoredProcAsync(string name, object parameters);
    Task<IEnumerable<T>> SearchAsync(string query);
}
```

**Answer:**
This is a "fat interface" — not every repository needs all 10 methods!

```csharp
// ✅ Segregated interfaces
public interface IReadRepository<T>
{
    Task<T?> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<bool> ExistsAsync(int id);
}

public interface IWriteRepository<T>
{
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
}

public interface IBulkRepository<T>
{
    Task BulkInsertAsync(IEnumerable<T> entities);
}

// Implementations pick what they need:
public class CustomerRepository : IReadRepository<Customer>, IWriteRepository<Customer> { }
public class AuditLogRepository : IReadRepository<AuditLog>, IBulkRepository<AuditLog> { }
// AuditLog doesn't need Update/Delete!
```

```text
ISP PRINCIPLE:
┌──────────────────────────────────────────────────────┐
│ "No client should be forced to depend on methods     │
│  it does not use"                                    │
│                                                      │
│ Fat Interface (1 big):     Segregated (3 small):    │
│ ┌──────────────────┐      ┌────────────┐            │
│ │ IRepository<T>   │      │ IRead<T>   │ ← Query   │
│ │  - GetById       │      ├────────────┤            │
│ │  - GetAll        │  →   │ IWrite<T>  │ ← CRUD    │
│ │  - Add           │      ├────────────┤            │
│ │  - Update        │      │ IBulk<T>   │ ← Batch   │
│ │  - Delete        │      └────────────┘            │
│ │  - BulkInsert    │                                │
│ │  - StoredProc    │      Each class implements     │
│ │  - Search        │      ONLY what it needs!       │
│ └──────────────────┘                                │
└──────────────────────────────────────────────────────┘
```

---

## Q5: Dependency Inversion Principle

**Question:** What's wrong here?

```csharp
public class TransferService
{
    private readonly SqlCustomerRepository _repo;  // ❌ Concrete class!
    private readonly SmtpEmailSender _email;       // ❌ Concrete class!

    public TransferService()
    {
        _repo = new SqlCustomerRepository();  // ❌ new keyword!
        _email = new SmtpEmailSender();       // ❌ new keyword!
    }
}
```

**Answer:**

```csharp
// ✅ Depends on abstractions, injected via DI
public class TransferService
{
    private readonly ICustomerRepository _repo;     // Interface!
    private readonly IEmailService _email;           // Interface!

    public TransferService(ICustomerRepository repo, IEmailService email)
    {
        _repo = repo;
        _email = email;
    }
}

// Registration — easy to swap implementations:
services.AddScoped<ICustomerRepository, SqlCustomerRepository>();
// Testing: services.AddScoped<ICustomerRepository, MockRepository>();
// Switch DB: services.AddScoped<ICustomerRepository, MongoRepository>();
```

```text
DIP PRINCIPLE:
┌──────────────────────────────────────────────────────┐
│ ❌ BEFORE (depends on concrete):                     │
│ TransferService → SqlCustomerRepository              │
│                 → SmtpEmailSender                    │
│ Can't test! Can't swap DB! Can't change email!      │
│                                                      │
│ ✅ AFTER (depends on abstractions):                  │
│ TransferService → ICustomerRepository ← SqlRepo     │
│                                       ← MongoRepo   │
│                                       ← MockRepo    │
│                 → IEmailService       ← SmtpSender  │
│                                       ← SendGrid    │
│                                       ← MockSender  │
│                                                      │
│ "High-level modules should not depend on             │
│  low-level modules. Both should depend on            │
│  abstractions."                                      │
└──────────────────────────────────────────────────────┘
```

---

## Q6: SOLID in One API Endpoint

**Question:** Identify ALL SOLID violations in this code:

```csharp
public class AccountController : ControllerBase
{
    [HttpPost("transfer")]
    public IActionResult Transfer(TransferDto dto)
    {
        // Validation (SRP violation)
        if (dto.Amount <= 0) return BadRequest("Invalid amount");

        // Direct DB access (DIP violation)
        using var conn = new SqlConnection("Server=localhost;...");
        conn.Open();

        // Business logic in controller (SRP violation)
        var fromBalance = GetBalance(conn, dto.FromAccount);
        if (fromBalance < dto.Amount) return BadRequest("Insufficient funds");

        // Hard-coded fee calculation (OCP violation)
        decimal fee = dto.Type switch
        {
            "NEFT" => 5m,
            "IMPS" => 10m,
            _ => 0m
        };

        // Execute transfer (should be in service layer)
        ExecuteTransfer(conn, dto, fee);

        // Send notification (SRP violation)
        new SmtpClient().Send("noreply@bank.com", dto.Email, "Transfer done", "...");

        return Ok("Transfer successful");
    }
}
```

**Answer:**

```text
VIOLATIONS FOUND:
┌──────────────────────────────────────────────────────┐
│ SRP: Controller has 5 responsibilities               │
│   → Validation, DB access, business logic,           │
│     fee calculation, email sending                   │
│                                                      │
│ OCP: Adding new transfer type = modify switch        │
│   → Should use IFeeCalculator per transfer type     │
│                                                      │
│ DIP: Direct SqlConnection + new SmtpClient()         │
│   → Should inject ITransferRepository + IEmailService│
│                                                      │
│ ISP: (Would appear if fat interfaces were used)      │
│ LSP: (Would appear if subclasses threw exceptions)   │
│                                                      │
│ ✅ CLEAN VERSION:                                    │
│ Controller → calls TransferService                   │
│ TransferService → uses IAccountRepository            │
│                 → uses IFeeCalculator                │
│                 → uses INotificationService           │
│ FluentValidation → validates TransferDto             │
│ Each fee type → separate class implementing          │
│   IFeeCalculator                                     │
└──────────────────────────────────────────────────────┘
```
