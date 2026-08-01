# Phase 13: Event-Driven Architecture — Q&A Practice

> **Focus:** Domain Events, Integration Events, Message Brokers (RabbitMQ/Kafka), Eventual Consistency, Outbox Pattern.

---

## Q1: Domain Events vs Integration Events

**Question:** What is the difference between a Domain Event and an Integration Event?

**Answer:**

```text
DOMAIN EVENTS vs INTEGRATION EVENTS:
┌───────────────────────────┬───────────────────────────┐
│ Domain Event              │ Integration Event         │
├───────────────────────────┼───────────────────────────┤
│ In-process communication  │ Cross-boundary / Broker   │
│ In-memory (MediatR/Bus)  │ Distributed (RabbitMQ)    │
│ Same database transaction │ Across different micro-   │
│                           │ services                  │
│ Synchronous or async in-  │ Always asynchronous via   │
│ process                   │ message broker            │
│ Example:                  │ Example:                  │
│ CustomerCreatedDomainEvent│ CustomerRegisteredMessage │
└───────────────────────────┴───────────────────────────┘
```

---

## Q2: Outbox Pattern

**Question:** How does the Outbox Pattern solve the dual-write problem when publishing events?

**Answer:**

```text
DUAL-WRITE PROBLEM (Without Outbox):
1. DB.SaveChanges() succeeds.
2. PublishToRabbitMQ() fails due to network glitch!
RESULT: DB updated, but downstream microservices NEVER notified! 💥

SOLUTION: THE OUTBOX PATTERN
┌────────────────────────────────────────────────────────┐
│ Single Database Transaction                            │
│ ┌────────────────────────────────────────────────────┐ │
│ │ 1. Save Entity changes (e.g. AccountCreated)       │ │
│ │ 2. Save Event record into `OutboxMessages` table   │ │
│ └────────────────────────────────────────────────────┘ │
└───────────────────────────┬────────────────────────────┘
                            │
              Background Worker (Quartz / BackgroundService)
                            │ Polling / CDC
                            ▼
┌────────────────────────────────────────────────────────┐
│ 3. Read unprocessed Outbox messages                    │
│ 4. Publish to Message Broker (RabbitMQ / Kafka)        │
│ 5. Mark Outbox message as Processed                    │
└────────────────────────────────────────────────────────┘
```

---

## Q3: Idempotent Event Handlers

**Question:** How do you make an event consumer idempotent so processing duplicate messages does not corrupt data?

**Answer:**

```csharp
public class OrderPaidIntegrationEventHandler
    : IIntegrationEventHandler<OrderPaidIntegrationEvent>
{
    private readonly IProcessedMessageRepository _processedRepo;
    private readonly IOrderService _orderService;

    public async Task Handle(OrderPaidIntegrationEvent @event)
    {
        // 1. Check if message was already processed using MessageId
        if (await _processedRepo.ExistsAsync(@event.MessageId))
        {
            return; // Ignore duplicate delivery
        }

        // 2. Process business logic
        await _orderService.FulfillOrderAsync(@event.OrderId);

        // 3. Mark message as processed
        await _processedRepo.MarkAsProcessedAsync(@event.MessageId);
    }
}
```

---

## Q4: Competing Consumers Pattern

**Question:** How does RabbitMQ handle load balancing across multiple API instances using Competing Consumers?

**Answer:**

```text
COMPETING CONSUMERS PATTERN:

                     ┌────────────────────────┐
                     │    RabbitMQ Queue      │
                     │  [M1] [M2] [M3] [M4]   │
                     └───────────┬────────────┘
                                 │
            ┌────────────────────┼────────────────────┐
            │                    │                    │
            ▼                    ▼                    ▼
     ┌─────────────┐      ┌─────────────┐      ┌─────────────┐
     │ Instance A  │      │ Instance B  │      │ Instance C  │
     │ Processes M1│      │ Processes M2│      │ Processes M3│
     └─────────────┘      └─────────────┘      └─────────────┘

• Each message is delivered to EXACTLY ONE consumer instance.
• If Instance B crashes, M2 is re-queued and given to Instance A or C.
```
