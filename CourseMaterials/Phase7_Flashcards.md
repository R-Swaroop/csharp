# Phase 7: Entity Framework Core - Flashcards

These flashcards are designed to help you study the core concepts from Phase 7.

---

## Flashcard 1: ORM vs ADO.NET
**Question:** What is an ORM (Object-Relational Mapper) and why do we use EF Core instead of raw ADO.NET?
**Answer:** An ORM like EF Core maps database tables to C# classes automatically. We use it because it reduces boilerplate code, provides a clean LINQ querying interface, handles database migrations, and manages relationships/tracking without manually mapping data from a `SqlDataReader`.

---

## Flashcard 2: EF Core vs Dapper
**Question:** In an enterprise environment, when should you choose Dapper over EF Core?
**Answer:** While EF Core is the default for standard CRUD operations and relationship loading, you should drop to Dapper (a micro-ORM) for extremely performance-critical queries, complex reporting, batch updates of millions of rows, or legacy database integrations where EF Core generates inefficient SQL.

---

## Flashcard 3: DbContext
**Question:** What is the role of the `DbContext` class in EF Core?
**Answer:** The `DbContext` is the central gateway to the database. It manages database connections via a connection pool, tracks changes to entities, handles transactions, and manages migrations.

---

## Flashcard 4: Change Tracker
**Question:** How does EF Core know which records to `UPDATE` in the database when `SaveChangesAsync()` is called?
**Answer:** EF Core has a **Change Tracker**. When it queries data from the database, it keeps a snapshot. When you modify the C# object, the Change Tracker detects the changes. Upon calling `SaveChangesAsync()`, it generates the exact `UPDATE` SQL statement for only the modified fields.

---

## Flashcard 5: AsNoTracking
**Question:** When and why should you use `.AsNoTracking()` in your queries?
**Answer:** You should use `.AsNoTracking()` for read-only queries (like fetching a list of products to display on a UI). It tells the Change Tracker to ignore the loaded entities, which significantly reduces memory usage and improves query speed.
