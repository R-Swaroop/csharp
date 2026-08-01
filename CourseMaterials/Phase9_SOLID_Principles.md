# Mastering ASP.NET Core Web API
## PHASE 9 – SOLID Principles: The Foundation of Enterprise Code

> **Principal Architect's Note:** SOLID is not a set of rules. It is a way of thinking. Every poor code base I have ever encountered violated at least three of these principles. Every maintainable, testable, scalable codebase I have seen upholds them. This phase will transform how you write code forever.

---

## 9.1 Overview

SOLID is an acronym for five design principles introduced by Robert C. Martin (Uncle Bob):

```text
S – Single Responsibility Principle (SRP)
O – Open/Closed Principle (OCP)
L – Liskov Substitution Principle (LSP)
I – Interface Segregation Principle (ISP)
D – Dependency Inversion Principle (DIP)
```

---

## 9.2 S – Single Responsibility Principle (SRP)

### Definition:
> "A class should have only one reason to change."

### Why It Exists:
When a class has multiple responsibilities, a change in one area can break unrelated functionality. SRP ensures each class is focused on ONE thing, making it easier to understand, test, and maintain.

### Bad Example – Violating SRP:
```csharp
// ❌ BAD: This class does EVERYTHING:
// - Business logic (validate loan eligibility)
// - Data access (read from DB)
// - Notification (send email)
// - PDF generation (create loan document)
// It has 4 reasons to change!
public class LoanService
{
    public void ProcessLoanApplication(LoanApplication application)
    {
        // 1. Business Logic
        if (application.CreditScore < 650)
            throw new Exception("Credit score too low.");

        if (application.AnnualIncome < application.LoanAmount * 0.3m)
            throw new Exception("Income insufficient.");

        // 2. Data Access
        using var conn = new SqlConnection("...");
        conn.Execute("INSERT INTO Loans VALUES (@amount, @rate)", application);

        // 3. Email Notification
        var smtpClient = new SmtpClient("smtp.bank.com");
        smtpClient.Send("admin@bank.com", application.Email, "Loan Approved", "...");

        // 4. PDF Generation
        var pdfBytes = GenerateLoanSanctionLetter(application);
        File.WriteAllBytes($"Loans/{application.Id}.pdf", pdfBytes);
    }
}
```

### Good Example – Applying SRP:
```csharp
// ✅ GOOD: Each class has ONE responsibility.

// Responsibility 1: Business rules ONLY
public class LoanEligibilityService : ILoanEligibilityService
{
    public LoanEligibilityResult CheckEligibility(LoanApplication application)
    {
        if (application.CreditScore < 650)
            return LoanEligibilityResult.Rejected("Credit score below minimum threshold (650).");

        if (application.AnnualIncome < application.LoanAmount * 0.3m)
            return LoanEligibilityResult.Rejected("Monthly income insufficient for requested loan amount.");

        var maxLoanAmount = application.AnnualIncome * 5;
        if (application.LoanAmount > maxLoanAmount)
            return LoanEligibilityResult.Rejected($"Loan amount exceeds maximum eligible: {maxLoanAmount:C}");

        return LoanEligibilityResult.Approved();
    }
}

// Responsibility 2: Data persistence ONLY
public class LoanRepository : ILoanRepository
{
    private readonly BankingDbContext _context;

    public LoanRepository(BankingDbContext context) => _context = context;

    public async Task<Loan> SaveAsync(Loan loan, CancellationToken ct = default)
    {
        _context.Loans.Add(loan);
        await _context.SaveChangesAsync(ct);
        return loan;
    }
}

// Responsibility 3: Email notification ONLY
public class LoanNotificationService : ILoanNotificationService
{
    private readonly IEmailSender _emailSender;

    public LoanNotificationService(IEmailSender emailSender) => _emailSender = emailSender;

    public async Task SendApprovalNotificationAsync(Loan loan)
    {
        await _emailSender.SendAsync(
            to: loan.Customer.Email,
            subject: "Your Loan Application Has Been Approved!",
            body: $"Dear {loan.Customer.FirstName}, your loan of {loan.Principal:C} has been approved.");
    }
}

// Responsibility 4: Document generation ONLY
public class LoanDocumentService : ILoanDocumentService
{
    public byte[] GenerateSanctionLetter(Loan loan)
    {
        // Generates PDF using a PDF library
        // ...
        return Array.Empty<byte>();
    }
}

// The orchestrator (Application Service) coordinates these services
// Its responsibility: orchestrate the workflow
public class LoanApplicationService : ILoanApplicationService
{
    private readonly ILoanEligibilityService _eligibilityService;
    private readonly ILoanRepository _loanRepository;
    private readonly ILoanNotificationService _notificationService;
    private readonly ILoanDocumentService _documentService;

    public LoanApplicationService(
        ILoanEligibilityService eligibilityService,
        ILoanRepository loanRepository,
        ILoanNotificationService notificationService,
        ILoanDocumentService documentService)
    {
        _eligibilityService  = eligibilityService;
        _loanRepository      = loanRepository;
        _notificationService = notificationService;
        _documentService     = documentService;
    }

    public async Task<Result<LoanDto>> ProcessApplicationAsync(LoanApplication application)
    {
        var eligibility = _eligibilityService.CheckEligibility(application);

        if (!eligibility.IsEligible)
            return Result<LoanDto>.Failure(eligibility.RejectReason!);

        var loan = MapToLoan(application);
        var savedLoan = await _loanRepository.SaveAsync(loan);

        await _notificationService.SendApprovalNotificationAsync(savedLoan);

        return Result<LoanDto>.Success(MapToDto(savedLoan));
    }
}
```

### Advantages of SRP:
- Each class can be tested independently.
- Changes to email sending don't risk breaking loan calculations.
- New team members can understand a single-responsibility class quickly.

### Common Mistakes:
- Confusing "responsibility" with "method" – SRP is about reasons to change, not number of methods.
- `CustomerService` that validates, saves, emails, and generates reports violates SRP.

---

## 9.3 O – Open/Closed Principle (OCP)

### Definition:
> "Software entities should be open for extension but closed for modification."

### Why It Exists:
Every time you modify existing, tested code, you risk introducing bugs. OCP lets you add new behavior without touching existing code.

### Bad Example – Violating OCP:
```csharp
// ❌ BAD: Every time we add a new notification channel (WhatsApp, Telegram),
// we must MODIFY this class → breaking OCP → can break existing functionality
public class NotificationService
{
    public void Send(Notification notification, string channel)
    {
        if (channel == "Email")
        {
            // Send email
        }
        else if (channel == "SMS")
        {
            // Send SMS
        }
        // Adding WhatsApp requires modifying this class
        else if (channel == "WhatsApp")
        {
            // Send WhatsApp message
        }
    }
}
```

### Good Example – Applying OCP:
```csharp
// ✅ GOOD: Define an abstraction. Add new channels by EXTENDING (new class),
// not by MODIFYING existing classes.

// The abstraction (closed for modification)
public interface INotificationChannel
{
    string ChannelName { get; }
    Task SendAsync(NotificationMessage message, CancellationToken ct = default);
}

// Extension 1 (no modification to INotificationChannel needed)
public class EmailNotificationChannel : INotificationChannel
{
    public string ChannelName => "Email";
    private readonly IEmailSender _emailSender;

    public EmailNotificationChannel(IEmailSender emailSender) => _emailSender = emailSender;

    public async Task SendAsync(NotificationMessage message, CancellationToken ct = default)
    {
        await _emailSender.SendAsync(message.Recipient, message.Subject, message.Body);
    }
}

// Extension 2 (just add a new class – nothing existing is modified)
public class SmsNotificationChannel : INotificationChannel
{
    public string ChannelName => "SMS";
    private readonly ISmsProvider _smsProvider;

    public SmsNotificationChannel(ISmsProvider smsProvider) => _smsProvider = smsProvider;

    public async Task SendAsync(NotificationMessage message, CancellationToken ct = default)
    {
        await _smsProvider.SendSmsAsync(message.Recipient, message.Body);
    }
}

// Extension 3: Adding WhatsApp requires NO modification to existing code
public class WhatsAppNotificationChannel : INotificationChannel
{
    public string ChannelName => "WhatsApp";
    public async Task SendAsync(NotificationMessage message, CancellationToken ct = default)
    {
        // WhatsApp Business API integration
    }
}

// The service uses the abstraction – open to extension through DI
public class NotificationService : INotificationService
{
    // All registered INotificationChannel implementations are injected here
    private readonly IEnumerable<INotificationChannel> _channels;

    public NotificationService(IEnumerable<INotificationChannel> channels)
    {
        _channels = channels;
    }

    public async Task SendAsync(NotificationMessage message, string channelName, CancellationToken ct = default)
    {
        var channel = _channels.FirstOrDefault(c => c.ChannelName == channelName)
            ?? throw new ArgumentException($"Channel '{channelName}' not configured.");

        await channel.SendAsync(message, ct);
    }
}

// In Program.cs – Register all channels (adding new = just add one line):
builder.Services.AddScoped<INotificationChannel, EmailNotificationChannel>();
builder.Services.AddScoped<INotificationChannel, SmsNotificationChannel>();
builder.Services.AddScoped<INotificationChannel, WhatsAppNotificationChannel>();
builder.Services.AddScoped<INotificationService, NotificationService>();
```

---

## 9.4 L – Liskov Substitution Principle (LSP)

### Definition:
> "Objects of a subclass should be substitutable for objects of the superclass without altering the correctness of the program."

### Why It Exists:
If subclasses break the contract of their parent class, polymorphism becomes unreliable and dangerous.

### Bad Example – Violating LSP:
```csharp
// ❌ BAD: A "ReadOnlyAccount" that throws on Withdraw violates LSP.
// Code that calls account.Withdraw() expects it to work for all Account types.
public class Account
{
    public virtual void Withdraw(decimal amount) { /* deduct amount */ }
}

public class ReadOnlyAccount : Account
{
    public override void Withdraw(decimal amount)
    {
        throw new NotSupportedException("Withdrawals not allowed on this account type!");
        // Any code that has a reference to Account and calls Withdraw
        // will unexpectedly blow up if it has a ReadOnlyAccount.
    }
}

// Usage:
void ProcessWithdrawal(Account account, decimal amount)
{
    account.Withdraw(amount);  // CRASHES if account is a ReadOnlyAccount!
}
```

### Good Example – Applying LSP:
```csharp
// ✅ GOOD: Use interfaces to segregate capabilities properly.
// Don't force classes to inherit methods they can't implement.

public interface IAccount
{
    string AccountNumber { get; }
    decimal Balance { get; }
}

// Separate capability interface
public interface IWithdrawable
{
    Task<Result> WithdrawAsync(decimal amount, CancellationToken ct = default);
}

public interface IDepositable
{
    Task<Result> DepositAsync(decimal amount, CancellationToken ct = default);
}

// Savings account supports both deposits and withdrawals
public class SavingsAccount : IAccount, IDepositable, IWithdrawable
{
    public string AccountNumber { get; set; } = string.Empty;
    public decimal Balance { get; private set; }

    public Task<Result> DepositAsync(decimal amount, CancellationToken ct = default)
    {
        Balance += amount;
        return Task.FromResult(Result.Success());
    }

    public Task<Result> WithdrawAsync(decimal amount, CancellationToken ct = default)
    {
        if (Balance < amount)
            return Task.FromResult(Result.Failure("Insufficient funds."));
        Balance -= amount;
        return Task.FromResult(Result.Success());
    }
}

// Fixed Deposit: can receive initial deposit, but NO withdrawals until maturity
public class FixedDepositAccount : IAccount, IDepositable
{
    public string AccountNumber { get; set; } = string.Empty;
    public decimal Balance { get; private set; }
    public DateTime MaturityDate { get; set; }

    public Task<Result> DepositAsync(decimal amount, CancellationToken ct = default)
    {
        Balance += amount;
        return Task.FromResult(Result.Success());
    }
    // IWithdrawable is NOT implemented – no violation of LSP
    // because FixedDepositAccount never claims to support withdrawal
}

// Method that can only work with withdrawable accounts
public async Task ProcessAtmWithdrawal(IWithdrawable account, decimal amount)
{
    var result = await account.WithdrawAsync(amount);
    // This is safe – only accounts that support withdrawal can be passed here
}
```

### Banking LSP Examples:
- `SavingsAccount` and `CurrentAccount` are both `IAccount` – substitutable.
- `GoldLoan` and `HomeLoan` both implement `ILoan` – substitutable in loan processing.
- Breaking LSP: `NRIAccount` that throws on domestic transfers.

---

## 9.5 I – Interface Segregation Principle (ISP)

### Definition:
> "No client should be forced to depend on methods it does not use."

### Why It Exists:
Fat interfaces force implementors to implement methods they don't need (often as `throw new NotImplementedException()`). This creates fragile, meaningless code.

### Bad Example – Violating ISP:
```csharp
// ❌ BAD: One fat interface – not all customers need all capabilities
public interface ICustomer
{
    // Basic customer info
    string GetName();
    string GetEmail();

    // Banking operations
    decimal GetBalance();
    void Transfer(decimal amount);

    // Loan operations
    LoanEligibility CheckLoanEligibility();
    void ApplyForLoan(decimal amount);

    // Insurance operations
    void PurchaseInsurance(InsuranceType type);
    InsurancePolicy GetInsurancePolicy();

    // Investment operations
    void InvestInMutualFund(decimal amount);
}

// An NRI customer who only has a deposit account must implement
// ALL these methods even though they can't use most of them!
public class NriCustomer : ICustomer
{
    public string GetName() => "John NRI";
    public string GetEmail() => "john@nri.com";
    public decimal GetBalance() => 100000m;
    public void Transfer(decimal amount) { /* ok */ }

    // These don't apply to NRI customers!
    public LoanEligibility CheckLoanEligibility() => throw new NotImplementedException();
    public void ApplyForLoan(decimal amount) => throw new NotImplementedException();
    public void PurchaseInsurance(InsuranceType type) => throw new NotImplementedException();
    public InsurancePolicy GetInsurancePolicy() => throw new NotImplementedException();
    public void InvestInMutualFund(decimal amount) => throw new NotImplementedException();
}
```

### Good Example – Applying ISP:
```csharp
// ✅ GOOD: Small, focused interfaces. Classes implement only what they support.

public interface ICustomerInfo
{
    int Id { get; }
    string GetFullName();
    string GetEmail();
}

public interface IBankingCustomer : ICustomerInfo
{
    decimal GetBalance();
    Task TransferAsync(string toAccount, decimal amount);
}

public interface ILoanCustomer : ICustomerInfo
{
    Task<LoanEligibility> CheckLoanEligibilityAsync();
    Task<Loan> ApplyForLoanAsync(decimal amount, LoanType type);
}

public interface IInsuranceCustomer : ICustomerInfo
{
    Task PurchaseInsuranceAsync(InsuranceType type);
    Task<InsurancePolicy> GetInsurancePolicyAsync();
}

// Regular resident customer: uses all banking + loan + insurance
public class ResidentCustomer : IBankingCustomer, ILoanCustomer, IInsuranceCustomer
{
    public int Id { get; set; }
    public string GetFullName() => "Rajesh Kumar";
    public string GetEmail() => "rajesh@bank.com";
    public decimal GetBalance() => 150000m;
    public Task TransferAsync(string toAccount, decimal amount) => Task.CompletedTask;
    public Task<LoanEligibility> CheckLoanEligibilityAsync() => Task.FromResult(LoanEligibility.Eligible);
    public Task<Loan> ApplyForLoanAsync(decimal amount, LoanType type) => Task.FromResult(new Loan());
    public Task PurchaseInsuranceAsync(InsuranceType type) => Task.CompletedTask;
    public Task<InsurancePolicy> GetInsurancePolicyAsync() => Task.FromResult(new InsurancePolicy());
}

// NRI customer: only banking operations, no loans or insurance
public class NriCustomer : IBankingCustomer
{
    public int Id { get; set; }
    public string GetFullName() => "John NRI";
    public string GetEmail() => "john@nri.com";
    public decimal GetBalance() => 1000000m;
    public Task TransferAsync(string toAccount, decimal amount) => Task.CompletedTask;
    // No loan/insurance implementation needed – no fat interface!
}

// Services depend only on what they need:
public class LoanProcessor
{
    // Only accepts customers that support loans – NRI cannot be passed here
    public async Task ProcessLoan(ILoanCustomer customer, decimal amount)
    {
        var eligibility = await customer.CheckLoanEligibilityAsync();
        // ...
    }
}
```

---

## 9.6 D – Dependency Inversion Principle (DIP)

### Definition:
> "High-level modules should not depend on low-level modules. Both should depend on abstractions. Abstractions should not depend on details; details should depend on abstractions."

### Why It Exists:
High-level business logic should not be tightly coupled to low-level infrastructure (specific database, email provider). DIP makes it easy to swap implementations and write unit tests.

### Bad Example – Violating DIP:
```csharp
// ❌ BAD: High-level module (AccountService) directly depends on low-level module (SqlAccountRepository)
// Cannot swap repository without changing AccountService
// Cannot unit test AccountService without a real SQL Server
public class AccountService
{
    // Direct instantiation – tightly coupled!
    private readonly SqlAccountRepository _repository = new SqlAccountRepository(
        "Server=localhost;Database=BankingDb;...");

    // Direct instantiation of SMTP sender – tightly coupled!
    private readonly SmtpEmailSender _emailSender = new SmtpEmailSender("smtp.bank.com", 587);

    public async Task DepositAsync(string accountNumber, decimal amount)
    {
        var account = await _repository.GetByNumberAsync(accountNumber);
        account.Balance += amount;
        await _repository.SaveAsync(account);
        await _emailSender.SendAsync(account.Customer.Email, "Deposit Confirmation", $"₹{amount} deposited.");
    }
}
```

### Good Example – Applying DIP:
```csharp
// ✅ GOOD: AccountService depends on abstractions (interfaces), not concrete classes.

// Abstractions (the "contracts") – these change rarely
public interface IAccountRepository
{
    Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default);
    Task UpdateAsync(Account account, CancellationToken ct = default);
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

// High-level module depends ONLY on abstractions
public class AccountService : IAccountService
{
    private readonly IAccountRepository _repository;   // Abstraction
    private readonly IEmailSender _emailSender;        // Abstraction

    // Dependencies injected via constructor (DI Container provides the implementations)
    public AccountService(IAccountRepository repository, IEmailSender emailSender)
    {
        _repository  = repository;
        _emailSender = emailSender;
    }

    public async Task<Result<AccountDto>> DepositAsync(string accountNumber, decimal amount,
                                                        CancellationToken ct = default)
    {
        var account = await _repository.GetByAccountNumberAsync(accountNumber, ct);
        if (account is null) return Result<AccountDto>.Failure("Account not found.");

        account.Balance += amount;
        await _repository.UpdateAsync(account, ct);

        // Using the email abstraction – could be SMTP, SendGrid, or a mock in tests
        await _emailSender.SendAsync(
            account.Customer.Email,
            "Deposit Confirmation",
            $"₹{amount:N2} has been deposited. New balance: ₹{account.Balance:N2}.");

        return Result<AccountDto>.Success(MapToDto(account));
    }
}

// Low-level detail 1: SQL Server implementation
public class SqlAccountRepository : IAccountRepository
{
    private readonly BankingDbContext _context;
    public SqlAccountRepository(BankingDbContext context) => _context = context;

    public async Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default)
        => await _context.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, ct);

    public async Task UpdateAsync(Account account, CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// Low-level detail 2: SendGrid email (can be swapped without touching AccountService!)
public class SendGridEmailSender : IEmailSender
{
    private readonly ISendGridClient _sendGridClient;
    public SendGridEmailSender(ISendGridClient sendGridClient) => _sendGridClient = sendGridClient;

    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var message = MailHelper.CreateSingleEmail(/* ... */);
        await _sendGridClient.SendEmailAsync(message, ct);
    }
}

// In Program.cs – wire up implementations to abstractions
builder.Services.AddScoped<IAccountRepository, SqlAccountRepository>();
builder.Services.AddScoped<IEmailSender, SendGridEmailSender>();
builder.Services.AddScoped<IAccountService, AccountService>();

// In Unit Tests – swap with mock (without touching AccountService at all!)
var mockRepo = new Mock<IAccountRepository>();
var mockEmail = new Mock<IEmailSender>();
var service = new AccountService(mockRepo.Object, mockEmail.Object);
```

---

## 9.7 SOLID Principles – Cheatsheet

```text
┌─────┬───────────────────────────────────────────────────────────────────────┐
│     │ Violation Sign                  │ Fix                                 │
├─────┼────────────────────────────────┼──────────────────────────────────────┤
│ SRP │ Class does email + DB + PDF     │ Split into separate focused classes  │
│ OCP │ if/else chains for new types    │ Use interfaces + polymorphism        │
│ LSP │ Subclass throws NotImplemented  │ Use composition or smaller interfaces│
│ ISP │ Empty/throw interface methods   │ Split into smaller interfaces        │
│ DIP │ new ConcreteClass() in services │ Inject interfaces via constructor    │
└─────┴────────────────────────────────┴──────────────────────────────────────┘
```

---

## 9.8 Interview Questions (Phase 9)

**Beginner:**
1. What does SRP stand for and can you give an example of a class that violates it?
2. What is the Dependency Inversion Principle? How does ASP.NET Core's DI implement it?
3. What is wrong with having one large interface that all services implement?

**Intermediate:**
1. How does the Open/Closed Principle enable the use of design patterns like Strategy and Decorator?
2. Explain how you would refactor a `PaymentService` that handles Credit Card, Debit Card, and UPI to follow OCP.
3. What is the difference between Interface Segregation and Dependency Inversion?

**Senior/Architect:**
1. SOLID principles sometimes seem to conflict (e.g., applying SRP aggressively creates many small classes). How do you balance them in practice?
2. In a banking system, how does violating DIP make the system harder to test? How does DI solve this?
3. Give a real example from your experience where violating LSP caused a production bug.

---

> Phase 9 Complete. Continue to Phase 10.
