# Mastering ASP.NET Core Web API
## PHASE 11 – Clean Architecture: Building Maintainable Enterprise Systems

> **Principal Architect's Note:** Clean Architecture (by Robert C. Martin) is the gold standard for organizing enterprise .NET applications. It solves the most common long-term problem in software: the architecture that was clean and fast to develop initially becomes a "big ball of mud" that nobody can maintain after 2 years. Clean Architecture prevents this by enforcing strict dependency rules.

---

## 11.1 What Is Clean Architecture and Why Does It Exist?

### The Problem It Solves:
In a typical layered architecture (Controller → Service → Repository), the business logic ends up depending on EF Core, SQL Server, and ASP.NET Core. When you want to:
- Switch from SQL Server to PostgreSQL → you must rewrite the service layer
- Switch from ASP.NET Core to gRPC → you must rewrite everything
- Unit test the business logic → you need an actual database

Clean Architecture solves this by making the business domain completely independent of frameworks, databases, and delivery mechanisms.

### The Dependency Rule (the core principle):
> **Dependencies ALWAYS point inward. Outer layers know about inner layers. Inner layers know NOTHING about outer layers.**

```text
┌────────────────────────────────────────────────────────────────────────────┐
│                        CLEAN ARCHITECTURE LAYERS                           │
│                                                                            │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │                    PRESENTATION LAYER (Web API)                     │   │
│  │  Controllers, Middleware, Filters                                   │   │
│  │  Depends on: Application Layer                                      │   │
│  └───────────────────────────┬─────────────────────────────────────────┘   │
│                              │ depends on                                  │
│  ┌───────────────────────────▼─────────────────────────────────────────┐   │
│  │                   APPLICATION LAYER (Use Cases)                     │   │
│  │  Commands, Queries, Handlers, DTOs, Interfaces                      │   │
│  │  Depends on: Domain Layer (core business objects)                   │   │
│  │  Contains: Interfaces it needs (IRepository, IEmailSender, etc.)    │   │
│  └───────────────────────────┬─────────────────────────────────────────┘   │
│                              │ depends on                                  │
│  ┌───────────────────────────▼─────────────────────────────────────────┐   │
│  │                      DOMAIN LAYER (Enterprise Rules)                │   │
│  │  Entities, Value Objects, Domain Events, Enums                      │   │
│  │  Depends on: NOTHING (no external dependencies!)                    │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                                                            │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │                  INFRASTRUCTURE LAYER (Adapters)                    │   │
│  │  EF Core, MongoDB, Email Providers, SMS Providers                   │   │
│  │  Implements interfaces defined in Application Layer                 │   │
│  │  Depends on: Application + Domain Layers                            │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                                                            │
│  NOTE: Infrastructure Layer implements Application Layer interfaces        │
│  but is registered in the Web API (composition root via DI)                │
└────────────────────────────────────────────────────────────────────────────┘
```

---

## 11.2 Project Structure

### Create the Solution:
```powershell
cd d:\swaroop\netcoreapi\CourseProjects
dotnet new sln -n BankingCA -o Phase11_CleanArchitecture

cd Phase11_CleanArchitecture

# Domain Layer – pure C#, zero external dependencies
dotnet new classlib -n BankingCA.Domain       --framework net8.0

# Application Layer – orchestrates use cases, defines interfaces
dotnet new classlib -n BankingCA.Application  --framework net8.0

# Infrastructure Layer – EF Core, MongoDB, external services
dotnet new classlib -n BankingCA.Infrastructure --framework net8.0

# Presentation Layer – ASP.NET Core Web API
dotnet new webapi   -n BankingCA.Api          --framework net8.0 --use-controllers

# Add to solution
dotnet sln add BankingCA.Domain/BankingCA.Domain.csproj
dotnet sln add BankingCA.Application/BankingCA.Application.csproj
dotnet sln add BankingCA.Infrastructure/BankingCA.Infrastructure.csproj
dotnet sln add BankingCA.Api/BankingCA.Api.csproj

# Project references (only allowed directions!)
# Application depends on Domain
dotnet add BankingCA.Application/BankingCA.Application.csproj reference BankingCA.Domain/BankingCA.Domain.csproj

# Infrastructure depends on Application (to implement its interfaces) + Domain
dotnet add BankingCA.Infrastructure/BankingCA.Infrastructure.csproj reference BankingCA.Application/BankingCA.Application.csproj

# Api (Presentation) depends on Application + Infrastructure (for DI registration only)
dotnet add BankingCA.Api/BankingCA.Api.csproj reference BankingCA.Application/BankingCA.Application.csproj
dotnet add BankingCA.Api/BankingCA.Api.csproj reference BankingCA.Infrastructure/BankingCA.Infrastructure.csproj
```

### Full Folder Structure:
```text
Phase11_CleanArchitecture/
│
├── BankingCA.Domain/
│   ├── Entities/
│   │   ├── Customer.cs
│   │   ├── Account.cs
│   │   └── Transaction.cs
│   ├── Enums/
│   │   └── AccountType.cs
│   ├── Events/
│   │   └── AccountCreditedDomainEvent.cs
│   ├── Exceptions/
│   │   └── DomainException.cs
│   └── ValueObjects/
│       ├── Money.cs
│       └── AccountNumber.cs
│
├── BankingCA.Application/
│   ├── Abstractions/
│   │   ├── IApplicationDbContext.cs
│   │   ├── IEmailSender.cs
│   │   └── ISmsProvider.cs
│   ├── Common/
│   │   ├── Result.cs
│   │   └── PagedResult.cs
│   ├── Customers/
│   │   ├── Commands/
│   │   │   ├── CreateCustomer/
│   │   │   │   ├── CreateCustomerCommand.cs
│   │   │   │   ├── CreateCustomerCommandHandler.cs
│   │   │   │   └── CreateCustomerCommandValidator.cs
│   │   │   └── UpdateCustomer/
│   │   │       ├── UpdateCustomerCommand.cs
│   │   │       └── UpdateCustomerCommandHandler.cs
│   │   └── Queries/
│   │       ├── GetCustomerById/
│   │       │   ├── GetCustomerByIdQuery.cs
│   │       │   ├── GetCustomerByIdQueryHandler.cs
│   │       │   └── CustomerDetailDto.cs
│   │       └── GetAllCustomers/
│   │           ├── GetAllCustomersQuery.cs
│   │           └── GetAllCustomersQueryHandler.cs
│   ├── Accounts/
│   │   └── Commands/
│   │       ├── OpenAccount/
│   │       └── Transfer/
│   └── Behaviors/
│       ├── ValidationBehavior.cs
│       └── LoggingBehavior.cs
│
├── BankingCA.Infrastructure/
│   ├── Persistence/
│   │   ├── BankingDbContext.cs
│   │   ├── Repositories/
│   │   │   ├── CustomerRepository.cs
│   │   │   └── AccountRepository.cs
│   │   └── Configurations/
│   │       ├── CustomerConfiguration.cs
│   │       └── AccountConfiguration.cs
│   ├── Services/
│   │   ├── EmailSender.cs
│   │   └── SmsProvider.cs
│   └── DependencyInjection.cs        ← Extension method to register all infra services
│
└── BankingCA.Api/
    ├── Controllers/
    │   ├── CustomersController.cs
    │   └── AccountsController.cs
    ├── Middleware/
    │   └── GlobalExceptionMiddleware.cs
    ├── Extensions/
    │   └── ServiceCollectionExtensions.cs
    └── Program.cs
```

---

## 11.3 Domain Layer – The Heart of the Application

The Domain layer has **ZERO external NuGet dependencies**. It is pure C# business logic.

### BankingCA.Domain/ValueObjects/Money.cs
```csharp
namespace BankingCA.Domain.ValueObjects;

/// <summary>
/// Value Object representing a monetary amount with currency.
/// Value Objects are immutable and equality is based on value, not identity.
/// </summary>
public sealed class Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public string Currency { get; }

    public static Money Zero(string currency = "INR") => new(0m, currency);

    public Money(decimal amount, string currency = "INR")
    {
        if (amount < 0)
            throw new ArgumentException("Money amount cannot be negative.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency is required.", nameof(currency));

        Amount   = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.ToUpperInvariant();
    }

    // Value Object arithmetic
    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        if (other.Amount > Amount)
            throw new InvalidOperationException("Insufficient funds.");
        return new Money(Amount - other.Amount, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount > other.Amount;
    }

    private void EnsureSameCurrency(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot mix currencies: {Currency} and {other.Currency}");
    }

    // Value Object equality: two Money objects with same Amount+Currency are equal
    public bool Equals(Money? other)
    {
        if (other is null) return false;
        return Amount == other.Amount && Currency == other.Currency;
    }

    public override bool Equals(object? obj) => obj is Money money && Equals(money);
    public override int GetHashCode() => HashCode.Combine(Amount, Currency);

    public override string ToString() => $"{Currency} {Amount:N2}";

    public static bool operator ==(Money left, Money right) => left.Equals(right);
    public static bool operator !=(Money left, Money right) => !left.Equals(right);
}
```

### BankingCA.Domain/Entities/Account.cs
```csharp
using BankingCA.Domain.Enums;
using BankingCA.Domain.Events;
using BankingCA.Domain.Exceptions;
using BankingCA.Domain.ValueObjects;

namespace BankingCA.Domain.Entities;

/// <summary>
/// The Account Aggregate Root. Contains business rules for the account.
/// Domain logic lives here, not in services.
/// </summary>
public sealed class Account
{
    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public int Id { get; private set; }
    public string AccountNumber { get; private set; }
    public AccountType AccountType { get; private set; }
    public Money Balance { get; private set; }
    public decimal InterestRate { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public int CustomerId { get; private set; }

    // Required by EF Core (private setter pattern)
    private Account() { AccountNumber = string.Empty; Balance = Money.Zero(); }

    // Factory method (prefer named factories over constructors for complex entities)
    public static Account Open(int customerId, string accountNumber,
                                AccountType type, Money initialDeposit)
    {
        var minimumDeposit = GetMinimumDeposit(type);

        if (initialDeposit.IsGreaterThan(minimumDeposit) is false && initialDeposit != minimumDeposit)
            throw new DomainException(
                $"Initial deposit {initialDeposit} is below minimum {minimumDeposit} for {type} account.");

        var account = new Account
        {
            CustomerId    = customerId,
            AccountNumber = accountNumber,
            AccountType   = type,
            Balance       = initialDeposit,
            InterestRate  = GetDefaultInterestRate(type),
            IsActive      = true,
            OpenedAt      = DateTime.UtcNow
        };

        // Raise domain event (observers will react)
        account._domainEvents.Add(new AccountOpenedDomainEvent(accountNumber, customerId, initialDeposit));

        return account;
    }

    // Domain methods – business rules enforced HERE, not in services
    public void Credit(Money amount)
    {
        if (!IsActive)
            throw new DomainException($"Cannot credit a closed account: {AccountNumber}");
        if (amount.Amount <= 0)
            throw new DomainException("Credit amount must be positive.");

        Balance = Balance.Add(amount);
        _domainEvents.Add(new AccountCreditedDomainEvent(AccountNumber, amount, Balance));
    }

    public void Debit(Money amount)
    {
        if (!IsActive)
            throw new DomainException($"Cannot debit a closed account: {AccountNumber}");
        if (amount.Amount <= 0)
            throw new DomainException("Debit amount must be positive.");

        var minimumBalance = GetMinimumBalance(AccountType);
        var newBalance = Balance.Amount - amount.Amount;

        if (newBalance < minimumBalance)
            throw new DomainException(
                $"Insufficient funds. Balance after debit ({newBalance:C}) would breach minimum balance ({minimumBalance:C}).");

        Balance = Balance.Subtract(amount);
        _domainEvents.Add(new AccountDebitedDomainEvent(AccountNumber, amount, Balance));
    }

    public void Close()
    {
        if (!IsActive)
            throw new DomainException("Account is already closed.");
        if (Balance.Amount > 0)
            throw new DomainException($"Cannot close account with remaining balance of {Balance}.");

        IsActive = false;
        _domainEvents.Add(new AccountClosedDomainEvent(AccountNumber));
    }

    public void ClearDomainEvents() => _domainEvents.Clear();

    private static Money GetMinimumDeposit(AccountType type) => type switch
    {
        AccountType.Savings       => new Money(500m),
        AccountType.Current       => new Money(5000m),
        AccountType.FixedDeposit  => new Money(10000m),
        _ => new Money(100m)
    };

    private static decimal GetMinimumBalance(AccountType type) => type switch
    {
        AccountType.Savings => 500m,
        AccountType.Current => 0m,
        _ => 0m
    };

    private static decimal GetDefaultInterestRate(AccountType type) => type switch
    {
        AccountType.Savings      => 3.5m,
        AccountType.Current      => 0m,
        AccountType.FixedDeposit => 6.5m,
        _ => 2m
    };
}
```

### BankingCA.Domain/Events/DomainEvents.cs
```csharp
namespace BankingCA.Domain.Events;

public interface IDomainEvent { }

public record AccountOpenedDomainEvent(
    string AccountNumber, int CustomerId, ValueObjects.Money InitialDeposit) : IDomainEvent;

public record AccountCreditedDomainEvent(
    string AccountNumber, ValueObjects.Money Amount, ValueObjects.Money NewBalance) : IDomainEvent;

public record AccountDebitedDomainEvent(
    string AccountNumber, ValueObjects.Money Amount, ValueObjects.Money NewBalance) : IDomainEvent;

public record AccountClosedDomainEvent(string AccountNumber) : IDomainEvent;
```

### BankingCA.Domain/Exceptions/DomainException.cs
```csharp
namespace BankingCA.Domain.Exceptions;

/// <summary>
/// Thrown when a domain business rule is violated.
/// Distinct from infrastructure exceptions (DB connection lost, etc.)
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}
```

---

## 11.4 Application Layer – Use Cases

### BankingCA.Application/Abstractions/IApplicationDbContext.cs
```csharp
using BankingCA.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BankingCA.Application.Abstractions;

/// <summary>
/// The Application Layer's view of the database.
/// This interface lives in Application, implemented in Infrastructure.
/// This inverts the dependency: Application does NOT depend on EF Core!
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Customer>    Customers    { get; }
    DbSet<Account>     Accounts     { get; }
    DbSet<Transaction> Transactions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

### BankingCA.Application/Customers/Commands/CreateCustomer/CreateCustomerCommand.cs
```csharp
using BankingCA.Application.Common;
using MediatR;

namespace BankingCA.Application.Customers.Commands.CreateCustomer;

// Command = a request that CHANGES state and returns a result.
// Using record for immutability – commands should not change after creation.
public record CreateCustomerCommand(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string NationalId,
    string Address,
    DateTime DateOfBirth) : IRequest<Result<CreateCustomerResponse>>;

public record CreateCustomerResponse(
    int    Id,
    string CustomerNumber,
    string FullName,
    string Email);
```

### BankingCA.Application/Customers/Commands/CreateCustomer/CreateCustomerCommandValidator.cs
```csharp
using FluentValidation;

namespace BankingCA.Application.Customers.Commands.CreateCustomer;

public class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .Length(2, 50).WithMessage("First name must be 2-50 characters.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .Length(2, 50).WithMessage("Last name must be 2-50 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email address.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^[6-9]\d{9}$").WithMessage("Invalid Indian phone number (must be 10 digits starting with 6-9).");

        RuleFor(x => x.NationalId)
            .NotEmpty().WithMessage("National ID (Aadhaar/PAN) is required.")
            .Length(10, 20).WithMessage("National ID must be 10-20 characters.");

        RuleFor(x => x.DateOfBirth)
            .NotEmpty().WithMessage("Date of birth is required.")
            .Must(dob => DateTime.UtcNow.Year - dob.Year >= 18)
            .WithMessage("Customer must be at least 18 years old.");
    }
}
```

### BankingCA.Application/Customers/Commands/CreateCustomer/CreateCustomerCommandHandler.cs
```csharp
using BankingCA.Application.Abstractions;
using BankingCA.Application.Common;
using BankingCA.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BankingCA.Application.Customers.Commands.CreateCustomer;

public class CreateCustomerCommandHandler
    : IRequestHandler<CreateCustomerCommand, Result<CreateCustomerResponse>>
{
    private readonly IApplicationDbContext _dbContext;

    public CreateCustomerCommandHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<CreateCustomerResponse>> Handle(
        CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        // 1. Check uniqueness (application business rule)
        var emailExists = await _dbContext.Customers
            .AnyAsync(c => c.Email == request.Email.ToLower(), cancellationToken);

        if (emailExists)
            return Result<CreateCustomerResponse>.Failure(
                $"A customer with email '{request.Email}' already exists.", "DUPLICATE_EMAIL");

        // 2. Create the domain entity (domain rules enforced inside the entity)
        var customer = Customer.Create(
            firstName:   request.FirstName.Trim(),
            lastName:    request.LastName.Trim(),
            email:       request.Email.ToLower().Trim(),
            phoneNumber: request.PhoneNumber,
            nationalId:  request.NationalId,
            address:     request.Address,
            dateOfBirth: request.DateOfBirth);

        // 3. Persist
        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // 4. Return response DTO
        return Result<CreateCustomerResponse>.Success(
            new CreateCustomerResponse(
                customer.Id,
                customer.CustomerNumber,
                customer.FullName,
                customer.Email));
    }
}
```

---

## 11.5 Application Layer – Pipeline Behaviors

Pipeline Behaviors in MediatR wrap every request/response, like middleware for commands.

### BankingCA.Application/Behaviors/ValidationBehavior.cs
```csharp
using FluentValidation;
using MediatR;

namespace BankingCA.Application.Behaviors;

/// <summary>
/// Automatically validates all commands/queries that have a registered validator
/// before the handler runs. Eliminates validation boilerplate in every handler.
/// </summary>
public class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request,
                                         RequestHandlerDelegate<TResponse> next,
                                         CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var failures = _validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Any())
        {
            // Convert FluentValidation errors to a ValidationException
            throw new ValidationException(failures);
        }

        return await next();
    }
}
```

### BankingCA.Application/Behaviors/LoggingBehavior.cs
```csharp
using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace BankingCA.Application.Behaviors;

/// <summary>
/// Logs the execution time of every command and query.
/// Alerts on slow requests (> 500ms).
/// </summary>
public class LoggingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request,
                                         RequestHandlerDelegate<TResponse> next,
                                         CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("→ Handling {RequestName}", requestName);

        try
        {
            var response = await next();

            stopwatch.Stop();

            if (stopwatch.ElapsedMilliseconds > 500)
            {
                _logger.LogWarning("⚠ SLOW REQUEST: {RequestName} took {Elapsed}ms", 
                    requestName, stopwatch.ElapsedMilliseconds);
            }
            else
            {
                _logger.LogInformation("← {RequestName} completed in {Elapsed}ms",
                    requestName, stopwatch.ElapsedMilliseconds);
            }

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "✗ {RequestName} failed after {Elapsed}ms", 
                requestName, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
```

---

## 11.6 Infrastructure Layer – Implements Abstractions

### BankingCA.Infrastructure/Persistence/BankingDbContext.cs
```csharp
using BankingCA.Application.Abstractions;
using BankingCA.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BankingCA.Infrastructure.Persistence;

/// <summary>
/// Implements IApplicationDbContext (defined in Application Layer).
/// This is the Infrastructure Layer knowing about Application Layer – correct direction.
/// Application Layer knows NOTHING about EF Core.
/// </summary>
public class BankingDbContext : DbContext, IApplicationDbContext
{
    public BankingDbContext(DbContextOptions<BankingDbContext> options) : base(options) { }

    public DbSet<Customer>    Customers    => Set<Customer>();
    public DbSet<Account>     Accounts     => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankingDbContext).Assembly);
    }

    // Override to dispatch domain events after save (Domain-Driven Design pattern)
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var result = await base.SaveChangesAsync(cancellationToken);
        // Domain events dispatched here after successful save (see Phase 13)
        return result;
    }
}
```

### BankingCA.Infrastructure/DependencyInjection.cs
```csharp
using BankingCA.Application.Abstractions;
using BankingCA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingCA.Infrastructure;

/// <summary>
/// Extension method to register all Infrastructure services.
/// The API layer calls this ONE method – no need to know the internals.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register EF Core DbContext
        services.AddDbContext<BankingDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions => sqlOptions.EnableRetryOnFailure(5)));

        // Register DbContext as IApplicationDbContext
        // Scoped because DbContext is Scoped
        services.AddScoped<IApplicationDbContext>(
            provider => provider.GetRequiredService<BankingDbContext>());

        // Register Infrastructure services
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<ISmsProvider, TwilioSmsProvider>();

        return services;
    }
}
```

---

## 11.7 Application Layer Dependency Injection

### BankingCA.Application/DependencyInjection.cs
```csharp
using BankingCA.Application.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace BankingCA.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register MediatR – scans assembly for IRequestHandler implementations
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
        });

        // Register FluentValidation validators from Application assembly
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Register Pipeline Behaviors (order matters – they execute in registration order)
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
```

---

## 11.8 Presentation Layer – Clean Controllers

### BankingCA.Api/Controllers/CustomersController.cs
```csharp
using BankingCA.Application.Customers.Commands.CreateCustomer;
using BankingCA.Application.Customers.Queries.GetCustomerById;
using BankingCA.Application.Customers.Queries.GetAllCustomers;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BankingCA.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class CustomersController : ControllerBase
{
    private readonly IMediator _mediator;

    public CustomersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Controller is THIN – no business logic, just dispatch and respond
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1,
                                            [FromQuery] int pageSize = 20,
                                            CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetAllCustomersQuery(page, pageSize), ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpGet("{id:int}", Name = "GetCustomerById")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetCustomerByIdQuery(id), ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(new { result.Error, result.ErrorCode });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerCommand command,
                                            CancellationToken ct = default)
    {
        var result = await _mediator.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : BadRequest(new { result.Error, result.ErrorCode });
    }
}
```

### BankingCA.Api/Program.cs
```csharp
using BankingCA.Application;
using BankingCA.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ─── Layer Registrations (Clean Architecture DI) ───────────────────────────
builder.Services.AddApplication();      // MediatR, FluentValidation, Behaviors
builder.Services.AddInfrastructure(builder.Configuration);  // EF Core, Email, SMS

// ─── API Layer ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Banking Clean Architecture API", Version = "v1" });
});

var app = builder.Build();

// ─── Middleware Pipeline ────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Auto-apply migrations in Development
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<BankingCA.Infrastructure.Persistence.BankingDbContext>();
    await db.Database.MigrateAsync();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

---

## 11.9 Clean Architecture Request Flow

```text
HTTP POST /api/v1/customers
{
  "firstName": "Rajesh",
  "email": "rajesh@bank.com",
  ...
}
       │
       ▼
CustomersController.Create()
  → Creates CreateCustomerCommand
  → _mediator.Send(command)
       │
       ▼
MediatR Pipeline:
  1. LoggingBehavior    → logs request name and starts stopwatch
  2. ValidationBehavior → runs CreateCustomerCommandValidator
       │ (If invalid → throws ValidationException → caught by GlobalExceptionMiddleware → 400 Bad Request)
       │ (If valid → continues)
       ▼
CreateCustomerCommandHandler.Handle()
  → Checks email uniqueness (via IApplicationDbContext - EF Core)
  → Creates Customer domain entity (domain rules enforced)
  → dbContext.Customers.Add(customer)
  → dbContext.SaveChangesAsync()
  → Returns CreateCustomerResponse
       │
       ▼
LoggingBehavior  → logs completion time
       │
       ▼
Controller: return CreatedAtAction(201, response)
       │
       ▼
HTTP 201 Created
Location: /api/v1/customers/1
{
  "id": 1,
  "customerNumber": "CUST-000001",
  "fullName": "Rajesh Kumar",
  "email": "rajesh@bank.com"
}
```

---

## 11.10 Interview Questions (Phase 11)

**Beginner:**
1. What are the four layers of Clean Architecture?
2. What is the "Dependency Rule" in Clean Architecture?
3. Why does the Domain layer have zero NuGet dependencies?

**Intermediate:**
1. How does Clean Architecture differ from the traditional N-Layer architecture?
2. Explain the role of the `IApplicationDbContext` interface. Why is it in the Application layer and not the Infrastructure layer?
3. What are MediatR Pipeline Behaviors and how do they implement cross-cutting concerns?

**Senior/Architect:**
1. What are the trade-offs of Clean Architecture? When would you choose a simpler architecture?
2. How do Domain Events fit into Clean Architecture? Where are they raised and where are they handled?
3. In a team of 10 developers, how would you enforce that the Dependency Rule is never violated? (Answer: ArchUnit tests, project reference restrictions)

---

> Phase 11 Complete. Continue to Phase 12.
