# Mastering ASP.NET Core Web API
## PHASE 19 – Enterprise Banking System: The Complete Capstone

> **Principal Architect's Note:** This final phase is the proof of your journey. We will architect a complete, production-grade enterprise banking system called **NeoBank** that integrates EVERY concept from this course. This is the kind of system you would design in a real interview for a Principal Engineer or Software Architect role, or present to a CTO as a technical design document.

---

## 19.1 System Overview: NeoBank

**NeoBank** is a digital-first banking platform that handles:
- **Retail Banking**: Personal accounts, savings, fixed deposits
- **Corporate Banking**: Current accounts, overdrafts, bulk payments
- **Lending**: Personal loans, home loans, car loans
- **Investments**: Recurring deposits, mutual fund integration
- **Notifications**: SMS, Email, Push notifications
- **Compliance**: Full audit trail, regulatory reporting

### Target SLAs:
```text
Availability:     99.99% (4 minutes downtime/month)
API Latency:      p95 < 200ms, p99 < 500ms
Throughput:       50,000 transactions/minute peak
Data Retention:   10 years (regulatory requirement)
RPO:              0 (no data loss tolerated)
RTO:              5 minutes (recovery time objective)
```

---

## 19.2 High-Level Architecture

```text
┌─────────────────────────────────────────────────────────────────────────────┐
│                         NEOBANK SYSTEM ARCHITECTURE                          │
│                                                                              │
│  ┌───────────────────────────────────────────────────────────────────────┐  │
│  │                           API GATEWAY (Kong)                          │  │
│  │  Rate Limiting │ Auth │ Routing │ Load Balancing │ SSL Termination    │  │
│  └──────────────────────────────────────┬────────────────────────────────┘  │
│                                         │                                    │
│                    ┌────────────────────┼─────────────────────┐             │
│                    │                    │                      │             │
│                    ▼                    ▼                      ▼             │
│  ┌─────────────────────┐  ┌────────────────────┐  ┌────────────────────┐   │
│  │   CUSTOMER SERVICE  │  │  ACCOUNT SERVICE   │  │  PAYMENT SERVICE   │   │
│  │   (Clean Arch)      │  │  (Clean Arch)      │  │  (Clean Arch)      │   │
│  │   Port: 5001        │  │  Port: 5002        │  │  Port: 5003        │   │
│  └──────────┬──────────┘  └─────────┬──────────┘  └────────┬───────────┘   │
│             │                       │                       │               │
│  ┌──────────┼───────────────────────┼───────────────────────┼─────────┐    │
│  │          │      MESSAGE BUS (RabbitMQ / MassTransit)      │         │    │
│  └──────────┼───────────────────────┼───────────────────────┼─────────┘    │
│             │                       │                       │               │
│             ▼                       ▼                       ▼               │
│  ┌────────────────┐  ┌───────────────────────────┐  ┌────────────────────┐ │
│  │ Notification   │  │     LOAN SERVICE          │  │ REPORTING SERVICE  │ │
│  │ Service        │  │     (Clean Arch)          │  │ (Read Model)       │ │
│  │ (SMS/Email)    │  │     Port: 5004            │  │ Port: 5005         │ │
│  └────────────────┘  └───────────────────────────┘  └────────────────────┘ │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                         DATA LAYER                                   │   │
│  │  SQL Server (OLTP)  │  MongoDB (Audit/Logs)  │  Redis (Cache)       │   │
│  │  Primary + Replica  │  Replica Set           │  Cluster             │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                      OBSERVABILITY                                   │   │
│  │  Serilog → Seq  │  Prometheus → Grafana  │  OpenTelemetry → Jaeger  │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 19.3 Domain Model

```text
BOUNDED CONTEXTS (Domain-Driven Design):

┌──────────────────────────────────────────────────────────────────────────────┐
│                           NEOBANK BOUNDED CONTEXTS                            │
│                                                                               │
│  ┌────────────────────┐   ┌────────────────────┐   ┌────────────────────┐   │
│  │  CUSTOMER CONTEXT  │   │  ACCOUNT CONTEXT   │   │  PAYMENT CONTEXT   │   │
│  │  ─────────────     │   │  ─────────────     │   │  ─────────────     │   │
│  │  Customer          │   │  Account           │   │  Payment           │   │
│  │  Address           │   │  Transaction       │   │  PaymentOrder      │   │
│  │  KycDocument       │   │  InterestRate      │   │  PaymentStatus     │   │
│  │  CustomerStatus    │   │  AccountStatement  │   │  BeneficiaryBank   │   │
│  └────────────────────┘   └────────────────────┘   └────────────────────┘   │
│                                                                               │
│  ┌────────────────────┐   ┌────────────────────┐   ┌────────────────────┐   │
│  │   LOAN CONTEXT     │   │  NOTIFICATION CTX  │   │  REPORTING CONTEXT │   │
│  │  ─────────────     │   │  ─────────────     │   │  ─────────────     │   │
│  │  LoanApplication   │   │  Notification      │   │  BalanceSheet      │   │
│  │  LoanSanction      │   │  Template          │   │  ProfitAndLoss     │   │
│  │  EMISchedule       │   │  DeliveryStatus    │   │  RegulatoryReport  │   │
│  │  LoanAccount       │   │  Channel           │   │  AuditReport       │   │
│  └────────────────────┘   └────────────────────┘   └────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## 19.4 The Account Service – Full Clean Architecture Implementation

This is the most critical service. Here is the complete folder structure and the most important files:

### Folder Structure:
```text
AccountService/
├── AccountService.Domain/
│   ├── Aggregates/
│   │   └── Account.cs              ← Aggregate Root
│   ├── Entities/
│   │   └── Transaction.cs
│   ├── ValueObjects/
│   │   ├── Money.cs
│   │   ├── AccountNumber.cs
│   │   └── IFSC.cs
│   ├── Events/
│   │   ├── AccountCreditedEvent.cs
│   │   ├── AccountDebitedEvent.cs
│   │   └── AccountOpenedEvent.cs
│   ├── Policies/
│   │   └── MinimumBalancePolicy.cs
│   └── Exceptions/
│       └── InsufficientFundsException.cs
│
├── AccountService.Application/
│   ├── Accounts/
│   │   ├── Commands/
│   │   │   ├── Open/
│   │   │   │   ├── OpenAccountCommand.cs
│   │   │   │   ├── OpenAccountCommandHandler.cs
│   │   │   │   └── OpenAccountCommandValidator.cs
│   │   │   ├── Deposit/
│   │   │   ├── Withdraw/
│   │   │   ├── Transfer/
│   │   │   └── Close/
│   │   └── Queries/
│   │       ├── GetBalance/
│   │       ├── GetStatement/
│   │       └── GetAccountSummary/
│   ├── Behaviors/
│   │   ├── LoggingBehavior.cs
│   │   ├── ValidationBehavior.cs
│   │   ├── AuditBehavior.cs
│   │   └── IdempotencyBehavior.cs  ← New: Generic idempotency for all commands
│   └── Abstractions/
│       ├── IAccountRepository.cs
│       ├── IEventBus.cs
│       └── IIdempotencyService.cs
│
├── AccountService.Infrastructure/
│   ├── Persistence/
│   │   ├── AccountDbContext.cs
│   │   ├── Repositories/
│   │   └── Migrations/
│   ├── Messaging/
│   │   ├── EventBus.cs
│   │   └── Consumers/
│   │       └── CustomerCreatedConsumer.cs  ← Reacts to events from CustomerService
│   └── DependencyInjection.cs
│
└── AccountService.Api/
    ├── Controllers/
    ├── Middleware/
    └── Program.cs
```

### Account Aggregate (Full Implementation):
```csharp
// AccountService.Domain/Aggregates/Account.cs
using AccountService.Domain.Events;
using AccountService.Domain.Exceptions;
using AccountService.Domain.ValueObjects;

namespace AccountService.Domain.Aggregates;

public sealed class Account
{
    // ─── Identity ──────────────────────────────────────────────────────────
    public Guid Id { get; private set; }
    public AccountNumber Number { get; private set; }
    public int Version { get; private set; }  // Optimistic concurrency version

    // ─── State ─────────────────────────────────────────────────────────────
    public Money Balance { get; private set; }
    public AccountType Type { get; private set; }
    public AccountStatus Status { get; private set; }
    public decimal InterestRate { get; private set; }

    // ─── Relationships ─────────────────────────────────────────────────────
    public Guid CustomerId { get; private set; }
    public Guid BranchId { get; private set; }

    // ─── Audit ─────────────────────────────────────────────────────────────
    public DateTime OpenedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    // ─── Domain Events ─────────────────────────────────────────────────────
    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    public void ClearEvents() => _domainEvents.Clear();

    private Account() { Number = AccountNumber.Empty; Balance = Money.Zero(); }

    // ─── Factory ───────────────────────────────────────────────────────────
    public static Account Open(
        Guid customerId,
        Guid branchId,
        AccountType type,
        Money initialDeposit,
        string generatedAccountNumber)
    {
        var account = new Account
        {
            Id           = Guid.NewGuid(),
            Number       = new AccountNumber(generatedAccountNumber),
            CustomerId   = customerId,
            BranchId     = branchId,
            Type         = type,
            Balance      = Money.Zero(),
            InterestRate = GetDefaultRate(type),
            Status       = AccountStatus.Active,
            OpenedAt     = DateTime.UtcNow,
            Version      = 1
        };

        account.Credit(initialDeposit, "Initial deposit on account opening");

        account._domainEvents.Add(new AccountOpenedDomainEvent(
            account.Id, account.Number.Value, customerId, initialDeposit));

        return account;
    }

    // ─── Business Methods ──────────────────────────────────────────────────
    public void Credit(Money amount, string description)
    {
        EnsureActive();
        GuardAgainstInvalidAmount(amount);

        Balance = Balance.Add(amount);
        Version++;

        _domainEvents.Add(new AccountCreditedDomainEvent(
            Id, Number.Value, amount, Balance, description));
    }

    public void Debit(Money amount, string description)
    {
        EnsureActive();
        GuardAgainstInvalidAmount(amount);
        EnsureSufficientFunds(amount);

        Balance = Balance.Subtract(amount);
        Version++;

        _domainEvents.Add(new AccountDebitedDomainEvent(
            Id, Number.Value, amount, Balance, description));
    }

    public void Freeze(string reason)
    {
        if (Status == AccountStatus.Closed)
            throw new DomainException("Cannot freeze a closed account.");

        Status = AccountStatus.Frozen;
        Version++;

        _domainEvents.Add(new AccountFrozenDomainEvent(Id, Number.Value, reason));
    }

    public void Close()
    {
        EnsureActive();
        if (Balance.Amount > 0)
            throw new DomainException($"Cannot close account with remaining balance of {Balance}. Please withdraw first.");

        Status    = AccountStatus.Closed;
        ClosedAt  = DateTime.UtcNow;
        Version++;

        _domainEvents.Add(new AccountClosedDomainEvent(Id, Number.Value));
    }

    // ─── Guards ────────────────────────────────────────────────────────────
    private void EnsureActive()
    {
        if (Status == AccountStatus.Closed)
            throw new DomainException($"Account {Number} is closed.");
        if (Status == AccountStatus.Frozen)
            throw new DomainException($"Account {Number} is frozen. Please contact your branch.");
    }

    private static void GuardAgainstInvalidAmount(Money amount)
    {
        if (amount.Amount <= 0)
            throw new DomainException("Amount must be positive.");
        if (amount.Amount > 10_000_000m)
            throw new DomainException("Single transaction limit is ₹1,00,00,000.");
    }

    private void EnsureSufficientFunds(Money amount)
    {
        var minimumBalance = GetMinimumBalance(Type);
        var projectedBalance = Balance.Amount - amount.Amount;

        if (projectedBalance < minimumBalance)
            throw new InsufficientFundsException(
                Balance.Amount, amount.Amount, minimumBalance);
    }

    private static decimal GetMinimumBalance(AccountType type) => type switch
    {
        AccountType.Savings      => 500m,
        AccountType.Current      => 0m,
        AccountType.FixedDeposit => 0m,   // Cannot withdraw from FD before maturity anyway
        _ => 0m
    };

    private static decimal GetDefaultRate(AccountType type) => type switch
    {
        AccountType.Savings      => 3.5m,
        AccountType.Current      => 0m,
        AccountType.FixedDeposit => 6.5m,
        _ => 2m
    };
}
```

---

## 19.5 The Transfer Use Case – Complete Implementation

This is the most complex banking operation. It demonstrates ALL concepts in one flow.

```csharp
// TransferCommand.cs
public record TransferCommand(
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount,
    string Currency,
    string Description,
    string? IdempotencyKey
) : IRequest<Result<TransferResponse>>;

// TransferCommandHandler.cs
public class TransferCommandHandler : IRequestHandler<TransferCommand, Result<TransferResponse>>
{
    private readonly IAccountRepository _repository;
    private readonly IEventBus _eventBus;
    private readonly IIdempotencyService _idempotency;
    private readonly ILogger<TransferCommandHandler> _logger;

    public TransferCommandHandler(
        IAccountRepository repository,
        IEventBus eventBus,
        IIdempotencyService idempotency,
        ILogger<TransferCommandHandler> logger)
    {
        _repository  = repository;
        _eventBus    = eventBus;
        _idempotency = idempotency;
        _logger      = logger;
    }

    public async Task<Result<TransferResponse>> Handle(
        TransferCommand request, CancellationToken cancellationToken)
    {
        // ─── Step 1: Idempotency Check ──────────────────────────────────────
        if (request.IdempotencyKey is not null)
        {
            var cached = await _idempotency.GetAsync<TransferResponse>(request.IdempotencyKey);
            if (cached is not null)
            {
                _logger.LogInformation("Returning cached transfer result for key {Key}", request.IdempotencyKey);
                return Result<TransferResponse>.Success(cached);
            }
        }

        // ─── Step 2: Load Aggregates ─────────────────────────────────────────
        var fromAccount = await _repository.GetByIdAsync(request.FromAccountId, cancellationToken);
        var toAccount   = await _repository.GetByIdAsync(request.ToAccountId, cancellationToken);

        if (fromAccount is null)
            return Result<TransferResponse>.Failure("Source account not found.", "SOURCE_NOT_FOUND");
        if (toAccount is null)
            return Result<TransferResponse>.Failure("Destination account not found.", "DEST_NOT_FOUND");

        // ─── Step 3: Apply Domain Logic (in canonical order to prevent deadlocks) ─
        var amount = new Money(request.Amount, request.Currency);

        // Always process accounts in ascending ID order to prevent deadlocks
        var (firstAccount, secondAccount, isFromFirst) =
            fromAccount.Id < toAccount.Id
                ? (fromAccount, toAccount, true)
                : (toAccount, fromAccount, false);

        var txnRef = $"TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        if (isFromFirst)
        {
            firstAccount.Debit(amount, $"Transfer to {toAccount.Number}: {request.Description}");
            secondAccount.Credit(amount, $"Transfer from {fromAccount.Number}: {request.Description}");
        }
        else
        {
            secondAccount.Debit(amount, $"Transfer to {toAccount.Number}: {request.Description}");
            firstAccount.Credit(amount, $"Transfer from {fromAccount.Number}: {request.Description}");
        }

        // ─── Step 4: Persist ─────────────────────────────────────────────────
        await _repository.UpdateAsync(fromAccount, cancellationToken);
        await _repository.UpdateAsync(toAccount, cancellationToken);

        // ─── Step 5: Publish Integration Events ──────────────────────────────
        await _eventBus.PublishAsync(new TransferCompletedIntegrationEvent
        {
            FromAccountId   = fromAccount.Id,
            ToAccountId     = toAccount.Id,
            Amount          = request.Amount,
            Currency        = request.Currency,
            TransactionRef  = txnRef,
            OccurredAt      = DateTime.UtcNow
        }, cancellationToken);

        // ─── Step 6: Build and Cache Response ────────────────────────────────
        var response = new TransferResponse(
            TransactionReference: txnRef,
            FromAccountNumber:    fromAccount.Number.Value,
            ToAccountNumber:      toAccount.Number.Value,
            Amount:               request.Amount,
            ProcessedAt:          DateTime.UtcNow);

        if (request.IdempotencyKey is not null)
            await _idempotency.SetAsync(request.IdempotencyKey, response, TimeSpan.FromHours(24));

        _logger.LogInformation(
            "Transfer {TxnRef}: {Amount} from {From} to {To}",
            txnRef, request.Amount, fromAccount.Number, toAccount.Number);

        return Result<TransferResponse>.Success(response);
    }
}
```

---

## 19.6 API Design – RESTful Banking API

```text
NeoBank API v1 – Complete Endpoint Reference

CUSTOMERS:
  GET    /api/v1/customers                    → List customers (paginated)
  GET    /api/v1/customers/{id}               → Get customer details
  POST   /api/v1/customers                    → Create customer
  PUT    /api/v1/customers/{id}               → Update customer
  DELETE /api/v1/customers/{id}               → Deactivate customer
  GET    /api/v1/customers/{id}/accounts      → Get customer's accounts

ACCOUNTS:
  GET    /api/v1/accounts/{number}            → Get account details
  POST   /api/v1/accounts                     → Open new account
  POST   /api/v1/accounts/{number}/deposit    → Deposit funds
  POST   /api/v1/accounts/{number}/withdraw   → Withdraw funds
  POST   /api/v1/accounts/{number}/transfer   → Transfer funds
  GET    /api/v1/accounts/{number}/statement  → Get account statement
  POST   /api/v1/accounts/{number}/close      → Close account
  POST   /api/v1/accounts/{number}/freeze     → Freeze account (admin)

LOANS:
  GET    /api/v1/loans/{number}               → Get loan details
  POST   /api/v1/loans/applications           → Apply for loan
  GET    /api/v1/loans/applications/{id}      → Get application status
  POST   /api/v1/loans/applications/{id}/approve → Approve loan (manager)
  GET    /api/v1/loans/{number}/emi-schedule  → Get EMI schedule
  POST   /api/v1/loans/{number}/pay-emi       → Pay EMI

AUTH:
  POST   /api/v1/auth/login                   → Login (returns JWT)
  POST   /api/v1/auth/refresh                 → Refresh access token
  POST   /api/v1/auth/logout                  → Logout (invalidate token)
  POST   /api/v1/auth/change-password         → Change password

ADMIN:
  GET    /api/v1/admin/audit-logs             → Search audit logs
  GET    /api/v1/admin/reports/daily-summary  → Daily transaction summary
  POST   /api/v1/admin/interest/process       → Run interest processing

HEALTH:
  GET    /health/live                         → Liveness probe
  GET    /health/ready                        → Readiness probe
  GET    /metrics                             → Prometheus metrics
```

---

## 19.7 The Complete Architecture Summary

```text
CONCEPTS USED IN NEOBANK:

FROM PHASE 3:  Controllers, Routing, Action Results, DTOs
FROM PHASE 4:  Middleware pipeline, Dependency Injection
FROM PHASE 5:  Repository Pattern, Service Layer
FROM PHASE 6:  SQL Server schema, Indexes, Stored Procs, Transactions
FROM PHASE 7:  EF Core with AsNoTracking, Compiled Queries, Migrations
FROM PHASE 8:  MongoDB for Audit Logs, TTL indexes
FROM PHASE 9:  SOLID principles throughout every service
FROM PHASE 10: Strategy (interest calc), Decorator (caching), Facade (account opening)
FROM PHASE 11: Clean Architecture (4 layers, strict dependency rules)
FROM PHASE 12: CQRS with MediatR (Commands for writes, Queries for reads)
FROM PHASE 13: Event-Driven (MassTransit + RabbitMQ), Saga (loan disbursement)
FROM PHASE 14: JWT Auth, Refresh Tokens, Role/Policy authorization
FROM PHASE 15: Redis caching, Rate Limiting, Performance optimization
FROM PHASE 16: Serilog, Correlation IDs, OpenTelemetry, Health Checks
FROM PHASE 17: Unit + Integration tests with TestContainers
FROM PHASE 18: Docker, Kubernetes, GitHub Actions CI/CD
```

---

## 19.8 Senior Architect Interview Questions (Final)

**System Design:**
1. Design a system that processes 1 million transactions per day with zero data loss. What are your key architectural decisions?
2. How would you implement distributed locking to prevent race conditions in a banking transfer?
3. Design the data model for a core banking system that needs to support multiple currencies, regulatory reporting, and 10-year data retention.

**Trade-off Questions:**
1. Monolith vs Microservices for a new banking startup: what would you choose and why?
2. When would you choose Event Sourcing over a traditional CRUD database?
3. Your team wants to adopt GraphQL instead of REST for the banking API. What are the security concerns?

**Performance and Scalability:**
1. Your transfer endpoint is handling 10,000 requests/second. The database is the bottleneck. Walk me through your optimization process.
2. How would you implement a read model for a dashboard that shows real-time account balances for 1 million customers?
3. Design a solution for handling bank holidays and time zones in an international payment system.

**Security:**
1. A PEN test found that your JWT tokens can be decoded to read customer balance. Is this a security vulnerability? Explain.
2. How would you implement PCI-DSS compliance for credit card data in a .NET API?
3. Your banking API is being attacked with credential stuffing. Design a defense system.

---

## 19.9 Your Career Path as a .NET Enterprise Developer

```text
AFTER COMPLETING THIS COURSE:

JUNIOR DEVELOPER (0-2 years):
  ✅ You can build CRUD APIs with Entity Framework Core
  ✅ You understand REST, HTTP, and JSON
  ✅ You know basic DI and can write unit tests

INTERMEDIATE DEVELOPER (2-4 years):
  ✅ You can design layered architectures (N-Layer)
  ✅ You understand SOLID and apply design patterns
  ✅ You can implement JWT authentication and basic caching

SENIOR DEVELOPER (4-7 years):
  ✅ You design Clean Architecture solutions
  ✅ You implement CQRS with MediatR and domain events
  ✅ You can write comprehensive tests (unit + integration)
  ✅ You understand performance optimization deeply

PRINCIPAL ENGINEER / ARCHITECT (7+ years):
  ✅ You design multi-service architectures
  ✅ You implement event-driven systems with guaranteed delivery
  ✅ You make technology trade-off decisions (NoSQL vs SQL, monolith vs services)
  ✅ You enforce architectural constraints through team practices and tooling
  ✅ You mentor others and set technical standards

NEXT STEPS:
  → Apply these patterns in a real project (use this code as a template)
  → Contribute to open source .NET projects
  → Study: Distributed Systems by Martin Kleppmann
  → Study: Domain-Driven Design by Eric Evans
  → Pursue: Microsoft Azure Developer Associate certification
  → Pursue: AWS Solutions Architect certification
```

---

## 19.10 Closing Note from the Architect

This course took you from `dotnet new webapi` to a production-grade enterprise banking system in 19 phases. Every pattern, every interface, every design decision here mirrors what real companies use to build systems that process billions of dollars.

The code is not the goal. The goal is understanding **why** the code is structured this way. When you understand the **why**, you can apply these principles to any domain, any framework, any language.

The best engineers are not those who know the most syntax. They are the ones who ask the best questions: "Why are we building this?", "What happens when this fails?", "How will we maintain this in 3 years?"

You now have the vocabulary and the patterns. Build something real, fail fast, learn deeply.

— *Your Senior Architect*

---

> **COURSE COMPLETE** — You have mastered ASP.NET Core Web API from beginner to Enterprise Architect.
