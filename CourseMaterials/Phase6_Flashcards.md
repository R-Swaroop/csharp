# Phase 6: SQL Server Architecture and Design - Flashcards

These flashcards are designed to help you study SQL Server concepts from Phase 6.

---

## Flashcard 1: Buffer Pool vs Disk
**Question:** Why does SQL Server use a Buffer Pool, and what happens during a cache hit?
**Answer:** The Buffer Pool is an in-memory cache of frequently used data pages (8KB chunks). Reading from memory (a cache hit) is thousands of times faster than reading directly from the physical disk files (.mdf).

---

## Flashcard 2: Write-Ahead Logging (WAL)
**Question:** What is the purpose of Write-Ahead Logging in SQL Server?
**Answer:** Before a data page is permanently written to the main data file (.mdf) on disk, the operation is first recorded in the Transaction Log (.ldf). This guarantees durability (the 'D' in ACID) so that if the server crashes, incomplete transactions can be rolled back or completed.

---

## Flashcard 3: Normalization (3NF)
**Question:** What is the primary rule of Third Normal Form (3NF)?
**Answer:** A table is in 3NF if it is already in 2NF, and there are **no transitive dependencies**. This means every non-key column must depend *only* on the primary key, and not on any other non-key column.

---

## Flashcard 4: Clustered Index
**Question:** What makes a Clustered Index unique?
**Answer:** The Clustered Index dictates the physical sort order of the data on the disk. Because data can only be physically sorted one way, a table can only have **one** Clustered Index (usually the Primary Key).

---

## Flashcard 5: Non-Clustered Index
**Question:** How does a Non-Clustered Index find data?
**Answer:** It acts like the index at the back of a book. It is a separate B-tree structure that contains the indexed column's values along with a pointer (row locator) pointing to the actual data row in the clustered index or heap.

---

## Flashcard 6: Covering Index
**Question:** What is a "Covering Index" and why is it beneficial?
**Answer:** A Covering Index includes all the columns requested by a query (often using the `INCLUDE` clause). Because all needed data is in the index itself, SQL Server doesn't need to perform an expensive "Key Lookup" to fetch the rest of the row's data.
