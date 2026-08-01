# Phase 3 Practice Assignment 1: To-Do List API

## Objective
Your goal is to practice building a simple Web API in ASP.NET Core from scratch by creating a To-Do List API. You will learn how to create a controller, define routes, and implement standard HTTP methods.

## Prerequisites
- You should have reviewed **Phase 3: Creating the First API Project**.
- Ensure you understand `Program.cs` and how controllers are mapped.

## Instructions

### Step 1: Create the Model
1. In the root of this project, create a folder called `Models`.
2. Inside `Models`, create a class named `TodoItem.cs`.
3. Give it the following properties:
   - `Id` (int)
   - `Title` (string)
   - `IsCompleted` (bool)

### Step 2: Create the Controller
1. Open the `Controllers` folder (if it exists) or create it.
2. Add a new API Controller (empty) named `TodoController.cs`.
3. Ensure it inherits from `ControllerBase` and has the `[ApiController]` and `[Route("api/[controller]")]` attributes.

### Step 3: Implement In-Memory Storage
1. Inside `TodoController`, create a static list to hold your data (since we haven't learned databases yet).
   ```csharp
   private static readonly List<TodoItem> _todos = new List<TodoItem>();
   ```

### Step 4: Implement HTTP Endpoints
Add the following action methods to your controller:
1. **GET `/api/todo`**: Returns all items in the list.
2. **GET `/api/todo/{id}`**: Returns a specific item by its `Id`. If not found, return `NotFound()`.
3. **POST `/api/todo`**: Accepts a `TodoItem` in the request body, assigns it a new `Id`, adds it to the list, and returns a `201 Created` response with the new item.
4. **PUT `/api/todo/{id}`**: Updates an existing item. If the `id` in the URL doesn't match the body, return `BadRequest()`. If not found, return `NotFound()`.
5. **DELETE `/api/todo/{id}`**: Removes an item from the list. Return `NoContent()` on success.

## Verification
- Run the application (`dotnet run` or F5 in Visual Studio).
- Open the Swagger UI in your browser.
- Test all 5 endpoints to ensure they behave correctly.

> **Challenge:** Try to add custom error logging using `ILogger<TodoController>` when an item is not found!
