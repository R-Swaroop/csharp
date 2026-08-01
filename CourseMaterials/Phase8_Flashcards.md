# Phase 8: MongoDB - Flashcards

These flashcards are designed to help you study the core concepts from Phase 8.

---

## Flashcard 1: When to Use MongoDB
**Question:** In a banking architecture, what kind of data should be stored in SQL Server vs MongoDB?
**Answer:** SQL Server should handle highly relational, ACID-critical data like customer balances, transactions, and loans. MongoDB should handle unstructured, high-volume, schema-flexible data like audit logs, event stores, and notification templates.

---

## Flashcard 2: MongoDB Terminology
**Question:** What are the MongoDB equivalents for the SQL terms: Database, Table, Row, and Column?
**Answer:** 
- Database -> Database
- Table -> Collection
- Row -> Document (BSON)
- Column -> Field

---

## Flashcard 3: ObjectId
**Question:** What is an `ObjectId` and what are its properties?
**Answer:** It is the default 12-byte primary key (`_id`) used in MongoDB. It is globally unique (generated via timestamp, machine ID, process ID, and counter), and naturally sortable by creation time.

---

## Flashcard 4: BSON
**Question:** What format does MongoDB use to store data?
**Answer:** MongoDB stores data in BSON (Binary JSON). BSON extends standard JSON by adding support for binary types, dates, and other data types that JSON natively lacks.

---

## Flashcard 5: Schema Design - Embedding vs Referencing
**Question:** When designing a MongoDB schema, what is the difference between Embedding and Referencing?
**Answer:** **Embedding** denormalizes data by storing related objects directly inside the parent document (e.g., storing an array of addresses inside the User document). **Referencing** stores related data in a separate collection and keeps a pointer (like a foreign key) to it, similar to relational normalization.
