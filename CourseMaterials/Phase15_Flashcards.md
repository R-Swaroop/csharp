# Phase 15: Performance Optimization - Flashcards

These flashcards are designed to help you study the core concepts from Phase 15.

---

## Flashcard 1: Asynchronous Programming
**Question:** Why do we use `async`/`await` in ASP.NET Core? Does it make a single database query run faster?
**Answer:** It does NOT make a single query faster. It frees up the thread pool thread while waiting for I/O (like a DB query or HTTP call to finish) so the web server can handle other concurrent requests. It improves **throughput**, not individual latency.

---

## Flashcard 2: Caching Strategies
**Question:** What is the difference between In-Memory Caching and Distributed Caching?
**Answer:** In-Memory Caching (`IMemoryCache`) stores data in the RAM of the local web server; it is extremely fast but gets wiped on restart and isn't shared across load-balanced servers. Distributed Caching (e.g., Redis) stores data in a separate external service, making it slightly slower but highly available and shared across all servers.

---

## Flashcard 3: Database Indexing
**Question:** How does a Non-Clustered Index improve performance, and what is the downside?
**Answer:** It speeds up `SELECT` queries by providing a fast lookup structure (like a book index) rather than scanning the whole table. The downside is that it slows down `INSERT`, `UPDATE`, and `DELETE` operations because the index must be updated alongside the data.

---

## Flashcard 4: Cancellation Tokens
**Question:** Why should you always pass `CancellationToken` through to EF Core or HTTP Client calls?
**Answer:** If the user closes their browser or navigates away before the request finishes, the `CancellationToken` gets triggered. Passing it down ensures that expensive database queries or downstream API calls are immediately aborted, saving server resources.

---

## Flashcard 5: N+1 Query Problem
**Question:** What is the N+1 Query Problem in Entity Framework Core?
**Answer:** It occurs when you load a list of parent entities (1 query) and then loop through them, lazy-loading their child entities (N queries). This crushes performance. The fix is to use Eager Loading (`.Include()`) to fetch everything in a single SQL query.
