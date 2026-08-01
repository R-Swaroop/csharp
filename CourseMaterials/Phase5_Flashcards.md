# Phase 5: Building a Complete Monolithic Banking API - Flashcards

These flashcards are designed to help you study the core concepts of building a Monolithic N-Tier Architecture API from Phase 5.

---

## Flashcard 1: Monolithic Architecture
**Question:** What defines a monolithic architecture?
**Answer:** A monolith is a single deployable unit where all application logic, UI, and backend services live in one process. It is simpler to deploy and debug compared to microservices, making it ideal for starting new projects.

---

## Flashcard 2: N-Layer Architecture
**Question:** What are the three primary layers in an N-Layer API architecture?
**Answer:**
1. **Presentation Layer (Controllers):** Handles HTTP requests, validation, and mapping.
2. **Service Layer (Business Logic):** Contains core business rules and orchestrates repositories.
3. **Repository Layer (Data Access):** Interacts exclusively with the database.

---

## Flashcard 3: Layer Responsibilities
**Question:** Should a Controller class directly query the database using Entity Framework?
**Answer:** No. In an N-Layer architecture, the Controller should only call the Service Layer. The Service Layer then calls the Repository Layer, which contains the Entity Framework database queries. This separates concerns and makes the application testable.

---

## Flashcard 4: Domain Entities
**Question:** What is a Domain Entity?
**Answer:** A Domain Entity (e.g., `Customer`, `Account`) is a C# class that represents the core business data and maps directly to a table in the database.

---

## Flashcard 5: DTOs (Data Transfer Objects)
**Question:** Why do we use DTOs instead of returning Domain Entities directly from the API?
**Answer:** DTOs prevent over-posting (mass assignment vulnerabilities), hide sensitive database fields (like passwords or internal IDs), and allow the API contract to remain stable even if the underlying database schema changes.

---

## Flashcard 6: Project Structure
**Question:** In a multi-project solution, what is the typical dependency flow between the `Web`, `Core`, and `Infrastructure` projects?
**Answer:** 
- `Infrastructure` references `Core`.
- `Web` references both `Core` and `Infrastructure` (to configure Dependency Injection in `Program.cs`).
- `Core` has no dependencies (it is the center of the architecture).
