# Phase 9: SOLID Principles - Flashcards

These flashcards are designed to help you study the core concepts from Phase 9.

---

## Flashcard 1: Single Responsibility Principle (SRP)
**Question:** What does SRP state, and why is it important?
**Answer:** "A class should have only one reason to change." If a class has multiple responsibilities (e.g., business logic AND database access AND sending emails), a change to one feature might accidentally break the others. SRP keeps classes focused, testable, and maintainable.

---

## Flashcard 2: Open/Closed Principle (OCP)
**Question:** Explain the Open/Closed Principle.
**Answer:** "Software entities should be open for extension, but closed for modification." You should be able to add new functionality (like a new payment method) by adding new classes that implement an interface, rather than modifying existing `if/else` or `switch` statements in existing code.

---

## Flashcard 3: Liskov Substitution Principle (LSP)
**Question:** What is the rule defined by LSP?
**Answer:** "Objects of a superclass shall be replaceable with objects of its subclasses without breaking the application." If you have a base class or interface, any implementation must honor the contract. If an implementation throws a `NotImplementedException`, it violates LSP.

---

## Flashcard 4: Interface Segregation Principle (ISP)
**Question:** Why is Interface Segregation important?
**Answer:** "No client should be forced to depend on methods it does not use." Instead of one massive ("fat") interface with 20 methods, split it into smaller, specific interfaces (e.g., `IPrinter` and `IScanner` instead of `IMultiFunctionDevice`).

---

## Flashcard 5: Dependency Inversion Principle (DIP)
**Question:** Explain the concept of Dependency Inversion.
**Answer:** "High-level modules should not depend on low-level modules. Both should depend on abstractions." Instead of a Service class directly instantiating a specific Repository (e.g., `new SqlCustomerRepository()`), the Service should depend on an interface (e.g., `ICustomerRepository`) which is injected at runtime via Dependency Injection.
