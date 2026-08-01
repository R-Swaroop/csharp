# Phase 10: Design Patterns - Flashcards

These flashcards are designed to help you study the core design patterns from Phase 10.

---

## Flashcard 1: Categories of Design Patterns
**Question:** What are the three main categories of Gang of Four (GoF) design patterns?
**Answer:** 
1. **Creational:** How objects are created (e.g., Singleton, Factory).
2. **Structural:** How objects are composed (e.g., Decorator, Facade).
3. **Behavioral:** How objects communicate (e.g., Strategy, Observer).

---

## Flashcard 2: Singleton Pattern
**Question:** What problem does the Singleton pattern solve, and how is it typically implemented in modern ASP.NET Core?
**Answer:** It ensures a class has only one instance globally (e.g., a shared cache or configuration). In modern ASP.NET Core, instead of using a static `Instance` property, we use the Dependency Injection container: `builder.Services.AddSingleton<IService, Service>();`.

---

## Flashcard 3: Factory Pattern
**Question:** Why use a Factory pattern instead of just using the `new` keyword everywhere?
**Answer:** The Factory pattern abstracts the creation logic. If object creation is complex or involves choosing between multiple implementations based on input (e.g., creating a Credit Card vs Debit Card account), the Factory centralizes that logic, adhering to the Single Responsibility Principle.

---

## Flashcard 4: Decorator Pattern
**Question:** What is the purpose of the Decorator pattern?
**Answer:** It allows you to dynamically attach new behaviors or responsibilities to an object without modifying its core code. For example, adding caching or logging to a repository by "wrapping" the original repository with a decorator class that implements the same interface.

---

## Flashcard 5: Strategy Pattern
**Question:** How does the Strategy pattern help uphold the Open/Closed Principle?
**Answer:** It encapsulates family of algorithms (strategies) into separate classes that implement a common interface. The main context class delegates work to the strategy interface. You can add new behaviors (like a new tax calculation rule) by adding a new strategy class without modifying the existing context class.
