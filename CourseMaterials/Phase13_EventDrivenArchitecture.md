# Mastering ASP.NET Core Web API
## PHASE 13 – Event-Driven Architecture

> **Principal Architect's Note:** In banking, a single action (like a fund transfer) triggers a cascade of reactions: fraud check, SMS notification, audit log, compliance reporting, ledger update. Event-Driven Architecture decouples these reactions from the core operation, making the system resilient, scalable, and extensible without changing existing code.

---

## 13.1 Why Event-Driven Architecture?

### The Synchronous Problem:
```csharp
// ❌ Synchronous chain – all operations COUPLED and SERIAL
public async Task TransferAsync(TransferRequest request)
{
    await _accountService.DebitAsync(from, amount);    // 20ms
    await _accountService.CreditAsync(to, amount);     // 20ms
    await _fraudService.AnalyzeAsync(transaction);     // 500ms ← slow!
    await _smsService.SendAsync(customer, message);    // 200ms ← network call
    await _auditService.LogAsync(transaction);         // 30ms
    await _reportService.UpdateDashboard(transaction); // 100ms ← slow!
    // Total: ~870ms – user waiting for ALL of this!
    // If smsService is down → transfer FAILS? That's wrong!
}

// ✅ Event-Driven – only the essential operation is synchronous
public async Task TransferAsync(TransferRequest request)
{
    await _accountService.DebitAsync(from, amount);    // 20ms
    await _accountService.CreditAsync(to, amount);     // 20ms
    await _eventBus.PublishAsync(new TransferCompletedEvent(from, to, amount));
    // Total: ~45ms – user gets response immediately!
    // SMS, fraud check, audit happen ASYNCHRONOUSLY in background
    // If SMS service is down → transfer SUCCEEDS, SMS retries later
}
```

---

## 13.2 Domain Events vs Integration Events

```text
┌────────────────────────────────────────────────────────────────────────────┐
│              DOMAIN EVENTS vs INTEGRATION EVENTS                            │
├──────────────────────────┬─────────────────────────────────────────────────┤
│ DOMAIN EVENT             │ INTEGRATION EVENT                               │
├──────────────────────────┼─────────────────────────────────────────────────┤
│ Within a bounded context │ Crosses microservice / process boundaries        │
│ In-process (same app)    │ Out-of-process (message broker)                  │
│ Synchronous or async     │ Always async (fire and forget)                   │
│ Transactional with save  │ Must survive process crashes (Outbox Pattern)    │
│ Example: AccountDebited  │ Example: CustomerRegistered (→ Email service)    │
│ MediatR Notification     │ RabbitMQ / Kafka message                         │
└──────────────────────────┴─────────────────────────────────────────────────┘
```

---

## 13.3 RabbitMQ Architecture

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                        RABBITMQ ARCHITECTURE                                  │
│                                                                               │
│  Producer (Banking API)                                                       │
│    │                                                                          │
│    │  Publish: TransferCompletedEvent                                         │
│    ▼                                                                          │
│  ┌───────────┐   Routes to   ┌─────────────────────────────────────────────┐ │
│  │ Exchange  │ ────────────► │                  Queue                       │ │
│  │ (Topic)   │               │  banking.transfers.completed                 │ │
│  └───────────┘               └─────────┬───────────────────────────────────┘ │
│                                        │                                      │
│                           ┌────────────┴──────────────────┐                  │
│                           │                               │                  │
│                           ▼                               ▼                  │
│                   FraudDetectionService           NotificationService        │
│                   (Consumer 1)                    (Consumer 2)               │
│                   Analyzes transaction            Sends SMS/Email            │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## 13.4 MassTransit + RabbitMQ Setup

MassTransit is the enterprise message broker library for .NET that supports RabbitMQ, Azure Service Bus, and Amazon SQS.

### Install NuGet:
```powershell
dotnet add package MassTransit
dotnet add package MassTransit.RabbitMQ
```

### Integration Event Contracts:
```csharp
// BankingCA.Contracts/Events/TransferCompletedEvent.cs
// This lives in a SHARED project referenced by both producer and consumer.
namespace BankingCA.Contracts.Events;

/// <summary>
/// Published when a fund transfer completes successfully.
/// This is an Integration Event – it crosses process boundaries via RabbitMQ.
/// </summary>
public record TransferCompletedEvent
{
    // Always include a unique event ID for deduplication (Inbox Pattern)
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public string FromAccountNumber { get; init; } = string.Empty;
    public string ToAccountNumber { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string TransactionReference { get; init; } = string.Empty;
    public string CustomerId { get; init; } = string.Empty;
}

public record CustomerRegisteredEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public int CustomerId { get; init; }
    public string CustomerNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
}

public record LoanApprovedEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public string LoanNumber { get; init; } = string.Empty;
    public int CustomerId { get; init; }
    public decimal ApprovedAmount { get; init; }
    public string LoanType { get; init; } = string.Empty;
}
```

---

## 13.5 Publishing Events

### Event Bus Abstraction:
```csharp
// BankingCA.Application/Abstractions/IEventBus.cs
namespace BankingCA.Application.Abstractions;

public interface IEventBus
{
    Task PublishAsync<T>(T @event, CancellationToken ct = default) where T : class;
}

// BankingCA.Infrastructure/Messaging/MassTransitEventBus.cs
using MassTransit;

public class MassTransitEventBus : IEventBus
{
    private readonly IBus _bus;

    public MassTransitEventBus(IBus bus) => _bus = bus;

    public async Task PublishAsync<T>(T @event, CancellationToken ct = default) where T : class
    {
        await _bus.Publish(@event, ct);
    }
}
```

### Publishing in the Transfer Command Handler:
```csharp
public class TransferCommandHandler
    : IRequestHandler<TransferCommand, Result>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IEventBus _eventBus;
    private readonly ILogger<TransferCommandHandler> _logger;

    public TransferCommandHandler(
        IApplicationDbContext dbContext,
        IEventBus eventBus,
        ILogger<TransferCommandHandler> logger)
    {
        _dbContext = dbContext;
        _eventBus  = eventBus;
        _logger    = logger;
    }

    public async Task<Result> Handle(TransferCommand request, CancellationToken cancellationToken)
    {
        var fromAccount = await _dbContext.Accounts
            .FirstOrDefaultAsync(a => a.AccountNumber == request.FromAccountNumber, cancellationToken);
        var toAccount = await _dbContext.Accounts
            .FirstOrDefaultAsync(a => a.AccountNumber == request.ToAccountNumber, cancellationToken);

        if (fromAccount is null) return Result.Failure("Source account not found.", "SOURCE_NOT_FOUND");
        if (toAccount is null)   return Result.Failure("Destination account not found.", "DEST_NOT_FOUND");

        // Apply domain rules (throws DomainException if violated)
        fromAccount.Debit(new Domain.ValueObjects.Money(request.Amount));
        toAccount.Credit(new Domain.ValueObjects.Money(request.Amount));

        var txnRef = $"TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        // Save the core financial operation
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Publish integration event AFTER successful save
        // Side effects (SMS, fraud check) happen asynchronously
        await _eventBus.PublishAsync(new TransferCompletedEvent
        {
            FromAccountNumber    = request.FromAccountNumber,
            ToAccountNumber      = request.ToAccountNumber,
            Amount               = request.Amount,
            TransactionReference = txnRef,
            CustomerId           = fromAccount.CustomerId.ToString()
        }, cancellationToken);

        _logger.LogInformation("Transfer {TxnRef} published to event bus", txnRef);
        return Result.Success();
    }
}
```

---

## 13.6 Consumers (Event Handlers)

### SMS Notification Consumer:
```csharp
// BankingCA.Notifications/Consumers/TransferCompletedConsumer.cs
using MassTransit;
using BankingCA.Contracts.Events;

public class TransferCompletedConsumer : IConsumer<TransferCompletedEvent>
{
    private readonly ISmsProvider _smsProvider;
    private readonly ICustomerRepository _customerRepository;
    private readonly ILogger<TransferCompletedConsumer> _logger;

    public TransferCompletedConsumer(
        ISmsProvider smsProvider,
        ICustomerRepository customerRepository,
        ILogger<TransferCompletedConsumer> logger)
    {
        _smsProvider        = smsProvider;
        _customerRepository = customerRepository;
        _logger             = logger;
    }

    public async Task Consume(ConsumeContext<TransferCompletedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Processing TransferCompletedEvent for {TxnRef}", evt.TransactionReference);

        try
        {
            var customer = await _customerRepository.GetByIdAsync(int.Parse(evt.CustomerId));

            if (customer is not null)
            {
                var message = $"A/c {evt.FromAccountNumber[-4..]}: " +
                              $"₹{evt.Amount:N0} transferred to {evt.ToAccountNumber[-4..]}. " +
                              $"Ref: {evt.TransactionReference}";

                await _smsProvider.SendAsync(customer.PhoneNumber, message);
                _logger.LogInformation("SMS sent to customer {CustomerId}", evt.CustomerId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SMS for transfer {TxnRef}", evt.TransactionReference);
            throw; // MassTransit will retry based on retry policy
        }
    }
}
```

### Fraud Detection Consumer:
```csharp
public class TransferFraudDetectionConsumer : IConsumer<TransferCompletedEvent>
{
    private readonly IFraudDetectionService _fraudService;
    private readonly ILogger<TransferFraudDetectionConsumer> _logger;

    public TransferFraudDetectionConsumer(
        IFraudDetectionService fraudService,
        ILogger<TransferFraudDetectionConsumer> logger)
    {
        _fraudService = fraudService;
        _logger       = logger;
    }

    public async Task Consume(ConsumeContext<TransferCompletedEvent> context)
    {
        var evt = context.Message;

        // Flag large transfers for review (example rule)
        if (evt.Amount >= 100_000m)
        {
            _logger.LogWarning("Large transfer detected: {Amount} for {TxnRef}", evt.Amount, evt.TransactionReference);

            var analysis = await _fraudService.AnalyzeTransferAsync(
                evt.FromAccountNumber, evt.ToAccountNumber, evt.Amount);

            if (analysis.IsSuspicious)
            {
                await _fraudService.FlagForReviewAsync(evt.TransactionReference, analysis.Reason);
                _logger.LogWarning("Transfer {TxnRef} flagged for fraud review: {Reason}",
                    evt.TransactionReference, analysis.Reason);
            }
        }
    }
}
```

---

## 13.7 MassTransit Configuration

### Program.cs (Banking API – Producer):
```csharp
using MassTransit;

builder.Services.AddMassTransit(x =>
{
    // Configure RabbitMQ as the message broker
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });

        // Configure retry policy for the entire bus
        cfg.UseMessageRetry(r => r.Exponential(5,
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(60),
            TimeSpan.FromSeconds(5)));

        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddScoped<IEventBus, MassTransitEventBus>();
```

### Program.cs (Notification Service – Consumer):
```csharp
using MassTransit;

builder.Services.AddMassTransit(x =>
{
    // Register consumers
    x.AddConsumer<TransferCompletedConsumer>(cfg =>
    {
        cfg.UseMessageRetry(r => r.Intervals(
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(15),
            TimeSpan.FromSeconds(60)));
    });

    x.AddConsumer<TransferFraudDetectionConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });

        // Dead Letter Queue: messages that fail all retries go here
        cfg.ReceiveEndpoint("banking.notifications", e =>
        {
            e.ConfigureConsumer<TransferCompletedConsumer>(ctx);
            e.UseDeadLetterQueue("banking.notifications.dlq");
        });

        cfg.ReceiveEndpoint("banking.fraud-detection", e =>
        {
            e.ConfigureConsumer<TransferFraudDetectionConsumer>(ctx);
        });
    });
});
```

---

## 13.8 The Outbox Pattern – Guaranteed Event Delivery

**The Problem:** What if the event is published but then the application crashes BEFORE saving to the database? Or what if saving to the DB succeeds but RabbitMQ is temporarily down?

```text
PROBLEM:
1. Transfer debit/credit saved to DB  ✅
2. Event published to RabbitMQ        ❌ (RabbitMQ down!)
→ SMS never sent, fraud check never run → Inconsistency!

SOLUTION: THE OUTBOX PATTERN
1. Transfer debit/credit saved to DB           ✅
2. Event saved to "Outbox" table in SAME DB    ✅ (atomic with step 1!)
3. Background job reads Outbox table
4. Publishes event to RabbitMQ                 ✅
5. Marks event as published in Outbox          ✅
→ Even if RabbitMQ is down, events are safely stored and retried.
```

### Outbox Table:
```sql
CREATE TABLE OutboxMessages
(
    Id              UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    OccurredAt      DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    ProcessedAt     DATETIME2,          -- NULL = not yet published
    EventType       NVARCHAR(200)       NOT NULL,
    Payload         NVARCHAR(MAX)       NOT NULL,  -- JSON-serialized event
    Error           NVARCHAR(MAX)       -- Last error message if publish failed
);

-- Index for unprocessed messages (this is polled by the background job)
CREATE NONCLUSTERED INDEX IX_OutboxMessages_ProcessedAt
    ON OutboxMessages(ProcessedAt)
    WHERE ProcessedAt IS NULL;
```

### MassTransit has built-in Outbox support:
```csharp
// MassTransit's built-in Outbox with Entity Framework Core
x.AddEntityFrameworkOutbox<BankingDbContext>(o =>
{
    o.UseSqlServer();
    o.UseBusOutbox(); // Automatically routes published messages through outbox
});
```

---

## 13.9 Saga Pattern – Orchestrating Long-Running Processes

A Saga coordinates a sequence of distributed transactions with compensating actions on failure.

**Banking Example:** Loan Disbursement Saga:

```text
LOAN DISBURSEMENT SAGA:
State: Pending → CreditChecked → KycVerified → Approved → Disbursed → Failed

Step 1: Check credit score              → CreditScoreCheckedEvent
Step 2: Verify KYC                      → KycVerifiedEvent
Step 3: Create loan account             → LoanAccountCreatedEvent
Step 4: Disburse funds to account       → FundsDisbursedEvent
Step 5: Send welcome letter             → WelcomeLetterSentEvent

If Step 4 fails:
  Compensate Step 3: Delete loan account
  Compensate Step 2: (KYC already done – no rollback needed)
  Mark Saga as Failed
```

```csharp
// MassTransit Saga State Machine
public class LoanDisbursementStateMachine
    : MassTransitStateMachine<LoanDisbursementState>
{
    public State Pending       { get; private set; } = null!;
    public State CreditChecked { get; private set; } = null!;
    public State KycVerified   { get; private set; } = null!;
    public State Approved      { get; private set; } = null!;
    public State Disbursed     { get; private set; } = null!;
    public State Failed        { get; private set; } = null!;

    public Event<LoanApplicationSubmittedEvent> LoanApplicationSubmitted { get; private set; } = null!;
    public Event<CreditScoreCheckedEvent>       CreditScoreChecked       { get; private set; } = null!;
    public Event<KycVerifiedEvent>              KycVerified_Event        { get; private set; } = null!;
    public Event<FundsDisbursedEvent>           FundsDisbursed           { get; private set; } = null!;
    public Event<DisbursementFailedEvent>       DisbursementFailed       { get; private set; } = null!;

    public LoanDisbursementStateMachine()
    {
        InstanceState(x => x.CurrentState);

        // Correlate messages to the right saga instance by LoanApplicationId
        Event(() => LoanApplicationSubmitted, x =>
            x.CorrelateById(m => m.Message.LoanApplicationId));
        Event(() => CreditScoreChecked, x =>
            x.CorrelateById(m => m.Message.LoanApplicationId));
        Event(() => KycVerified_Event, x =>
            x.CorrelateById(m => m.Message.LoanApplicationId));
        Event(() => FundsDisbursed, x =>
            x.CorrelateById(m => m.Message.LoanApplicationId));

        // State Transitions
        Initially(
            When(LoanApplicationSubmitted)
                .Then(ctx => {
                    ctx.Saga.LoanApplicationId = ctx.Message.LoanApplicationId;
                    ctx.Saga.CustomerId        = ctx.Message.CustomerId;
                    ctx.Saga.LoanAmount        = ctx.Message.Amount;
                })
                .PublishAsync(ctx => ctx.Init<CheckCreditScoreCommand>(new
                {
                    CustomerId = ctx.Saga.CustomerId
                }))
                .TransitionTo(Pending));

        During(Pending,
            When(CreditScoreChecked)
                .If(ctx => ctx.Message.Score >= 650,
                    binder => binder
                        .PublishAsync(ctx => ctx.Init<VerifyKycCommand>(new
                        {
                            ctx.Saga.CustomerId
                        }))
                        .TransitionTo(CreditChecked))
                .Else(binder => binder
                    .Then(ctx => ctx.Saga.FailureReason = "Credit score too low.")
                    .TransitionTo(Failed)
                    .Finalize()));

        During(CreditChecked,
            When(KycVerified_Event)
                .If(ctx => ctx.Message.IsVerified,
                    binder => binder
                        .TransitionTo(Approved)
                        .PublishAsync(ctx => ctx.Init<DisburseFundsCommand>(new
                        {
                            ctx.Saga.LoanApplicationId,
                            ctx.Saga.LoanAmount
                        })))
                .Else(binder => binder
                    .Then(ctx => ctx.Saga.FailureReason = "KYC verification failed.")
                    .TransitionTo(Failed)
                    .Finalize()));

        During(Approved,
            When(FundsDisbursed)
                .TransitionTo(Disbursed)
                .Finalize(),
            When(DisbursementFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Failed)
                .Finalize());

        SetCompletedWhenFinalized();
    }
}

public class LoanDisbursementState : SagaStateMachineInstance
{
    public Guid CorrelationId      { get; set; }
    public string CurrentState     { get; set; } = string.Empty;
    public Guid LoanApplicationId  { get; set; }
    public int CustomerId          { get; set; }
    public decimal LoanAmount      { get; set; }
    public string? FailureReason   { get; set; }
}
```

---

## 13.10 Dead Letter Queue Handling

Messages that fail all retry attempts are sent to the Dead Letter Queue (DLQ).

```csharp
// Consumer for the DLQ – alerts operations team
public class DeadLetterConsumer : IConsumer<Fault<TransferCompletedEvent>>
{
    private readonly IAlertService _alertService;
    private readonly IAuditLogRepository _auditLog;

    public DeadLetterConsumer(IAlertService alertService, IAuditLogRepository auditLog)
    {
        _alertService = alertService;
        _auditLog     = auditLog;
    }

    public async Task Consume(ConsumeContext<Fault<TransferCompletedEvent>> context)
    {
        var originalEvent = context.Message.Message;

        // 1. Log to MongoDB audit log
        await _auditLog.InsertAsync(new AuditLog
        {
            EntityType  = "TransferCompletedEvent",
            EntityId    = originalEvent.TransactionReference,
            Action      = "DeadLetterReceived",
            NewValues   = System.Text.Json.JsonSerializer.Serialize(originalEvent)
        });

        // 2. Alert operations team
        await _alertService.SendCriticalAlertAsync(
            $"[DEAD LETTER] Transfer event failed all retries. " +
            $"TxnRef: {originalEvent.TransactionReference}, " +
            $"Amount: {originalEvent.Amount}. Manual investigation required.");
    }
}
```

---

## 13.11 Docker Compose for Event-Driven Stack

```yaml
# docker-compose.yml
version: '3.9'
services:
  rabbitmq:
    image: rabbitmq:3.13-management
    container_name: banking_rabbitmq
    ports:
      - "5672:5672"    # AMQP port (used by MassTransit)
      - "15672:15672"  # Management UI (http://localhost:15672, guest/guest)
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq
    restart: unless-stopped

  banking-api:
    build: ./BankingCA.Api
    ports:
      - "5000:80"
    environment:
      - ConnectionStrings__DefaultConnection=Server=sqlserver;Database=BankingDb;...
      - RabbitMQ__Host=rabbitmq
    depends_on:
      - rabbitmq
      - sqlserver

  notification-service:
    build: ./BankingCA.Notifications
    environment:
      - RabbitMQ__Host=rabbitmq
    depends_on:
      - rabbitmq

volumes:
  rabbitmq_data:
```

---

## 13.12 Interview Questions (Phase 13)

**Beginner:**
1. What is the difference between synchronous and asynchronous communication in microservices?
2. What is a Dead Letter Queue? Why is it important?
3. What is a message broker and what is RabbitMQ?

**Intermediate:**
1. Explain the difference between Domain Events and Integration Events.
2. What problem does the Outbox Pattern solve? Walk me through the pattern step by step.
3. How does MassTransit's retry policy work? What happens when all retries are exhausted?

**Senior/Architect:**
1. Explain the Saga Pattern. How does it handle partial failures in a distributed transaction?
2. Compare RabbitMQ and Apache Kafka for a high-throughput banking event system. Which would you choose and why?
3. How do you ensure exactly-once event processing in a distributed system (using the Inbox Pattern)?

---

> Phase 13 Complete. Continue to Phase 14.
