# Phase 6 Practice Assignment 1: SQL Server Database Design

## Objective
To practice creating a normalized relational database schema in SQL Server. You will design tables, apply constraints, and create indexes for a simplified Online Bookstore.

## Prerequisites
- You should have reviewed **Phase 6: SQL Server Architecture and Design**.

## Instructions

### Step 1: Design the Schema
You need to design a database to track Books, Authors, and Customer Orders. The database must include at least the following tables:
1. `Authors` (Id, Name, Bio)
2. `Books` (Id, Title, Price, AuthorId, PublishedDate)
3. `Customers` (Id, FirstName, LastName, Email)
4. `Orders` (Id, CustomerId, OrderDate, TotalAmount)
5. `OrderItems` (Id, OrderId, BookId, Quantity, UnitPrice)

### Step 2: Write the SQL Script
Open the provided `CreateDatabase.sql` file and write raw T-SQL to achieve the following:

1. **Create the Tables**: Write the `CREATE TABLE` statements for all 5 tables.
2. **Apply Constraints**:
   - Primary Keys on all tables.
   - Foreign Keys (e.g., `Books.AuthorId` -> `Authors.Id`).
   - `Email` in `Customers` must be `UNIQUE`.
   - `Price` in `Books` must be greater than zero (`CHECK` constraint).
3. **Create Indexes**:
   - Write a script to create a Non-Clustered Index on the `Email` column of the `Customers` table to speed up user logins.
   - Write a script to create a Non-Clustered Index on `OrderDate` in the `Orders` table to speed up monthly reporting queries.

### Step 3: Normalization Check
Review your schema. Is it in 3rd Normal Form (3NF)?
- Yes. For example, `UnitPrice` is in `OrderItems` (the price at the time of purchase) rather than only relying on `Books.Price`, preventing historical orders from changing if a book price changes in the future.

## Verification
- If you have SQL Server or LocalDB installed, connect via SSMS or Azure Data Studio and run your `CreateDatabase.sql` script to ensure it executes without syntax errors.
