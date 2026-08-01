# Phase 15 Practice Assignment: Performance Optimization

## Objective
To identify and fix severe performance bottlenecks in a Web API controller, specifically targeting synchronous blocking and the Entity Framework N+1 Query Problem.

## Prerequisites
- You should have reviewed **Phase 15: Performance Optimization**.

## Instructions

### Step 1: Analyze the Problem
Open the provided `BadController.cs` file. It contains an endpoint that fetches a list of `Customers` and then iterates through them to get their `Accounts`.

Identify the two major performance flaws:
1. **Thread Blocking:** Where is it blocking the IIS/Kestrel thread pool?
2. **N+1 Query Problem:** How many SQL queries are executed if there are 1,000 customers?

### Step 2: Refactor for Async/Await
- Change the controller action to return `Task<IActionResult>`.
- Replace the synchronous `.ToList()` with the asynchronous `.ToListAsync()` from Entity Framework Core.
- Add `CancellationToken ct` to the method signature and pass it to the DB call.

### Step 3: Refactor the N+1 Query Problem
- The current code uses a `foreach` loop, executing a new query for every customer's accounts.
- Remove the `foreach` loop.
- Use the `.Include()` method (Eager Loading) in the initial query to fetch the `Customers` and their `Accounts` in a single SQL query.

## Verification
- Once refactored, the method should be much shorter (around 2-3 lines of code).
- The method will now execute exactly 1 SQL query, and it will free up the thread pool while waiting for the database to respond.
