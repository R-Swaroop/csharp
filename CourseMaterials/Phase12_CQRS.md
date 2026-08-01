# Mastering ASP.NET Core Web API
## PHASE 12 – CQRS: Command Query Responsibility Segregation

> **Principal Architect's Note:** CQRS is one of the most impactful architectural patterns for scaling enterprise APIs. It separates READ operations (Queries) from WRITE operations (Commands), allowing each side to be optimized, scaled, and tested independently. Combined with MediatR, it produces the cleanest, most testable code I have seen in 20 years of enterprise development.

---

## 12.1 The Problem: Traditional CRUD

In a traditional CRUD-based service, one model is used for everything:

```csharp
// ❌ Traditional CRUD – one model serves GET, POST, PUT, DELETE
public class AccountService
{
    public Task<Account> GetAccountAsync(int id) { /* Complex JOIN query */ }
    public Task<Account> CreateAccountAsync(Account account) { /* INSERT */ }
    public Task UpdateAccountAsync(Account account) { /* UPDATE – but which fields? */ }
    public Task DeleteAccountAsync(int id) { /* DELETE */ }
}
```

**Problems with Traditional CRUD at Scale:**
- **Read Model is too rich:** A simple balance check loads the entire account entity with all relationships.
- **Write Model is too broad:** Updating an account requires loading the full entity first (EF Core tracking overhead).
- **Cannot optimize independently:** If 90% of requests are reads, you cannot scale the read path without scaling the write path too.
- **Concurrency complexity:** One service handles both competing write locks and read-heavy queries.

---

## 12.2 CQRS – The Solution

CQRS (Command Query Responsibility Segregation) separates the read and write models into two separate paths.

```text
┌────────────────────────────────────────────────────────────────────────────┐
│                          CQRS ARCHITECTURE                                 │
│                                                                            │
│  HTTP Request                                                              │
│      │                                                                     │
│      ├── READ (Query) ───────────────────────────────────────────────────  │
│      │   GET /api/accounts/ACC-001                                         │
│      │   → Query Handler                                                   │
│      │   → Read Store (optimized read model, possibly different DB)        │
│      │   → Return lightweight DTO (only what UI needs)                     │
│      │                                                                     │
│      └── WRITE (Command) ──────────────────────────────────────────────────│
│          POST /api/accounts/ACC-001/deposit                                │
│          → Command Handler                                                 │
│          → Domain Model (enforce business rules)                           │
│          → Write Store (normalized relational DB)                          │
│          → Raise Domain Event (trigger side effects)                       │
│          → Return minimal result (success/failure)                         │
└────────────────────────────────────────────────────────────────────────────┘
```

### Simple CQRS (same database, separate models):
Most enterprise banking APIs use "Simple CQRS" – same database, but separate read/write paths in code. No separate read replica needed initially.

---

## 12.3 MediatR – The CQRS Orchestrator

MediatR implements the Mediator pattern and is the standard CQRS library for .NET.

```powershell
dotnet add package MediatR
dotnet add package FluentValidation
dotnet add package FluentValidation.AspNetCore
```

### MediatR Request Types:
```csharp
// IRequest<TResponse> – a request that returns TResponse
// Commands: IRequest<Result<T>> – changes state, returns a result
// Queries:  IRequest<Result<T>> – reads data, returns it

// Notification: INotification – published to multiple handlers (for events)
```

---

## 12.4 Building a Complete CQRS Banking API

### Project: Phase12_CQRS

#### Commands:

##### DepositCommand.cs
```csharp
using BankingCA.Application.Common;
using MediatR;

namespace BankingCA.Application.Accounts.Commands.Deposit;

/// <summary>
/// Command to deposit money into an account.
/// Commands should be immutable (record type).
/// Naming: Verb + Noun + "Command"
/// </summary>
public record DepositCommand(
    string AccountNumber,
    decimal Amount,
    string? Description,
    string? IdempotencyKey    // Prevents duplicate deposits (e.g., from retry logic)
) : IRequest<Result<DepositResponse>>;

public record DepositResponse(
    string AccountNumber,
    decimal NewBalance,
    string TransactionReference,
    DateTime ProcessedAt);
```

##### DepositCommandValidator.cs
```csharp
using FluentValidation;

namespace BankingCA.Application.Accounts.Commands.Deposit;

public class DepositCommandValidator : AbstractValidator<DepositCommand>
{
    public DepositCommandValidator()
    {
        RuleFor(x => x.AccountNumber)
            .NotEmpty().WithMessage("Account number is required.")
            .Matches(@"^ACC-\d{6}$").WithMessage("Invalid account number format.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Deposit amount must be greater than zero.")
            .LessThanOrEqualTo(10_000_000).WithMessage("Maximum single deposit is 10,000,000.");

        RuleFor(x => x.IdempotencyKey)
            .Must(key => key is null || Guid.TryParse(key, out _))
            .WithMessage("Idempotency key must be a valid GUID.");
    }
}
```

##### DepositCommandHandler.cs
```csharp
using BankingCA.Application.Abstractions;
using BankingCA.Application.Common;
using BankingCA.Domain.Entities;
using BankingCA.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BankingCA.Application.Accounts.Commands.Deposit;

public class DepositCommandHandler
    : IRequestHandler<DepositCommand, Result<DepositResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IIdempotencyService _idempotencyService;
    private readonly ILogger<DepositCommandHandler> _logger;

    public DepositCommandHandler(
        IApplicationDbContext dbContext,
        IIdempotencyService idempotencyService,
        ILogger<DepositCommandHandler> logger)
    {
        _dbContext           = dbContext;
        _idempotencyService  = idempotencyService;
        _logger              = logger;
    }

    public async Task<Result<DepositResponse>> Handle(
        DepositCommand request, CancellationToken cancellationToken)
    {
        // ─── Idempotency Check ──────────────────────────────────────────────
        // If the same idempotency key was used before, return the cached result.
        // This prevents double-deposits from retry logic or network issues.
        if (request.IdempotencyKey is not null)
        {
            var cached = await _idempotencyService.GetAsync<DepositResponse>(request.IdempotencyKey);
            if (cached is not null)
            {
                _logger.LogInformation("Returning cached result for idempotency key {Key}", request.IdempotencyKey);
                return Result<DepositResponse>.Success(cached);
            }
        }

        // ─── Load Account ────────────────────────────────────────────────────
        var account = await _dbContext.Accounts
            .FirstOrDefaultAsync(a => a.AccountNumber == request.AccountNumber, cancellationToken);

        if (account is null)
            return Result<DepositResponse>.Failure(
                $"Account '{request.AccountNumber}' not found.", "ACCOUNT_NOT_FOUND");

        // ─── Apply Domain Logic ──────────────────────────────────────────────
        // Business rules are enforced in the domain entity.
        // The handler just orchestrates; it doesn't duplicate rules.
        var depositAmount = new Money(request.Amount);
        account.Credit(depositAmount);  // Throws DomainException if rules violated

        // ─── Record Transaction ──────────────────────────────────────────────
        var txnRef = GenerateTransactionReference();
        var transaction = new Transaction
        {
            TransactionReference    = txnRef,
            TransactionType         = Domain.Enums.TransactionType.Deposit,
            Amount                  = request.Amount,
            BalanceAfterTransaction = account.Balance.Amount,
            Description             = request.Description ?? "Deposit",
            AccountId               = account.Id,
            TransactionDate         = DateTime.UtcNow
        };

        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // ─── Build Response ──────────────────────────────────────────────────
        var response = new DepositResponse(
            AccountNumber:          account.AccountNumber,
            NewBalance:             account.Balance.Amount,
            TransactionReference:   txnRef,
            ProcessedAt:            DateTime.UtcNow);

        // ─── Cache for Idempotency ───────────────────────────────────────────
        if (request.IdempotencyKey is not null)
            await _idempotencyService.SetAsync(request.IdempotencyKey, response, TimeSpan.FromHours(24));

        _logger.LogInformation("Deposit of {Amount} to {Account}. New balance: {Balance}",
            request.Amount, request.AccountNumber, account.Balance);

        return Result<DepositResponse>.Success(response);
    }

    private static string GenerateTransactionReference()
        => $"TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..8].ToUpper()}";
}
```

---

#### Queries:

##### GetAccountStatementQuery.cs
```csharp
using BankingCA.Application.Common;
using MediatR;

namespace BankingCA.Application.Accounts.Queries.GetAccountStatement;

/// <summary>
/// Query to get paginated account statement.
/// Queries should be READ-ONLY. Never modify state in a Query handler.
/// </summary>
public record GetAccountStatementQuery(
    string AccountNumber,
    DateTime FromDate,
    DateTime ToDate,
    int Page = 1,
    int PageSize = 50) : IRequest<Result<PagedResult<TransactionDto>>>;

public record TransactionDto(
    string Reference,
    DateTime Date,
    string Type,
    decimal Amount,
    decimal Balance,
    string Description);
```

##### GetAccountStatementQueryHandler.cs
```csharp
using BankingCA.Application.Abstractions;
using BankingCA.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BankingCA.Application.Accounts.Queries.GetAccountStatement;

public class GetAccountStatementQueryHandler
    : IRequestHandler<GetAccountStatementQuery, Result<PagedResult<TransactionDto>>>
{
    private readonly IApplicationDbContext _dbContext;

    public GetAccountStatementQueryHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<PagedResult<TransactionDto>>> Handle(
        GetAccountStatementQuery request, CancellationToken cancellationToken)
    {
        // Validate account exists
        var accountExists = await _dbContext.Accounts
            .AnyAsync(a => a.AccountNumber == request.AccountNumber, cancellationToken);

        if (!accountExists)
            return Result<PagedResult<TransactionDto>>.Failure(
                $"Account '{request.AccountNumber}' not found.", "ACCOUNT_NOT_FOUND");

        // QUERY PATH: Use AsNoTracking + projection directly in DB query
        // No domain model needed here – we just need raw data for display.
        var query = _dbContext.Transactions
            .AsNoTracking()
            .Where(t => t.Account.AccountNumber == request.AccountNumber
                     && t.TransactionDate >= request.FromDate
                     && t.TransactionDate <= request.ToDate);

        var totalCount = await query.CountAsync(cancellationToken);

        var transactions = await query
            .OrderByDescending(t => t.TransactionDate)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(t => new TransactionDto(
                t.TransactionReference,
                t.TransactionDate,
                t.TransactionType.ToString(),
                t.Amount,
                t.BalanceAfterTransaction,
                t.Description ?? string.Empty))
            .ToListAsync(cancellationToken);

        return Result<PagedResult<TransactionDto>>.Success(new PagedResult<TransactionDto>
        {
            Items      = transactions,
            TotalCount = totalCount,
            Page       = request.Page,
            PageSize   = request.PageSize
        });
    }
}
```

---

## 12.5 Complete MediatR Pipeline Flow

```text
POST /api/accounts/ACC-000001/deposit
Body: { "amount": 5000, "idempotencyKey": "3f2a9c1b-..." }
       │
       ▼
AccountsController.Deposit(command)
  → _mediator.Send(new DepositCommand("ACC-000001", 5000, null, "3f2a9..."))
       │
       ▼
┌──────────────────────────────────────────────────────────────┐
│                    MEDIATR PIPELINE                          │
│                                                              │
│  1. LoggingBehavior.Before   → logs "Handling DepositCommand"│
│                                                              │
│  2. ValidationBehavior       → runs DepositCommandValidator  │
│     ├─ Amount > 0 ✅                                         │
│     ├─ Amount ≤ 10M ✅                                      │
│     └─ AccountNumber format ✅                               │
│                                                               │
│  3. DepositCommandHandler.Handle()                            │
│     ├─ Idempotency check → not cached → continue             │
│     ├─ Load account from DB                                   │
│     ├─ account.Credit(5000) → domain rules checked           │
│     ├─ Create Transaction record                              │
│     ├─ SaveChangesAsync()                                     │
│     └─ Cache result with idempotency key                      │
│                                                               │
│  4. LoggingBehavior.After    → logs "Completed in 45ms"       │
└──────────────────────────────────────────────────────────────┘
       │
       ▼
Result<DepositResponse>.Success(...)
       │
       ▼
Controller: return Ok(result.Value)
       │
       ▼
HTTP 200 OK
{
  "accountNumber": "ACC-000001",
  "newBalance": 15000.50,
  "transactionReference": "TXN-20240601143022-A3B4C5D6",
  "processedAt": "2024-06-01T14:30:22Z"
}
```

---

## 12.6 Idempotency Service

```csharp
// BankingCA.Application/Abstractions/IIdempotencyService.cs
public interface IIdempotencyService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan expiry, CancellationToken ct = default) where T : class;
}

// BankingCA.Infrastructure/Services/RedisIdempotencyService.cs
using StackExchange.Redis;
using System.Text.Json;

public class RedisIdempotencyService : IIdempotencyService
{
    private readonly IDatabase _db;

    public RedisIdempotencyService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        var value = await _db.StringGetAsync($"idempotency:{key}");
        if (value.IsNullOrEmpty) return null;
        return JsonSerializer.Deserialize<T>(value!);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiry, CancellationToken ct = default) where T : class
    {
        var json = JsonSerializer.Serialize(value);
        await _db.StringSetAsync($"idempotency:{key}", json, expiry);
    }
}
```

---

## 12.7 CQRS Advantages and Disadvantages

```text
ADVANTAGES:
✅ Each side optimized independently (query = NoTracking + projection)
✅ Clear separation of responsibilities
✅ Easier to unit test (each handler is a small, focused class)
✅ Better scaling (read replicas for queries, write primary for commands)
✅ Pipeline behaviors handle cross-cutting concerns (logging, validation)

DISADVANTAGES:
❌ More classes than traditional CRUD (a feature, not a bug – more navigable)
❌ Initial learning curve
❌ Overkill for very simple CRUD-only applications
❌ Can be misused as "just another abstraction layer"

WHEN TO USE CQRS:
✅ Complex domains (banking, insurance, ERP)
✅ High read/write ratio imbalance
✅ Need for separate read/write scaling
✅ Event sourcing architectures
```

---

## 12.8 Complete AccountsController with CQRS

```csharp
using BankingCA.Application.Accounts.Commands.Deposit;
using BankingCA.Application.Accounts.Commands.Withdraw;
using BankingCA.Application.Accounts.Commands.Transfer;
using BankingCA.Application.Accounts.Commands.OpenAccount;
using BankingCA.Application.Accounts.Queries.GetAccount;
using BankingCA.Application.Accounts.Queries.GetAccountStatement;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BankingCA.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AccountsController(IMediator mediator) => _mediator = mediator;

    // ─── COMMANDS (Write Operations) ─────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> OpenAccount([FromBody] OpenAccountCommand command, CancellationToken ct)
    {
        var result = await _mediator.Send(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error, result.ErrorCode });
    }

    [HttpPost("{accountNumber}/deposit")]
    public async Task<IActionResult> Deposit(
        [FromRoute] string accountNumber,
        [FromBody] DepositRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var command = new DepositCommand(accountNumber, request.Amount, request.Description, idempotencyKey);
        var result  = await _mediator.Send(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error, result.ErrorCode });
    }

    [HttpPost("{accountNumber}/withdraw")]
    public async Task<IActionResult> Withdraw(
        [FromRoute] string accountNumber,
        [FromBody] WithdrawRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var command = new WithdrawCommand(accountNumber, request.Amount, request.Description, idempotencyKey);
        var result  = await _mediator.Send(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error, result.ErrorCode });
    }

    [HttpPost("{accountNumber}/transfer")]
    public async Task<IActionResult> Transfer(
        [FromRoute] string accountNumber,
        [FromBody] TransferRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var command = new TransferCommand(accountNumber, request.ToAccountNumber,
                                          request.Amount, request.Description, idempotencyKey);
        var result  = await _mediator.Send(command, ct);
        return result.IsSuccess ? NoContent() : BadRequest(new { result.Error, result.ErrorCode });
    }

    // ─── QUERIES (Read Operations) ────────────────────────────────────────────

    [HttpGet("{accountNumber}")]
    public async Task<IActionResult> GetAccount([FromRoute] string accountNumber, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetAccountQuery(accountNumber), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { result.Error });
    }

    [HttpGet("{accountNumber}/statement")]
    public async Task<IActionResult> GetStatement(
        [FromRoute] string accountNumber,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var query  = new GetAccountStatementQuery(accountNumber, fromDate, toDate, page, pageSize);
        var result = await _mediator.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { result.Error });
    }
}
```

---

## 12.9 Interview Questions (Phase 12)

**Beginner:**
1. What does CQRS stand for? What does it separate?
2. What is the difference between a Command and a Query in CQRS?
3. What is MediatR and how does it help implement CQRS?

**Intermediate:**
1. How does a MediatR Pipeline Behavior differ from ASP.NET Core Middleware?
2. Explain how idempotency keys prevent double-deposits in a banking system.
3. Why use `AsNoTracking()` in query handlers but not in command handlers?

**Senior/Architect:**
1. Describe the "Event Sourcing + CQRS" pattern. When would you use Event Sourcing in a banking system?
2. How would you implement a separate read model (read replica or denormalized table) for high-performance account dashboards?
3. What are the consistency challenges when the Command and Query sides use different databases (write to PostgreSQL, read from MongoDB)?

---

> Phase 12 Complete. Continue to Phase 13.
