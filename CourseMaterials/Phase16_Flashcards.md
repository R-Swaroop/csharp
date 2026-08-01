# Phase 16: Diagnostics & Logging - Flashcards

These flashcards are designed to help you study the core concepts from Phase 16.

---

## Flashcard 1: The Three Pillars of Observability
**Question:** What are the three pillars of observability in a distributed system?
**Answer:** 
1. **Logs** ("What happened?")
2. **Metrics** ("How many?" / "How fast?")
3. **Traces** ("How did this request flow through the system?")

---

## Flashcard 2: Structured Logging
**Question:** Why is Structured Logging (e.g., using Serilog) better than standard text logging?
**Answer:** Standard logging just outputs a flat string. Structured logging preserves the properties as key-value pairs (e.g., `CustomerId=123`). This allows log aggregation tools (like Seq, Elasticsearch) to index the data, making it searchable and queryable.

---

## Flashcard 3: Serilog
**Question:** What is a Serilog "Sink"?
**Answer:** A sink is a destination where Serilog writes the log events. Common sinks include the Console, File, Seq, Elasticsearch, or Application Insights.

---

## Flashcard 4: Global Exception Handling
**Question:** How should you handle unhandled exceptions in an ASP.NET Core API?
**Answer:** You should configure a Global Exception Handler (using custom Middleware or the built-in `IExceptionHandler` in .NET 8). This ensures that no matter where an exception occurs, it is logged securely and the user receives a standardized JSON error response (like a ProblemDetails object) without exposing a stack trace.

---

## Flashcard 5: Correlation IDs
**Question:** What is a Correlation ID and why is it important in microservices?
**Answer:** A Correlation ID is a unique identifier generated when a request first enters the system. It is passed along in HTTP headers to every downstream microservice. When you search your logs for that ID, you can see the complete lifecycle of that specific request across all services.
