# Phase 10 Practice Assignment: Strategy Pattern

## Objective
To understand how the Strategy Pattern can replace complex `if/else` logic, making the code adhere to the Open/Closed Principle.

## Prerequisites
- You should have reviewed **Phase 10: Design Patterns**.

## Instructions

### Step 1: Analyze the Problem
Open the provided `TaxCalculator.cs` file. It currently uses a large `switch` statement to calculate taxes based on different country codes. If a new country is added, the `TaxCalculator` class must be modified.

### Step 2: Implement the Strategy Pattern
1. Create an interface called `ITaxStrategy` with a method `decimal CalculateTax(decimal amount)`.
2. Create three classes that implement this interface:
   - `UsTaxStrategy` (10% tax)
   - `UkTaxStrategy` (20% tax)
   - `IndiaTaxStrategy` (18% tax)

### Step 3: Refactor the Context Class
Refactor the `TaxCalculator` class so that it no longer uses the `switch` statement.
Instead, it should accept an `ITaxStrategy` in its constructor (or in the calculate method) and delegate the calculation to that strategy.

### Step 4 (Bonus): Implement a Factory
Create a `TaxStrategyFactory` that takes a country code string (e.g., "US") and returns the correct `ITaxStrategy` implementation.

## Verification
- Write a quick `Program.cs` that instantiates the strategies and verifies that the `TaxCalculator` correctly computes the tax for a $100 amount for each country.
