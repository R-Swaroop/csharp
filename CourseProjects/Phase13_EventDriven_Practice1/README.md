# Phase 13 Practice Assignment: Event-Driven Architecture

## Objective
To understand how to decouple services using MassTransit and an Integration Event.

## Prerequisites
- You should have reviewed **Phase 13: Event-Driven Architecture**.

## Instructions

### Step 1: Set Up the Project
Run the following commands to create a web API and install MassTransit:
```powershell
dotnet new webapi -n EventDrivenPractice -f net8.0
cd EventDrivenPractice
dotnet add package MassTransit
```

### Step 2: Define the Event
1. Create a `Contracts` folder.
2. Create an interface `IFundsTransferredEvent` with properties for `FromAccount`, `ToAccount`, and `Amount`.

### Step 3: Create the Publisher (Producer)
1. Create a `Controllers/TransferController.cs`.
2. Inject `IPublishEndpoint` (from MassTransit) into the controller.
3. Create a `POST` endpoint that accepts a transfer request, and then calls `_publishEndpoint.Publish<IFundsTransferredEvent>(new { ... })`.

### Step 4: Create the Consumer
Imagine this is a completely different microservice (like a Fraud Detection service).
1. Create a `Consumers` folder.
2. Create `FraudCheckConsumer.cs` that implements `IConsumer<IFundsTransferredEvent>`.
3. In the `Consume` method, write a `Console.WriteLine` indicating that the fraud check is analyzing the transfer asynchronously.

### Step 5: Wire it up
1. In `Program.cs`, configure MassTransit using the in-memory test transport (since you may not have RabbitMQ installed locally):
```csharp
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<FraudCheckConsumer>();
    x.UsingInMemory((context, cfg) =>
    {
        cfg.ConfigureEndpoints(context);
    });
});
```

## Verification
- Run the API (`dotnet run`).
- Make a POST request to your transfer endpoint.
- Look at the console output. You should see your API return a `200 OK` response *before* or exactly when the `FraudCheckConsumer` logs its message, demonstrating asynchronous decoupling.
