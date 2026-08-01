# Phase 9 Practice Assignment: SOLID Refactoring

## Objective
To master the SOLID principles by taking a piece of "bad", tightly-coupled code and refactoring it into a clean, testable, and maintainable structure.

## Prerequisites
- You should have reviewed **Phase 9: SOLID Principles**.

## Instructions

### Step 1: Review the Bad Code
In this folder, you will find a file named `BadCode.cs`. Open it and review the `ReportGenerator` class. 
Identify which of the SOLID principles it violates. (Hint: It violates SRP, OCP, and DIP).

### Step 2: Refactor for SRP (Single Responsibility Principle)
The `ReportGenerator` currently generates the data AND saves it to a file. 
- Extract the file saving logic into a new class (e.g., `FileSaver` or `ReportSaver`).

### Step 3: Refactor for OCP (Open/Closed Principle)
The `ReportGenerator` uses a `switch` statement to generate different types of reports (`PDF`, `Excel`). If we want to add a `Word` report, we have to modify the `ReportGenerator` class.
- Create an interface `IReportFormatter` with a method `string Format(string data)`.
- Create classes `PdfReportFormatter` and `ExcelReportFormatter` that implement this interface.

### Step 4: Refactor for DIP (Dependency Inversion Principle)
The `ReportGenerator` should not depend on concrete implementations of the formatter or the saver.
- Inject the `IReportFormatter` (and an `IReportSaver` interface if you created one) into the `ReportGenerator` via its constructor.

## Verification
- Create a `Program.cs` file (or unit test) that instantiates the `ReportGenerator` by injecting the `PdfReportFormatter` and `FileSaver`. 
- Ensure that you can switch to the `ExcelReportFormatter` without touching a single line of code inside `ReportGenerator`.
