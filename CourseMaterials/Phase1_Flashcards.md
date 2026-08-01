# Phase 1: ASP.NET Core Fundamentals - Flashcards

These flashcards are designed to help you study the core concepts from Phase 1. 

---

## Flashcard 1: ASP.NET Core vs .NET Framework
**Question:** What is the primary difference between ASP.NET Core and the legacy .NET Framework?
**Answer:** ASP.NET Core is cross-platform, modular, and high-performance, whereas the legacy .NET Framework was tied strictly to Windows and IIS.

---

## Flashcard 2: REST Principles
**Question:** What are the 5 fundamental constraints of a REST API?
**Answer:** 
1. Client-Server Architecture
2. Statelessness
3. Cacheability
4. Layered System
5. Uniform Interface

---

## Flashcard 3: Statelessness
**Question:** What does "Statelessness" mean in the context of REST?
**Answer:** Every request from the client to the server must contain all information needed to process it. The server does not store any client session state.

---

## Flashcard 4: HTTP vs HTTPS
**Question:** Why is HTTPS mandatory in enterprise applications?
**Answer:** HTTPS encrypts the communication protocol (HTTP over TLS/SSL). It prevents Man-In-The-Middle (MITM) attacks and ensures sensitive data like passwords or JWT tokens are not transmitted in plain text.

---

## Flashcard 5: Safe Methods
**Question:** What is a "Safe" HTTP method? Provide examples.
**Answer:** A safe method is read-only and does not modify resources on the server. Examples include `GET`, `HEAD`, and `OPTIONS`.

---

## Flashcard 6: Idempotency
**Question:** What does "Idempotency" mean for HTTP methods? Is POST idempotent?
**Answer:** An idempotent method yields the same state on the server whether executed once or multiple times (e.g., `PUT`, `DELETE`). `POST` is **not** inherently idempotent (doing it 10 times creates 10 resources).

---

## Flashcard 7: Status Code 401 vs 403
**Question:** What is the difference between a `401 Unauthorized` and `403 Forbidden` response?
**Answer:** `401` means the client is unauthenticated (missing or invalid token). `403` means the client is authenticated, but lacks the necessary permissions to access the resource.

---

## Flashcard 8: API Versioning
**Question:** Why do we need to version APIs, and what is the most common strategy?
**Answer:** We version APIs so that breaking changes don't break existing client applications (like older mobile apps). The most common strategy is URI versioning (e.g., `/api/v1/accounts`).

---

## Flashcard 9: JSON vs XML
**Question:** Why has JSON largely replaced XML in modern REST APIs?
**Answer:** JSON is lightweight, less verbose, and maps natively to JavaScript objects, making it faster and easier to parse than tag-heavy XML.

---

## Flashcard 10: Content Negotiation
**Question:** How does a client tell an API what format (JSON/XML) it expects in the response?
**Answer:** The client sends an `Accept` header in the HTTP request (e.g., `Accept: application/json`).
