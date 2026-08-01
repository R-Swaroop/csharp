# Phase 17: Testing - Flashcards

These flashcards are designed to help you study the core concepts from Phase 17.

---

## Flashcard 1: The Testing Pyramid
**Question:** Describe the Testing Pyramid and the general ratio of tests.
**Answer:** The pyramid consists of Unit Tests at the bottom (fast, isolated, many), Integration Tests in the middle (test with DB/infrastructure, medium speed, fewer), and E2E Tests at the top (test full system via UI/API, slow, very few). A common goal is ~70% unit, ~20% integration, ~10% E2E.

---

## Flashcard 2: Unit Tests
**Question:** What should you mock in a Unit Test for a Service class?
**Answer:** You should mock any external dependency. This includes Repositories, Database Contexts, HTTP Clients, Email Senders, and the system Clock. You ONLY want to test the pure business logic inside the Service.

---

## Flashcard 3: Mocking Frameworks
**Question:** What is the purpose of the `Moq` library in .NET?
**Answer:** Moq is used to create "fake" implementations of interfaces during unit testing. For example, instead of hitting a real database, you can use Moq to create an `IAccountRepository` that returns a hardcoded account when `GetById()` is called.

---

## Flashcard 4: Integration Tests
**Question:** What is `WebApplicationFactory` used for in ASP.NET Core?
**Answer:** It is used for Integration Testing. It spins up an in-memory test server of your actual API. You can use it to send real HTTP requests to your endpoints and test the full pipeline (Middleware, Controllers, EF Core) without deploying the app.

---

## Flashcard 5: TestContainers
**Question:** Why use TestContainers instead of an In-Memory Database for integration testing?
**Answer:** EF Core's In-Memory provider doesn't behave exactly like a real relational database (e.g., it doesn't enforce referential integrity or support raw SQL). TestContainers uses Docker to spin up a *real* temporary SQL Server instance just for the test run, ensuring your tests are 100% accurate.
