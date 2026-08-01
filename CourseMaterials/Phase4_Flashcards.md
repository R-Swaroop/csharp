# Phase 4: ASP.NET Core Internal Architecture - Flashcards

These flashcards are designed to help you study the internal architecture of ASP.NET Core, an essential topic for senior developers and architects.

---

## Flashcard 1: Kestrel
**Question:** What is Kestrel and why is it used instead of IIS directly?
**Answer:** Kestrel is ASP.NET Core's cross-platform, high-performance HTTP web server. Unlike IIS (which is Windows-only), Kestrel runs natively on Linux, macOS, and Docker containers, making the application truly cross-platform.

---

## Flashcard 2: Middleware Pipeline
**Question:** Describe the "Onion Model" of the Middleware pipeline.
**Answer:** An HTTP request enters the pipeline and passes through middleware in a specific order (like layers of an onion). A middleware can run code before calling the `next()` delegate, and it can run code after `next()` returns as the response travels back out through the same layers.

---

## Flashcard 3: Custom Middleware Implementation
**Question:** In a custom middleware class, what method must be implemented to process the request?
**Answer:** The `InvokeAsync(HttpContext context)` method (or simply `Invoke`).

---

## Flashcard 4: Global Exception Handling
**Question:** Why is a Global Exception Handling Middleware considered a production best practice?
**Answer:** It acts as a single safety net wrapping all subsequent middleware and controllers in a `try/catch` block. This prevents the server from crashing, ensures exceptions are logged centrally, and guarantees a standardized JSON error response (e.g., Problem Details format) is sent to the client.

---

## Flashcard 5: Dependency Injection Lifetimes
**Question:** What are the three Dependency Injection service lifetimes in ASP.NET Core?
**Answer:** 
1. **Transient:** A new instance is created every time the service is requested.
2. **Scoped:** One instance is created per HTTP request and shared throughout that request.
3. **Singleton:** A single instance is created for the lifetime of the application.

---

## Flashcard 6: Captive Dependency Problem
**Question:** What is a "Captive Dependency" in the context of DI?
**Answer:** This occurs when a service with a longer lifetime (e.g., Singleton) takes a dependency on a service with a shorter lifetime (e.g., Scoped). The Scoped service is "captured" and effectively becomes a Singleton, which can lead to data leaks between requests or thread-safety issues.
