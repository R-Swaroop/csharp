# Phase 12: CQRS & MediatR - Flashcards

These flashcards are designed to help you study the core concepts from Phase 12.

---

## Flashcard 1: The Problem with Traditional CRUD
**Question:** Why does traditional CRUD struggle at enterprise scale?
**Answer:** In traditional CRUD, the same model is used for both reading and writing. As the application grows, read operations usually far outnumber write operations, but they are forced to use the same complex, heavy data models and share the same performance bottlenecks.

---

## Flashcard 2: CQRS Definition
**Question:** What does CQRS stand for, and what is its core principle?
**Answer:** Command Query Responsibility Segregation. It dictates that the data models and code paths used to update data (Commands) should be strictly separated from the models and code paths used to read data (Queries).

---

## Flashcard 3: Commands vs Queries
**Question:** In CQRS, what is the difference between a Command and a Query?
**Answer:** 
- **Command:** Modifies state (INSERT, UPDATE, DELETE). Should not return business data (only a success/failure status or an ID).
- **Query:** Reads state (GET). Does NOT modify any data. Returns DTOs optimized for the UI.

---

## Flashcard 4: MediatR
**Question:** What is MediatR and why is it used with CQRS?
**Answer:** MediatR is a popular .NET library that implements the Mediator pattern. It decouples the API Controllers from the business logic by allowing the Controller to simply "send" a Command/Query object, which MediatR then routes to the correct, isolated Handler class.

---

## Flashcard 5: Simple CQRS vs Full CQRS
**Question:** What is the difference between "Simple CQRS" and "Full CQRS"?
**Answer:** Simple CQRS uses separate read/write models in the *code*, but they still interact with the exact same underlying database. Full CQRS uses entirely separate *databases* (e.g., SQL Server for writes, Redis/ElasticSearch for reads) and relies on eventual consistency to sync them.
