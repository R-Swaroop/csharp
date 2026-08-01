# Phase 5 Practice Assignment 1: Monolithic N-Tier Architecture

## Objective
Your goal is to practice building a Monolithic N-Tier Architecture by implementing the flow for a simple E-Commerce system (Products and Orders). I have already set up the solution and project structure for you: `BankingApi.Web`, `BankingApi.Core`, and `BankingApi.Infrastructure`. (We will use the existing naming for practice).

## Prerequisites
- You should have reviewed **Phase 4** and **Phase 5** course materials.

## Instructions

### Step 1: Define the Domain Entities
1. In the `BankingApi.Core` project, create an `Entities` folder.
2. Create a `Product.cs` class with: `Id`, `Name`, `Price`, and `StockQuantity`.
3. Create an `Order.cs` class with: `Id`, `ProductId`, `Quantity`, and `OrderDate`.

### Step 2: Define the Interfaces
1. In `BankingApi.Core`, create an `Interfaces` folder.
2. Inside it, create `IProductRepository.cs` and `IProductService.cs`.
3. The Repository interface should have: `IEnumerable<Product> GetAll()` and `Product GetById(int id)`.
4. The Service interface should have: `IEnumerable<Product> GetAllProducts()` and `bool PurchaseProduct(int productId, int quantity)`.

### Step 3: Implement the Infrastructure (Repository)
1. In `BankingApi.Infrastructure`, create a `Repositories` folder.
2. Implement `ProductRepository.cs` that implements `IProductRepository`. For now, use an in-memory `static List<Product>` to return mock data.

### Step 4: Implement the Service (Business Logic)
1. In `BankingApi.Infrastructure` (or `BankingApi.Core` if you prefer services there, but typically they go in Infrastructure or a separate Services project; for this practice, put `ProductService` in `BankingApi.Infrastructure/Services`).
2. Implement `ProductService.cs` that implements `IProductService`.
3. Inject `IProductRepository` into `ProductService` via the constructor.
4. Implement `PurchaseProduct`: It should retrieve the product. If `StockQuantity >= quantity`, reduce the stock and return `true`. Otherwise, return `false`.

### Step 5: Wire it up in the Web Layer
1. In `BankingApi.Web/Program.cs`, register your dependencies:
   ```csharp
   builder.Services.AddScoped<IProductRepository, ProductRepository>();
   builder.Services.AddScoped<IProductService, ProductService>();
   ```
2. In `BankingApi.Web/Controllers`, create a `ProductsController`.
3. Inject `IProductService` into the controller.
4. Create a `POST /api/products/{id}/purchase` endpoint that takes a quantity and calls the service. Return `200 OK` on success, or `400 Bad Request` if stock is insufficient.

## Verification
- Build the solution using `dotnet build`.
- Run the API and test the purchase endpoint via Swagger to ensure the layers communicate properly (Controller -> Service -> Repository).
