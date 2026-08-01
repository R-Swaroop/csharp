# Phase 12: CQRS — Q&A Practice

> **Focus:** Command Query Responsibility Segregation, MediatR, Handlers, Pipeline Behaviors, Read/Write Separation.

---

## Q1: Commands vs Queries

**Question:** What is the core rule of CQRS regarding Commands and Queries?

**Answer:**

```text
CQRS FUNDAMENTAL SEPARATION:

COMMANDS (Write Operations)
┌────────────────────────────────────────────────────────┐
│ • Changes state of the system                         │
│ • Returns void or simple result (Id, Status)           │
│ • Should NOT return complex query data                 │
│ • Examples: CreateCustomerCommand, TransferMoneyCommand│
└────────────────────────────────────────────────────────┘

QUERIES (Read Operations)
┌────────────────────────────────────────────────────────┐
│ • Reads state of the system                            │
│ • Returns DTO / Data                                   │
│ • Must NOT change system state (100% Side-effect free) │
│ • Examples: GetCustomerByIdQuery, GetAccountsListQuery │
└────────────────────────────────────────────────────────┘
```

---

## Q2: MediatR Request Handler Structure

**Question:** Implement a Command and its Handler using MediatR to transfer funds between accounts.

**Answer:**

```csharp
// 1. The Command (Implements IRequest<TResult>)
public record TransferMoneyCommand(
    int FromAccountId,
    int ToAccountId,
    decimal Amount
) : IRequest<TransferResultDto>;

// 2. The Handler (Implements IRequestHandler<TRequest, TResponse>)
public class TransferMoneyCommandHandler
    : IRequestHandler<TransferMoneyCommand, TransferResultDto>
{
    private readonly IAccountRepository _accountRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TransferMoneyCommandHandler(
        IAccountRepository accountRepository,
        IUnitOfWork unitOfWork)
    {
        _accountRepository = accountRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<TransferResultDto> Handle(
        TransferMoneyCommand request,
        CancellationToken cancellationToken)
    {
        var fromAcc = await _accountRepository.GetByIdAsync(request.FromAccountId, cancellationToken)
            ?? throw new NotFoundException("Source account not found");

        var toAcc = await _accountRepository.GetByIdAsync(request.ToAccountId, cancellationToken)
            ?? throw new NotFoundException("Destination account not found");

        fromAcc.Withdraw(request.Amount);
        toAcc.Deposit(request.Amount);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new TransferResultDto(fromAcc.Balance, toAcc.Balance);
    }
}
```

---

## Q3: Pipeline Behaviors in MediatR

**Question:** What is a MediatR Pipeline Behavior, and how does it replace cross-cutting concerns?

**Answer:**

```text
MEDIATR PIPELINE BEHAVIOR FLOW:
┌─────────────────────────────────────────────────────────┐
│ Incoming Command / Query                                │
└───────────────────────────┬─────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────┐
│ LoggingBehavior (Logs Request Start & Execution Time)   │
└───────────────────────────┬─────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────┐
│ ValidationBehavior (Runs FluentValidation Rules)        │
└───────────────────────────┬─────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────┐
│ TransactionBehavior (Opens DB Transaction)              │
└───────────────────────────┬─────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────┐
│ Actual Handler (Executes Business Logic)                │
└─────────────────────────────────────────────────────────┘
```

**Implementation of Validation Pipeline Behavior:**
```csharp
public class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var validationResults = await Task.WhenAll(
                _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

            var failures = validationResults
                .SelectMany(r => r.Errors)
                .Where(f => f != null)
                .ToList();

            if (failures.Count != 0)
                throw new ValidationException(failures);
        }

        return await next(); // Proceed to next behavior or handler
    }
}
```

---

## Q4: Separate Read and Write Databases in CQRS

**Question:** Why do advanced CQRS architectures use separate read and write databases?

**Answer:**

```text
SEPARATE READ/WRITE DATABASE ARCHITECTURE:

                     ┌─────────────────────┐
                     │     Web API / UI    │
                     └──────────┬──────────┘
                                │
               ┌────────────────┴────────────────┐
               │                                 │
        Command (Write)                   Query (Read)
               │                                 │
               ▼                                 ▼
┌──────────────────────────────┐  ┌──────────────────────────────┐
│ Write DB (SQL Server)        │  │ Read DB (MongoDB / Redis)    │
│ Normalized (3NF)             │  │ Denormalized (Pre-joined DTOs)│
│ Optimized for INSERT/UPDATE  │  │ Optimized for Fast SELECTs   │
└──────────────┬───────────────┘  └──────────────────────────────┘
               │                                 ▲
               │          Async Sync             │
               └────────── (Events) ─────────────┘
```

**Benefits:**
1. **Performance:** Read queries don't run heavy JOINs; data is pre-aggregated.
2. **Scalability:** Scale reads independently (95% of traffic is read-only).
3. **Locking:** Heavy writes on Write DB don't lock reads on Read DB.

---

## Q5: CQRS Pros and Cons

**Question:** When should you NOT use CQRS in a project?

**Answer:**

```text
CQRS DECISION MATRIX:

USE CQRS WHEN:
• High traffic with skewed Read/Write ratio (e.g., 100 reads per 1 write).
• Complex domain with many business rules on writes.
• Multiple UI views needing different formats of the same data.
• Enterprise applications with large dev teams.

DO NOT USE CQRS WHEN:
• Simple CRUD application (adding CQRS adds unnecessary files and boilerplate).
• Small team with simple domain model.
• Real-time immediate consistency across read/write is strictly required without event lag.
```
