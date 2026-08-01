# Phase 11 Practice Assignment: Clean Architecture

## Objective
To understand the Dependency Rule of Clean Architecture by exploring a multi-project solution and correctly placing the provided code snippets.

## Prerequisites
- You should have reviewed **Phase 11: Clean Architecture**.

## Instructions
I have created the `BankingCA` solution with four projects: `BankingCA.Api`, `BankingCA.Application`, `BankingCA.Domain`, and `BankingCA.Infrastructure`. The project references are correctly set up to enforce the Dependency Rule.

Your task is to place the following three C# snippets into the correct projects based on Clean Architecture principles.

### Snippet 1: `Loan.cs`
```csharp
public class Loan 
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public decimal CalculateInterest() => Amount * 0.05m;
}
```
**Task:** Where does this belong? Create the file in the correct project. (Hint: It has no dependencies and contains core enterprise rules).

### Snippet 2: `ILoanRepository.cs`
```csharp
public interface ILoanRepository
{
    Loan GetById(int id);
    void Save(Loan loan);
}
```
**Task:** Where does this belong? Create the file in the correct project. (Hint: It dictates how data is accessed, but doesn't implement it. The Use Cases need to know about it).

### Snippet 3: `LoanRepository.cs`
```csharp
public class LoanRepository : ILoanRepository
{
    public Loan GetById(int id) { /* EF Core logic */ return new Loan(); }
    public void Save(Loan loan) { /* EF Core logic */ }
}
```
**Task:** Where does this belong? Create the file in the correct project. (Hint: It depends on external frameworks and implements the interface).

## Verification
- Run `dotnet build`. If you placed the files correctly, the solution will compile because the project references allow the dependencies.
- If you placed them incorrectly (e.g., putting `LoanRepository` in the `Domain` project), you will get build errors.
