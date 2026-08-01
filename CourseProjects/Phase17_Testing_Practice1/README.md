# Phase 17 Practice Assignment: Unit Testing with xUnit & Moq

## Objective
To practice writing Unit Tests for business logic using xUnit, FluentAssertions, and Moq to mock external dependencies.

## Prerequisites
- You should have reviewed **Phase 17: Testing**.

## Instructions
I have set up a solution with a class library `BankingLogic` and a test project `BankingLogic.Tests`. I also installed the `Moq` and `FluentAssertions` NuGet packages.

### Step 1: Create the Interfaces and Classes
In the `BankingLogic` project:
1. Create an interface `IInterestCalculator` with a method `decimal CalculateInterest(decimal balance)`.
2. Create an interface `IAccountRepository` with a method `void UpdateBalance(int accountId, decimal newBalance)`.
3. Create a class `AccountService`.
   - Inject `IInterestCalculator` and `IAccountRepository` via the constructor.
   - Create a method `ApplyInterest(int accountId, decimal currentBalance)`.
   - The method should calculate the interest, add it to the current balance, and call `UpdateBalance` on the repository with the new balance.

### Step 2: Write the Unit Test
In the `BankingLogic.Tests` project:
1. Delete the default `UnitTest1.cs` and create `AccountServiceTests.cs`.
2. Write a test named `ApplyInterest_ShouldCalculateAndSaveNewBalance()`.
3. **Arrange**: Use `Moq` to mock `IInterestCalculator` (make it return `50` when calculating interest for a balance of `1000`). Mock the `IAccountRepository`. Instatiate the `AccountService` using these mocks.
4. **Act**: Call `ApplyInterest(1, 1000)`.
5. **Assert**: Use Moq's `Verify` method to ensure that `UpdateBalance(1, 1050)` was called exactly once on the repository mock.

## Verification
- Run your tests using the command: `dotnet test`.
- Ensure your test passes!
