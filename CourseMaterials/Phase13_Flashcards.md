# Phase 13: Event-Driven Architecture - Flashcards

These flashcards are designed to help you study the core concepts from Phase 13.

---

## Flashcard 1: Why Event-Driven?
**Question:** What is the primary benefit of Event-Driven Architecture over synchronous REST calls between microservices?
**Answer:** It decouples services. If Service A needs to notify Service B about an event, doing it synchronously means Service A fails if Service B is down. With EDA and a message broker, Service A just publishes the event and succeeds; Service B can process it asynchronously when it's back online.

---

## Flashcard 2: Domain Events vs Integration Events
**Question:** What is the difference between a Domain Event and an Integration Event?
**Answer:** 
- **Domain Event:** Used *within* a single microservice boundary (e.g., using MediatR). It often participates in the same database transaction as the entity.
- **Integration Event:** Used to communicate *across* microservices (e.g., via RabbitMQ). It must survive process crashes.

---

## Flashcard 3: The Outbox Pattern
**Question:** What problem does the Outbox Pattern solve?
**Answer:** The "Dual Write" problem. If you save an entity to SQL Server and then publish an event to RabbitMQ, the network call to RabbitMQ might fail, leaving the system inconsistent. The Outbox pattern saves the event to the *same database* in the same transaction, and a background worker reliably publishes it to RabbitMQ later.

---

## Flashcard 4: MassTransit
**Question:** What is MassTransit?
**Answer:** It is an open-source distributed application framework for .NET. It abstracts away the complexity of raw message brokers (like RabbitMQ or Azure Service Bus), providing features like retries, sagas, and the Outbox pattern out of the box.

---

## Flashcard 5: Sagas
**Question:** What is a Saga in the context of distributed systems?
**Answer:** A Saga is a pattern for managing long-running, distributed transactions across multiple microservices without using traditional 2-phase commits (2PC). If a step fails, the Saga executes compensating transactions to undo previous steps.
