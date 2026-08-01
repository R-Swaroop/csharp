# Phase 3 Practice Assignment 2: Book Inventory API

## Objective
Solidify your understanding of ASP.NET Core Web APIs by building a Book Inventory management system. You will focus on properly utilizing standard HTTP Status Codes and structuring your endpoints logically.

## Prerequisites
- You should have completed **Phase 3 Practice Assignment 1 (To-Do List API)**.

## Instructions

### Step 1: Clean Up the Default Template
1. Delete `WeatherForecast.cs`.
2. Delete `Controllers/WeatherForecastController.cs`.

### Step 2: Create the Model
1. Create a `Models` folder.
2. Inside `Models`, create `Book.cs` with the following properties:
   - `Id` (int)
   - `Title` (string)
   - `Author` (string)
   - `PublishYear` (int)
   - `Price` (decimal)

### Step 3: Create the Controller
1. Inside `Controllers`, create an API Controller named `BooksController.cs`.
2. Implement an in-memory `static List<Book> _books`. Seed it with 2-3 sample books in the static constructor or field initializer.

### Step 4: Implement Endpoints and Status Codes
You must return the *exact* HTTP status codes specified:

1. **GET `/api/books`**
   - Returns all books.
   - Status: `200 OK`

2. **GET `/api/books/{id}`**
   - Returns a specific book.
   - Status on success: `200 OK`
   - Status if not found: `404 Not Found`

3. **POST `/api/books`**
   - Adds a new book.
   - Requirement: Validate that `Price` is greater than 0. If it is not, return `400 Bad Request` with an error message.
   - Status on success: `201 Created` (Make sure to return the created location or just the object).

4. **DELETE `/api/books/{id}`**
   - Deletes a book.
   - Status on success: `204 No Content`
   - Status if not found: `404 Not Found`

## Verification
- Start the application.
- Use Postman or Swagger to test each endpoint.
- Verify that attempting to add a free book (Price = 0) correctly results in a `400 Bad Request`.

> **Architect's Tip:** When building enterprise APIs, correctly utilizing status codes (like 204 No Content and 400 Bad Request) is essential for the client applications (like React or Mobile apps) to handle errors gracefully.
