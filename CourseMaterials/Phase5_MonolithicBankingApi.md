# Mastering ASP.NET Core Web API
## PHASE 5 – Building a Complete Monolithic Banking API

> **Principal Architect's Note:** This is the phase where everything comes together. We will build a production-quality monolithic Banking API with proper layering: Controller → Service → Repository → Database. Every module follows the same pattern, which is how real enterprise teams build software. This is the foundation before we graduate to Clean Architecture and Microservices.

---

## 5.1 Architecture Overview

### What is a Monolith?
A monolith is a single deployable unit where all the application logic lives in one process. Despite the buzz around microservices, most successful companies (including early Uber, Airbnb, Netflix) started as monoliths and extracted services as needed.

### Why Start with a Monolith?
- Simpler deployment and debugging
- Easier database transactions (no distributed transactions)
- Lower infrastructure cost
- Faster initial development
- You can always decompose later (but don't prematurely optimize)

### The N-Layer Architecture:
```text
┌──────────────────────────────────────────────────────────────────────┐
│                        CLIENT (Browser / Mobile)                      │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │ HTTP Request
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                     PRESENTATION LAYER (Controllers)                  │
│  - Receives HTTP requests                                             │
│  - Validates input (DataAnnotations / FluentValidation)              │
│  - Maps DTOs ↔ service calls                                         │
│  - Returns HTTP responses (200, 201, 400, 404, 500)                  │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                     SERVICE LAYER (Business Logic)                    │
│  - Contains ALL business rules (no DB access here)                   │
│  - Orchestrates calls to repositories and external services          │
│  - Transaction management                                            │
│  - Exception handling and logging                                    │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                    REPOSITORY LAYER (Data Access)                     │
│  - ONLY knows about the database                                     │
│  - No business logic                                                 │
│  - Uses EF Core / Dapper                                             │
│  - Returns domain entities                                           │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                      DATABASE (SQL Server)                            │
│  - Customers, Accounts, Transactions, Loans, etc.                    │
└──────────────────────────────────────────────────────────────────────┘
```

---

## 5.2 Project Setup

```powershell
# Create the solution
dotnet new sln -n BankingApi -o "d:\swaroop\netcoreapi\CourseProjects\Phase5_MonolithicBanking"

cd "d:\swaroop\netcoreapi\CourseProjects\Phase5_MonolithicBanking"

# Create the main Web API project
dotnet new webapi -n BankingApi.Web --framework net8.0 --use-controllers

# Create the shared class library (models, DTOs, interfaces)
dotnet new classlib -n BankingApi.Core --framework net8.0

# Create the infrastructure layer (EF Core, repositories)
dotnet new classlib -n BankingApi.Infrastructure --framework net8.0

# Add all projects to the solution
dotnet sln add BankingApi.Web/BankingApi.Web.csproj
dotnet sln add BankingApi.Core/BankingApi.Core.csproj
dotnet sln add BankingApi.Infrastructure/BankingApi.Infrastructure.csproj

# Add project references
dotnet add BankingApi.Web/BankingApi.Web.csproj reference BankingApi.Core/BankingApi.Core.csproj
dotnet add BankingApi.Web/BankingApi.Web.csproj reference BankingApi.Infrastructure/BankingApi.Infrastructure.csproj
dotnet add BankingApi.Infrastructure/BankingApi.Infrastructure.csproj reference BankingApi.Core/BankingApi.Core.csproj
```

### Final Folder Structure:
```text
Phase5_MonolithicBanking/
├── BankingApi.Web/                     ← API Layer
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── CustomersController.cs
│   │   ├── AccountsController.cs
│   │   ├── TransactionsController.cs
│   │   ├── LoansController.cs
│   │   └── BranchesController.cs
│   ├── Middleware/
│   │   └── GlobalExceptionMiddleware.cs
│   ├── appsettings.json
│   └── Program.cs
│
├── BankingApi.Core/                    ← Domain + Interfaces
│   ├── Entities/
│   │   ├── Customer.cs
│   │   ├── Account.cs
│   │   ├── Transaction.cs
│   │   ├── Loan.cs
│   │   └── Branch.cs
│   ├── DTOs/
│   │   ├── CustomerDtos.cs
│   │   ├── AccountDtos.cs
│   │   └── TransactionDtos.cs
│   ├── Interfaces/
│   │   ├── Repositories/
│   │   │   ├── ICustomerRepository.cs
│   │   │   └── IAccountRepository.cs
│   │   └── Services/
│   │       ├── ICustomerService.cs
│   │       └── IAccountService.cs
│   ├── Enums/
│   │   ├── AccountType.cs
│   │   └── TransactionType.cs
│   └── Common/
│       ├── Result.cs
│       └── PagedResult.cs
│
└── BankingApi.Infrastructure/          ← Data Access
    ├── Data/
    │   └── BankingDbContext.cs
    ├── Repositories/
    │   ├── CustomerRepository.cs
    │   └── AccountRepository.cs
    └── Services/
        ├── CustomerService.cs
        └── AccountService.cs
```

---

## 5.3 Domain Entities

### BankingApi.Core/Entities/Customer.cs
```csharp
namespace BankingApi.Core.Entities;

/// <summary>
/// Represents a bank customer. This is the domain entity stored in SQL Server.
/// </summary>
public class Customer
{
    public int Id { get; set; }

    // NRT (Nullable Reference Types) enabled – non-null by default
    public string CustomerNumber { get; set; } = string.Empty; // e.g., CUST-0001
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;      // Aadhaar / PAN
    public string Address { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation property – a customer can have multiple accounts
    public ICollection<Account> Accounts { get; set; } = new List<Account>();

    // Computed – not mapped to DB
    public string FullName => $"{FirstName} {LastName}";

    // Computed – age from date of birth
    public int Age => DateTime.UtcNow.Year - DateOfBirth.Year;
}
```

### BankingApi.Core/Entities/Account.cs
```csharp
using BankingApi.Core.Enums;

namespace BankingApi.Core.Entities;

public class Account
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = string.Empty;  // e.g., ACC-00001
    public AccountType AccountType { get; set; }
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "INR";
    public decimal InterestRate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }

    // Foreign key relationship
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;  // null! tells compiler this is set by EF Core

    // Navigation property
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
```

### BankingApi.Core/Entities/Transaction.cs
```csharp
using BankingApi.Core.Enums;

namespace BankingApi.Core.Entities;

public class Transaction
{
    public int Id { get; set; }
    public string TransactionReference { get; set; } = string.Empty;
    public TransactionType TransactionType { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfterTransaction { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Completed";

    // Foreign key
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
}
```

### BankingApi.Core/Enums/AccountType.cs
```csharp
namespace BankingApi.Core.Enums;

public enum AccountType
{
    Savings = 1,
    Current = 2,
    FixedDeposit = 3,
    RecurringDeposit = 4
}

public enum TransactionType
{
    Deposit = 1,
    Withdrawal = 2,
    Transfer = 3,
    InterestCredit = 4,
    FeeDebit = 5
}
```

---

## 5.4 Common Result Pattern

The Result pattern wraps service return values, eliminating exceptions for expected failures.

### BankingApi.Core/Common/Result.cs
```csharp
namespace BankingApi.Core.Common;

/// <summary>
/// A discriminated union representing either a success value or an error.
/// Use this instead of throwing exceptions for expected business rule failures.
/// </summary>
public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public T? Value { get; private set; }
    public string? Error { get; private set; }
    public string? ErrorCode { get; private set; }

    private Result() { }

    public static Result<T> Success(T value)
        => new() { IsSuccess = true, Value = value };

    public static Result<T> Failure(string error, string? errorCode = null)
        => new() { IsSuccess = false, Error = error, ErrorCode = errorCode };
}

/// <summary>
/// Non-generic result for void operations.
/// </summary>
public class Result
{
    public bool IsSuccess { get; private set; }
    public string? Error { get; private set; }
    public string? ErrorCode { get; private set; }

    private Result() { }

    public static Result Success() => new() { IsSuccess = true };

    public static Result Failure(string error, string? errorCode = null)
        => new() { IsSuccess = false, Error = error, ErrorCode = errorCode };
}
```

### BankingApi.Core/Common/PagedResult.cs
```csharp
namespace BankingApi.Core.Common;

/// <summary>
/// Wraps paginated results for list endpoints.
/// </summary>
public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
```

---

## 5.5 DTOs

### BankingApi.Core/DTOs/CustomerDtos.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace BankingApi.Core.DTOs;

// ─── Response DTOs ─────────────────────────────────────────────────────────

public record CustomerDto(
    int Id,
    string CustomerNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    bool IsActive,
    DateTime CreatedAt);

public record CustomerDetailDto(
    int Id,
    string CustomerNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    string NationalId,
    string Address,
    DateTime DateOfBirth,
    int Age,
    bool IsActive,
    DateTime CreatedAt,
    IEnumerable<AccountSummaryDto> Accounts);

public record AccountSummaryDto(
    int Id,
    string AccountNumber,
    string AccountType,
    decimal Balance,
    string Currency);

// ─── Request DTOs ──────────────────────────────────────────────────────────

public class CreateCustomerRequest
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public string NationalId { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }
}

public class UpdateCustomerRequest
{
    [Phone]
    public string? PhoneNumber { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    public string? Address { get; set; }
}
```

### BankingApi.Core/DTOs/AccountDtos.cs
```csharp
using System.ComponentModel.DataAnnotations;
using BankingApi.Core.Enums;

namespace BankingApi.Core.DTOs;

public record AccountDto(
    int Id,
    string AccountNumber,
    string AccountType,
    decimal Balance,
    string Currency,
    decimal InterestRate,
    bool IsActive,
    DateTime OpenedAt,
    string CustomerName);

public class OpenAccountRequest
{
    [Required]
    public int CustomerId { get; set; }

    [Required]
    public AccountType AccountType { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Initial deposit must be positive.")]
    public decimal InitialDeposit { get; set; }

    public string Currency { get; set; } = "INR";
}

public class DepositRequest
{
    [Required]
    [Range(1, 10_000_000, ErrorMessage = "Deposit amount must be between 1 and 10,000,000.")]
    public decimal Amount { get; set; }

    public string? Description { get; set; }
}

public class WithdrawalRequest
{
    [Required]
    [Range(1, 10_000_000, ErrorMessage = "Withdrawal amount must be between 1 and 10,000,000.")]
    public decimal Amount { get; set; }

    public string? Description { get; set; }
}

public class TransferRequest
{
    [Required]
    public string ToAccountNumber { get; set; } = string.Empty;

    [Required]
    [Range(1, 10_000_000)]
    public decimal Amount { get; set; }

    public string? Description { get; set; }
}
```

---

## 5.6 Repository Interfaces

### BankingApi.Core/Interfaces/Repositories/ICustomerRepository.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.Entities;

namespace BankingApi.Core.Interfaces.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Customer?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<Customer?> GetByCustomerNumberAsync(string customerNumber, CancellationToken ct = default);
    Task<PagedResult<Customer>> GetAllAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Customer> AddAsync(Customer customer, CancellationToken ct = default);
    Task UpdateAsync(Customer customer, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
}
```

### BankingApi.Core/Interfaces/Repositories/IAccountRepository.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.Entities;

namespace BankingApi.Core.Interfaces.Repositories;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken ct = default);
    Task<IEnumerable<Account>> GetByCustomerIdAsync(int customerId, CancellationToken ct = default);
    Task<Account> AddAsync(Account account, CancellationToken ct = default);
    Task UpdateAsync(Account account, CancellationToken ct = default);
}
```

---

## 5.7 Service Interfaces

### BankingApi.Core/Interfaces/Services/ICustomerService.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.DTOs;

namespace BankingApi.Core.Interfaces.Services;

public interface ICustomerService
{
    Task<Result<PagedResult<CustomerDto>>> GetAllCustomersAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Result<CustomerDetailDto>> GetCustomerByIdAsync(int id, CancellationToken ct = default);
    Task<Result<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default);
    Task<Result<CustomerDto>> UpdateCustomerAsync(int id, UpdateCustomerRequest request, CancellationToken ct = default);
    Task<Result> DeactivateCustomerAsync(int id, CancellationToken ct = default);
}
```

### BankingApi.Core/Interfaces/Services/IAccountService.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.DTOs;

namespace BankingApi.Core.Interfaces.Services;

public interface IAccountService
{
    Task<Result<AccountDto>> GetAccountByNumberAsync(string accountNumber, CancellationToken ct = default);
    Task<Result<IEnumerable<AccountDto>>> GetAccountsByCustomerIdAsync(int customerId, CancellationToken ct = default);
    Task<Result<AccountDto>> OpenAccountAsync(OpenAccountRequest request, CancellationToken ct = default);
    Task<Result<AccountDto>> DepositAsync(string accountNumber, DepositRequest request, CancellationToken ct = default);
    Task<Result<AccountDto>> WithdrawAsync(string accountNumber, WithdrawalRequest request, CancellationToken ct = default);
    Task<Result> TransferAsync(string fromAccountNumber, TransferRequest request, CancellationToken ct = default);
}
```

---

## 5.8 EF Core DbContext

### BankingApi.Infrastructure/Data/BankingDbContext.cs
```csharp
using BankingApi.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BankingApi.Infrastructure.Data;

public class BankingDbContext : DbContext
{
    public BankingDbContext(DbContextOptions<BankingDbContext> options) : base(options) { }

    // DbSets represent database tables
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ─── Customer Configuration ───────────────────────────────────────
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityColumn();

            entity.Property(e => e.CustomerNumber)
                  .IsRequired()
                  .HasMaxLength(20);
            entity.HasIndex(e => e.CustomerNumber).IsUnique();

            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Email).IsUnique();

            entity.Property(e => e.PhoneNumber).HasMaxLength(15);
            entity.Property(e => e.NationalId).HasMaxLength(20);
            entity.Property(e => e.Address).HasMaxLength(500);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Ignore computed property (not mapped to a DB column)
            entity.Ignore(e => e.FullName);
            entity.Ignore(e => e.Age);
        });

        // ─── Account Configuration ────────────────────────────────────────
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.AccountNumber).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.AccountNumber).IsUnique();

            entity.Property(e => e.Balance)
                  .HasColumnType("decimal(18,2)");

            entity.Property(e => e.InterestRate)
                  .HasColumnType("decimal(5,2)");

            entity.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("INR");

            entity.Property(e => e.OpenedAt).HasDefaultValueSql("GETUTCDATE()");

            // Relationship: Account belongs to one Customer
            entity.HasOne(e => e.Customer)
                  .WithMany(c => c.Accounts)
                  .HasForeignKey(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict); // Don't cascade delete accounts when customer deleted
        });

        // ─── Transaction Configuration ────────────────────────────────────
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TransactionReference).IsRequired().HasMaxLength(30);
            entity.HasIndex(e => e.TransactionReference).IsUnique();

            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.BalanceAfterTransaction).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Description).HasMaxLength(500);

            entity.Property(e => e.TransactionDate).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.Account)
                  .WithMany(a => a.Transactions)
                  .HasForeignKey(e => e.AccountId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ─── Seed Data ────────────────────────────────────────────────────
        modelBuilder.Entity<Customer>().HasData(
            new Customer
            {
                Id = 1, CustomerNumber = "CUST-0001",
                FirstName = "Rajesh", LastName = "Kumar",
                Email = "rajesh.kumar@bank.com", PhoneNumber = "9876543210",
                NationalId = "ABCDE1234F", Address = "123, MG Road, Bengaluru",
                DateOfBirth = new DateTime(1985, 5, 20), IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1)
            }
        );
    }
}
```

---

## 5.9 Repository Implementation

### BankingApi.Infrastructure/Repositories/CustomerRepository.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.Entities;
using BankingApi.Core.Interfaces.Repositories;
using BankingApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BankingApi.Infrastructure.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly BankingDbContext _context;

    public CustomerRepository(BankingDbContext context)
    {
        _context = context;
    }

    public async Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        // Include() eagerly loads the related Accounts navigation property.
        // Without this, Accounts would be null (no lazy loading in EF Core by default).
        return await _context.Customers
            .Include(c => c.Accounts)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Customer?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        return await _context.Customers
            .FirstOrDefaultAsync(c => c.Email == email.ToLower(), ct);
    }

    public async Task<Customer?> GetByCustomerNumberAsync(string customerNumber, CancellationToken ct = default)
    {
        return await _context.Customers
            .FirstOrDefaultAsync(c => c.CustomerNumber == customerNumber, ct);
    }

    public async Task<PagedResult<Customer>> GetAllAsync(int page, int pageSize, CancellationToken ct = default)
    {
        // AsNoTracking() = read-only query. EF Core won't track these entities.
        // Use for read-only endpoints – significantly improves performance.
        var query = _context.Customers.AsNoTracking().Where(c => c.IsActive);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Skip((page - 1) * pageSize)   // Skip pages before current
            .Take(pageSize)                 // Take only current page
            .ToListAsync(ct);

        return new PagedResult<Customer>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<Customer> AddAsync(Customer customer, CancellationToken ct = default)
    {
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(ct);  // Commits to DB
        return customer;
    }

    public async Task UpdateAsync(Customer customer, CancellationToken ct = default)
    {
        // EF Core tracks changes automatically for tracked entities.
        // Just call SaveChangesAsync() to persist changes.
        customer.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
    {
        return await _context.Customers.AnyAsync(c => c.Id == id, ct);
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        return await _context.Customers.AnyAsync(c => c.Email == email.ToLower(), ct);
    }
}
```

---

## 5.10 Service Implementation

### BankingApi.Infrastructure/Services/CustomerService.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.DTOs;
using BankingApi.Core.Entities;
using BankingApi.Core.Interfaces.Repositories;
using BankingApi.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace BankingApi.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ILogger<CustomerService> _logger;
    private static int _customerCounter = 1; // In production, use a DB sequence.

    public CustomerService(ICustomerRepository customerRepository,
                           ILogger<CustomerService> logger)
    {
        _customerRepository = customerRepository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<CustomerDto>>> GetAllCustomersAsync(
        int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var pagedCustomers = await _customerRepository.GetAllAsync(page, pageSize, ct);

        var dtoPage = new PagedResult<CustomerDto>
        {
            Items = pagedCustomers.Items.Select(MapToDto),
            TotalCount = pagedCustomers.TotalCount,
            Page = pagedCustomers.Page,
            PageSize = pagedCustomers.PageSize
        };

        return Result<PagedResult<CustomerDto>>.Success(dtoPage);
    }

    public async Task<Result<CustomerDetailDto>> GetCustomerByIdAsync(int id, CancellationToken ct = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, ct);

        if (customer is null)
        {
            _logger.LogWarning("Customer {CustomerId} not found", id);
            return Result<CustomerDetailDto>.Failure($"Customer with Id {id} was not found.", "CUSTOMER_NOT_FOUND");
        }

        return Result<CustomerDetailDto>.Success(MapToDetailDto(customer));
    }

    public async Task<Result<CustomerDto>> CreateCustomerAsync(
        CreateCustomerRequest request, CancellationToken ct = default)
    {
        // Business rule: Email must be unique
        if (await _customerRepository.EmailExistsAsync(request.Email, ct))
        {
            _logger.LogWarning("Attempt to create customer with duplicate email: {Email}", request.Email);
            return Result<CustomerDto>.Failure(
                $"A customer with email '{request.Email}' already exists.", "DUPLICATE_EMAIL");
        }

        // Business rule: Must be at least 18 years old
        var age = DateTime.UtcNow.Year - request.DateOfBirth.Year;
        if (age < 18)
            return Result<CustomerDto>.Failure("Customer must be at least 18 years old.", "UNDERAGE");

        var customer = new Customer
        {
            CustomerNumber = GenerateCustomerNumber(),
            FirstName     = request.FirstName.Trim(),
            LastName      = request.LastName.Trim(),
            Email         = request.Email.ToLower().Trim(),
            PhoneNumber   = request.PhoneNumber,
            NationalId    = request.NationalId,
            Address       = request.Address,
            DateOfBirth   = request.DateOfBirth,
            IsActive      = true,
            CreatedAt     = DateTime.UtcNow
        };

        var created = await _customerRepository.AddAsync(customer, ct);
        _logger.LogInformation("Customer created: {CustomerNumber} (Id: {CustomerId})",
            created.CustomerNumber, created.Id);

        return Result<CustomerDto>.Success(MapToDto(created));
    }

    public async Task<Result<CustomerDto>> UpdateCustomerAsync(
        int id, UpdateCustomerRequest request, CancellationToken ct = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, ct);

        if (customer is null)
            return Result<CustomerDto>.Failure($"Customer {id} not found.", "CUSTOMER_NOT_FOUND");

        // Only update fields that were provided (PATCH-like behavior)
        if (request.PhoneNumber is not null) customer.PhoneNumber = request.PhoneNumber;
        if (request.Email is not null)
        {
            if (await _customerRepository.EmailExistsAsync(request.Email, ct))
                return Result<CustomerDto>.Failure("Email already in use.", "DUPLICATE_EMAIL");
            customer.Email = request.Email.ToLower().Trim();
        }
        if (request.Address is not null) customer.Address = request.Address;

        await _customerRepository.UpdateAsync(customer, ct);
        _logger.LogInformation("Customer {CustomerId} updated", id);

        return Result<CustomerDto>.Success(MapToDto(customer));
    }

    public async Task<Result> DeactivateCustomerAsync(int id, CancellationToken ct = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, ct);

        if (customer is null)
            return Result.Failure($"Customer {id} not found.", "CUSTOMER_NOT_FOUND");

        // Business rule: Cannot deactivate a customer with active accounts that have balance
        if (customer.Accounts.Any(a => a.IsActive && a.Balance > 0))
            return Result.Failure(
                "Cannot deactivate customer. Close all accounts with remaining balance first.",
                "ACTIVE_ACCOUNTS_WITH_BALANCE");

        customer.IsActive = false;
        await _customerRepository.UpdateAsync(customer, ct);
        _logger.LogInformation("Customer {CustomerId} deactivated", id);

        return Result.Success();
    }

    // ─── Private Mapping Methods ──────────────────────────────────────────

    private static CustomerDto MapToDto(Customer c) => new(
        c.Id, c.CustomerNumber, c.FullName, c.Email, c.PhoneNumber, c.IsActive, c.CreatedAt);

    private static CustomerDetailDto MapToDetailDto(Customer c) => new(
        c.Id, c.CustomerNumber, c.FullName, c.Email, c.PhoneNumber, c.NationalId,
        c.Address, c.DateOfBirth, c.Age, c.IsActive, c.CreatedAt,
        c.Accounts.Select(a => new AccountSummaryDto(
            a.Id, a.AccountNumber, a.AccountType.ToString(), a.Balance, a.Currency)));

    private static string GenerateCustomerNumber()
        => $"CUST-{_customerCounter++:D6}";
}
```

---

## 5.11 Account Service (with Transactions)

### BankingApi.Infrastructure/Services/AccountService.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.DTOs;
using BankingApi.Core.Entities;
using BankingApi.Core.Enums;
using BankingApi.Core.Interfaces.Repositories;
using BankingApi.Core.Interfaces.Services;
using BankingApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BankingApi.Infrastructure.Services;

public class AccountService : IAccountService
{
    private readonly IAccountRepository _accountRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly BankingDbContext _context;  // For transaction management
    private readonly ILogger<AccountService> _logger;
    private static int _accountCounter = 1;

    public AccountService(
        IAccountRepository accountRepository,
        ICustomerRepository customerRepository,
        BankingDbContext context,
        ILogger<AccountService> logger)
    {
        _accountRepository = accountRepository;
        _customerRepository = customerRepository;
        _context = context;
        _logger = logger;
    }

    public async Task<Result<AccountDto>> OpenAccountAsync(
        OpenAccountRequest request, CancellationToken ct = default)
    {
        // Validate customer exists
        if (!await _customerRepository.ExistsAsync(request.CustomerId, ct))
            return Result<AccountDto>.Failure("Customer not found.", "CUSTOMER_NOT_FOUND");

        // Business rule: Minimum initial deposit
        var minimumDeposit = request.AccountType switch
        {
            AccountType.Savings => 500m,
            AccountType.Current => 5000m,
            AccountType.FixedDeposit => 10000m,
            _ => 100m
        };

        if (request.InitialDeposit < minimumDeposit)
            return Result<AccountDto>.Failure(
                $"Minimum initial deposit for {request.AccountType} account is {minimumDeposit:C}.",
                "INSUFFICIENT_INITIAL_DEPOSIT");

        // Interest rates by account type
        var interestRate = request.AccountType switch
        {
            AccountType.Savings => 3.5m,
            AccountType.Current => 0m,
            AccountType.FixedDeposit => 6.5m,
            _ => 2.0m
        };

        var account = new Account
        {
            AccountNumber = GenerateAccountNumber(),
            AccountType   = request.AccountType,
            Balance       = request.InitialDeposit,
            Currency      = request.Currency,
            InterestRate  = interestRate,
            CustomerId    = request.CustomerId,
            IsActive      = true,
            OpenedAt      = DateTime.UtcNow
        };

        var created = await _accountRepository.AddAsync(account, ct);
        _logger.LogInformation("Account {AccountNumber} opened for Customer {CustomerId}",
            created.AccountNumber, request.CustomerId);

        return Result<AccountDto>.Success(MapToDto(created));
    }

    public async Task<Result<AccountDto>> DepositAsync(
        string accountNumber, DepositRequest request, CancellationToken ct = default)
    {
        // Begin a DB transaction to ensure atomicity.
        // If any step fails, the transaction is rolled back.
        using var transaction = await _context.Database.BeginTransactionAsync(ct);

        try
        {
            var account = await _accountRepository.GetByAccountNumberAsync(accountNumber, ct);

            if (account is null)
                return Result<AccountDto>.Failure("Account not found.", "ACCOUNT_NOT_FOUND");

            if (!account.IsActive)
                return Result<AccountDto>.Failure("Account is not active.", "ACCOUNT_INACTIVE");

            // Credit the account
            account.Balance += request.Amount;

            // Record the transaction in history
            var txn = new Transaction
            {
                TransactionReference    = GenerateTxnReference(),
                TransactionType         = TransactionType.Deposit,
                Amount                  = request.Amount,
                BalanceAfterTransaction = account.Balance,
                Description             = request.Description ?? "Deposit",
                AccountId               = account.Id,
                TransactionDate         = DateTime.UtcNow
            };

            _context.Transactions.Add(txn);
            await _accountRepository.UpdateAsync(account, ct);

            await transaction.CommitAsync(ct);

            _logger.LogInformation("Deposit of {Amount} to {AccountNumber}. New balance: {Balance}",
                request.Amount, accountNumber, account.Balance);

            return Result<AccountDto>.Success(MapToDto(account));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            _logger.LogError(ex, "Deposit failed for account {AccountNumber}", accountNumber);
            throw;
        }
    }

    public async Task<Result<AccountDto>> WithdrawAsync(
        string accountNumber, WithdrawalRequest request, CancellationToken ct = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(ct);

        try
        {
            var account = await _accountRepository.GetByAccountNumberAsync(accountNumber, ct);

            if (account is null)
                return Result<AccountDto>.Failure("Account not found.", "ACCOUNT_NOT_FOUND");

            if (!account.IsActive)
                return Result<AccountDto>.Failure("Account is not active.", "ACCOUNT_INACTIVE");

            // Business rule: Insufficient funds
            if (account.Balance < request.Amount)
                return Result<AccountDto>.Failure(
                    $"Insufficient funds. Available balance: {account.Balance:C}.",
                    "INSUFFICIENT_FUNDS");

            // Business rule: Savings account minimum balance
            var minimumBalance = account.AccountType == AccountType.Savings ? 500m : 0m;
            if (account.Balance - request.Amount < minimumBalance)
                return Result<AccountDto>.Failure(
                    $"Withdrawal would breach minimum balance of {minimumBalance:C}.",
                    "MINIMUM_BALANCE_BREACH");

            account.Balance -= request.Amount;

            var txn = new Transaction
            {
                TransactionReference    = GenerateTxnReference(),
                TransactionType         = TransactionType.Withdrawal,
                Amount                  = request.Amount,
                BalanceAfterTransaction = account.Balance,
                Description             = request.Description ?? "Withdrawal",
                AccountId               = account.Id
            };

            _context.Transactions.Add(txn);
            await _accountRepository.UpdateAsync(account, ct);
            await transaction.CommitAsync(ct);

            return Result<AccountDto>.Success(MapToDto(account));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            _logger.LogError(ex, "Withdrawal failed for account {AccountNumber}", accountNumber);
            throw;
        }
    }

    public async Task<Result> TransferAsync(
        string fromAccountNumber, TransferRequest request, CancellationToken ct = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(ct);

        try
        {
            var fromAccount = await _accountRepository.GetByAccountNumberAsync(fromAccountNumber, ct);
            var toAccount = await _accountRepository.GetByAccountNumberAsync(request.ToAccountNumber, ct);

            if (fromAccount is null)
                return Result.Failure("Source account not found.", "SOURCE_ACCOUNT_NOT_FOUND");
            if (toAccount is null)
                return Result.Failure("Destination account not found.", "DEST_ACCOUNT_NOT_FOUND");
            if (!fromAccount.IsActive || !toAccount.IsActive)
                return Result.Failure("One or both accounts are inactive.", "ACCOUNT_INACTIVE");
            if (fromAccount.Balance < request.Amount)
                return Result.Failure("Insufficient funds.", "INSUFFICIENT_FUNDS");

            var txnRef = GenerateTxnReference();

            fromAccount.Balance -= request.Amount;
            toAccount.Balance   += request.Amount;

            var debitTxn = new Transaction
            {
                TransactionReference    = txnRef,
                TransactionType         = TransactionType.Transfer,
                Amount                  = request.Amount,
                BalanceAfterTransaction = fromAccount.Balance,
                Description             = $"Transfer to {toAccount.AccountNumber}: {request.Description}",
                AccountId               = fromAccount.Id
            };

            var creditTxn = new Transaction
            {
                TransactionReference    = $"{txnRef}-C",
                TransactionType         = TransactionType.Transfer,
                Amount                  = request.Amount,
                BalanceAfterTransaction = toAccount.Balance,
                Description             = $"Transfer from {fromAccount.AccountNumber}: {request.Description}",
                AccountId               = toAccount.Id
            };

            _context.Transactions.AddRange(debitTxn, creditTxn);
            await _accountRepository.UpdateAsync(fromAccount, ct);
            await _accountRepository.UpdateAsync(toAccount, ct);
            await transaction.CommitAsync(ct);

            _logger.LogInformation("Transfer of {Amount} from {From} to {To} completed",
                request.Amount, fromAccountNumber, request.ToAccountNumber);

            return Result.Success();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            _logger.LogError(ex, "Transfer failed from {From}", fromAccountNumber);
            throw;
        }
    }

    // ... GetAccountByNumberAsync and GetAccountsByCustomerIdAsync omitted for brevity

    private static AccountDto MapToDto(Account a) => new(
        a.Id, a.AccountNumber, a.AccountType.ToString(), a.Balance,
        a.Currency, a.InterestRate, a.IsActive, a.OpenedAt,
        a.Customer?.FullName ?? "N/A");

    private static string GenerateAccountNumber() => $"ACC-{_accountCounter++:D6}";
    private static string GenerateTxnReference()
        => $"TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..8].ToUpper()}";
}
```

---

## 5.12 Controller Implementation

### BankingApi.Web/Controllers/CustomersController.cs
```csharp
using BankingApi.Core.Common;
using BankingApi.Core.DTOs;
using BankingApi.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankingApi.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(ICustomerService customerService,
                               ILogger<CustomersController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _customerService.GetAllCustomersAsync(page, pageSize, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpGet("{id:int}", Name = "GetCustomerById")]
    [ProducesResponseType(typeof(CustomerDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await _customerService.GetCustomerByIdAsync(id, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(new { result.Error, result.ErrorCode });
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request,
                                            CancellationToken ct = default)
    {
        var result = await _customerService.CreateCustomerAsync(request, ct);

        if (!result.IsSuccess)
            return BadRequest(new { result.Error, result.ErrorCode });

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update([FromRoute] int id,
                                            [FromBody] UpdateCustomerRequest request,
                                            CancellationToken ct = default)
    {
        var result = await _customerService.UpdateCustomerAsync(id, request, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(new { result.Error, result.ErrorCode });
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Deactivate([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await _customerService.DeactivateCustomerAsync(id, ct);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(new { result.Error, result.ErrorCode });
    }
}
```

### BankingApi.Web/Controllers/AccountsController.cs
```csharp
using BankingApi.Core.DTOs;
using BankingApi.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankingApi.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;

    public AccountsController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet("{accountNumber}")]
    public async Task<IActionResult> GetAccount([FromRoute] string accountNumber, CancellationToken ct = default)
    {
        var result = await _accountService.GetAccountByNumberAsync(accountNumber, ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(result.Error);
    }

    [HttpPost]
    public async Task<IActionResult> OpenAccount([FromBody] OpenAccountRequest request, CancellationToken ct = default)
    {
        var result = await _accountService.OpenAccountAsync(request, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error, result.ErrorCode });
    }

    [HttpPost("{accountNumber}/deposit")]
    public async Task<IActionResult> Deposit([FromRoute] string accountNumber,
                                             [FromBody] DepositRequest request,
                                             CancellationToken ct = default)
    {
        var result = await _accountService.DepositAsync(accountNumber, request, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error, result.ErrorCode });
    }

    [HttpPost("{accountNumber}/withdraw")]
    public async Task<IActionResult> Withdraw([FromRoute] string accountNumber,
                                              [FromBody] WithdrawalRequest request,
                                              CancellationToken ct = default)
    {
        var result = await _accountService.WithdrawAsync(accountNumber, request, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error, result.ErrorCode });
    }

    [HttpPost("{accountNumber}/transfer")]
    public async Task<IActionResult> Transfer([FromRoute] string accountNumber,
                                              [FromBody] TransferRequest request,
                                              CancellationToken ct = default)
    {
        var result = await _accountService.TransferAsync(accountNumber, request, ct);
        return result.IsSuccess ? NoContent() : BadRequest(new { result.Error, result.ErrorCode });
    }
}
```

---

## 5.13 Program.cs – Dependency Registration

```csharp
using BankingApi.Core.Interfaces.Repositories;
using BankingApi.Core.Interfaces.Services;
using BankingApi.Infrastructure.Data;
using BankingApi.Infrastructure.Repositories;
using BankingApi.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ─── Database ─────────────────────────────────────────────────────────────
builder.Services.AddDbContext<BankingDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        }));

// ─── Repositories ─────────────────────────────────────────────────────────
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();

// ─── Services ─────────────────────────────────────────────────────────────
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IAccountService, AccountService>();

// ─── API ──────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Monolithic Banking API",
        Version = "v1",
        Description = "A complete banking API demonstrating enterprise patterns."
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Apply migrations automatically in development
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<BankingDbContext>();
    await db.Database.MigrateAsync();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

---

## 5.14 Database Migrations

```powershell
# From the solution root:
cd "d:\swaroop\netcoreapi\CourseProjects\Phase5_MonolithicBanking"

# Install EF Core CLI tools
dotnet tool install --global dotnet-ef

# Add the EF Core packages to Infrastructure
dotnet add BankingApi.Infrastructure/BankingApi.Infrastructure.csproj package Microsoft.EntityFrameworkCore.SqlServer
dotnet add BankingApi.Infrastructure/BankingApi.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Tools

# Create the initial migration
# --project = where DbContext is  --startup-project = where Program.cs is
dotnet ef migrations add InitialCreate \
  --project BankingApi.Infrastructure \
  --startup-project BankingApi.Web

# Apply migrations to the database
dotnet ef database update \
  --project BankingApi.Infrastructure \
  --startup-project BankingApi.Web
```

---

## 5.15 Interview Questions (Phase 5)

**Beginner:**
1. What is the difference between an Entity and a DTO?
2. What is the Repository Pattern?
3. Why do we separate services from controllers?

**Intermediate:**
1. Why do we use the Result pattern instead of throwing exceptions for business rule violations?
2. How does the service layer enforce business rules independently of the transport layer (HTTP)?
3. What is the difference between `SaveChangesAsync()` in EF Core and a database transaction?

**Senior/Architect:**
1. How would you handle distributed transactions in a banking system where accounts might live in different databases?
2. What are the trade-offs of a monolith vs. microservices for a banking application?
3. Explain how you would implement the Idempotency Key pattern for the transfer endpoint to prevent double debits.

---

> Phase 5 Complete. Continue to Phase 6.
