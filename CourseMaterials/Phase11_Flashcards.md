# Phase 11: Clean Architecture - Flashcards

These flashcards are designed to help you study the core concepts from Phase 11.

---

## Flashcard 1: The Dependency Rule
**Question:** What is the fundamental Dependency Rule in Clean Architecture?
**Answer:** Dependencies must ALWAYS point inward. Outer layers (like Web API, Infrastructure) can know about inner layers (Application, Domain). Inner layers must know NOTHING about outer layers.

---

## Flashcard 2: The Domain Layer
**Question:** What does the Domain Layer contain, and what frameworks does it depend on?
**Answer:** It contains enterprise business rules (Entities, Enums, Value Objects). It should be pure C# and depend on absolutely NOTHING (no Entity Framework, no ASP.NET Core).

---

## Flashcard 3: The Application Layer
**Question:** What is the purpose of the Application Layer?
**Answer:** It contains application-specific business rules (Use Cases). It orchestrates the flow of data to and from the domain entities. It defines the Interfaces (like `IRepository`) that outer layers must implement.

---

## Flashcard 4: The Infrastructure Layer
**Question:** How does the Infrastructure Layer interact with the database if the Application Layer isn't allowed to know about it?
**Answer:** The Application Layer defines an interface (e.g., `IAccountRepository`). The Infrastructure Layer implements that interface using Entity Framework Core. The actual implementation is injected at runtime via Dependency Injection.

---

## Flashcard 5: Benefits of Clean Architecture
**Question:** Why go through the trouble of creating 4 separate projects (Api, Application, Domain, Infrastructure) instead of just one?
**Answer:** It creates a highly testable, maintainable system where the core business logic is completely isolated. You can swap out the database, the UI, or external services without touching the core business logic.
