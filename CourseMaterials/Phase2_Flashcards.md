# Phase 2: Setting Up the Development Environment - Flashcards

These flashcards are designed to help you study the core concepts from Phase 2.

---

## Flashcard 1: .NET SDK vs Runtime
**Question:** What is the difference between the .NET SDK and the .NET Runtime?
**Answer:** The Runtime is only used to run compiled .NET applications. The SDK (Software Development Kit) includes the compiler (Roslyn), the Runtime (CoreCLR), and the CLI tools (`dotnet`) needed to build and develop apps.

---

## Flashcard 2: CLI Command to Check SDK
**Question:** What command would you run to verify which versions of the .NET SDK are installed on your machine?
**Answer:** `dotnet --list-sdks`

---

## Flashcard 3: SQL Server vs MongoDB
**Question:** Why might an enterprise developer need both SQL Server and MongoDB on their machine?
**Answer:** SQL Server is used for highly structured, relational data (like banking transactions) where ACID compliance is critical. MongoDB is a NoSQL document database used for unstructured or semi-structured data where high scalability and flexible schemas are needed.

---

## Flashcard 4: Postman
**Question:** What is Postman used for in Web API development?
**Answer:** Postman is an API testing and documentation tool used to construct HTTP requests (GET, POST, PUT, DELETE), send them to an API, and view the responses without needing a frontend UI.

---

## Flashcard 5: Docker Desktop
**Question:** What is the purpose of Docker Desktop in the developer toolchain?
**Answer:** Docker allows you to run applications and dependencies (like SQL Server or Redis) in isolated containers, ensuring that the environment is consistent across development, testing, and production.
