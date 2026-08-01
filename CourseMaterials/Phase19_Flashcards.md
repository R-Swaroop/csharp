# Phase 19: Enterprise Banking System - Flashcards

These flashcards are designed to help you study the concepts covered in the NeoBank Capstone project.

---

## Flashcard 1: SLA (Service Level Agreement)
**Question:** What does a 99.99% Availability SLA mean in terms of downtime?
**Answer:** It means the system guarantees "four nines" of uptime, which translates to a maximum of about 4.32 minutes of downtime per month (or ~52 minutes per year). 

---

## Flashcard 2: API Gateway
**Question:** In the NeoBank architecture, what is the role of the API Gateway (e.g., Kong or Ocelot)?
**Answer:** It sits between the client and the microservices. It handles cross-cutting concerns like routing, load balancing, rate limiting, SSL termination, and authentication/token validation before the request ever reaches the internal microservices.

---

## Flashcard 3: Bounded Contexts
**Question:** In Domain-Driven Design (DDD), what is a Bounded Context?
**Answer:** It is a logical boundary that defines where a particular domain model applies. For example, a "Customer" in the Account Context might just need an ID and Name, but a "Customer" in the Loan Context might need Credit Score, Income, and Address. Bounded contexts prevent building massive, monolithic models that try to do everything.

---

## Flashcard 4: Outbox Pattern in NeoBank
**Question:** If the Payment Service needs to deduct a balance (SQL) and notify the Notification Service (RabbitMQ), how does it ensure both happen safely?
**Answer:** Using the Outbox Pattern. The transaction saves the new balance and the `PaymentProcessedEvent` to the SQL database in the *same transaction*. A background worker then reads the event from SQL and safely publishes it to RabbitMQ.

---

## Flashcard 5: The "Big Ball of Mud"
**Question:** How does NeoBank avoid becoming a "Big Ball of Mud" as it scales to 50+ developers?
**Answer:** By strictly enforcing Clean Architecture within each microservice (Dependency Rule) and decoupling the microservices from each other using Event-Driven Architecture (RabbitMQ/MassTransit), so teams can develop and deploy independently.
