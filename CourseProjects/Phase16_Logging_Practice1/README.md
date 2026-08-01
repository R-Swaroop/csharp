# Phase 16 Practice Assignment: Structured Logging with Serilog

## Objective
To replace the default ASP.NET Core logging with Serilog and implement structured logging.

## Prerequisites
- You should have reviewed **Phase 16: Diagnostics & Logging**.

## Instructions

### Step 1: Project Setup
Run the following commands to create a web API and install the Serilog packages:
```powershell
dotnet new webapi -n LoggingPractice -f net8.0
cd LoggingPractice
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package Serilog.Sinks.File
```

### Step 2: Configure Serilog in Program.cs
Modify `Program.cs` to configure Serilog before the `builder.Build()` method. 
Configure it to write to both the Console and a File (`Logs/log.txt`).
Ensure you call `builder.Host.UseSerilog()`.

### Step 3: Implement Structured Logging
1. Create a `Controllers/TransactionController.cs`.
2. Inject `ILogger<TransactionController>` into the constructor.
3. Create a `POST` endpoint for processing a transaction (accept `amount` and `accountId` as parameters).
4. Use structured logging to log the event: 
   `_logger.LogInformation("Processing transaction for {AccountId} with amount {Amount}", accountId, amount);`

## Verification
- Run the API (`dotnet run`).
- Trigger the POST endpoint.
- Verify that your log message appears in the console in a structured format (if you configured the output template) and check that `Logs/log.txt` was created successfully.
