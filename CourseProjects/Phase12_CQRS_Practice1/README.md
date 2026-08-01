# Phase 12 Practice Assignment: CQRS with MediatR

## Objective
To practice the CQRS pattern by implementing a Command, a Query, and their respective Handlers using the MediatR library.

## Prerequisites
- You should have reviewed **Phase 12: CQRS**.

## Instructions

### Step 1: Project Setup
Run the following commands in this folder to scaffold a project and install MediatR:
```powershell
dotnet new webapi -n CqrsPractice -f net8.0
cd CqrsPractice
dotnet add package MediatR
```

### Step 2: Implement a Command
We want to create a command to "Open an Account".
1. Create a folder `Features/Accounts/Commands`.
2. Create `OpenAccountCommand.cs` that implements `IRequest<int>`. It should have properties for `CustomerName` and `InitialDeposit`.
3. Create `OpenAccountCommandHandler.cs` that implements `IRequestHandler<OpenAccountCommand, int>`.
4. In the handler's `Handle` method, simulate saving to a database by just returning a fake Account ID (e.g., `return Task.FromResult(12345);`).

### Step 3: Implement a Query
We want to query the "Account Balance".
1. Create a folder `Features/Accounts/Queries`.
2. Create `GetAccountBalanceQuery.cs` that implements `IRequest<decimal>`. It should have a property for `AccountId`.
3. Create `GetAccountBalanceQueryHandler.cs` that implements `IRequestHandler<GetAccountBalanceQuery, decimal>`.
4. In the handler's `Handle` method, simulate reading from a database by returning a fixed balance (e.g., `return Task.FromResult(1500.50m);`).

### Step 4: Wire it up in the API
1. In `Program.cs`, register MediatR:
   ```csharp
   builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
   ```
2. Create an `AccountsController`. Inject `IMediator` into the constructor.
3. Create a `POST` endpoint that accepts an `OpenAccountCommand` from the body and sends it via `_mediator.Send(command)`.
4. Create a `GET` endpoint that accepts an `accountId`, constructs a `GetAccountBalanceQuery`, and sends it via `_mediator.Send(query)`.

## Verification
- Run the API (`dotnet run`).
- Use Swagger to test both the POST and GET endpoints to ensure MediatR correctly routes your requests to the Handlers.
