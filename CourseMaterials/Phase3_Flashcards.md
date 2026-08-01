# Phase 3: Creating the First API Project - Flashcards

These flashcards are designed to help you study the core concepts from Phase 3.

---

## Flashcard 1: The Program.cs File
**Question:** What is the primary purpose of the `Program.cs` file in an ASP.NET Core 9 Web API?
**Answer:** It is the application entry point. It creates the `WebApplicationBuilder`, registers services into the Dependency Injection container, and configures the HTTP request pipeline (middleware).

---

## Flashcard 2: Dependency Injection Registration
**Question:** Where do you register services like database contexts or custom logic classes in the `Program.cs` file?
**Answer:** Services are registered using `builder.Services` *before* calling `builder.Build()`.

---

## Flashcard 3: Middleware Pipeline Order
**Question:** Does the order in which middleware is added to the pipeline (e.g., `app.UseHttpsRedirection()`, `app.UseAuthorization()`) matter?
**Answer:** Yes, the order is critical. Each request passes through the middleware in the exact order they are registered.

---

## Flashcard 4: Controllers Registration
**Question:** Which two lines of code in `Program.cs` are necessary to enable and use controllers?
**Answer:** `builder.Services.AddControllers();` (to register the services) and `app.MapControllers();` (to add controller routes to the request pipeline).

---

## Flashcard 5: Application Settings
**Question:** What is `appsettings.json` used for, and how does `appsettings.Development.json` interact with it?
**Answer:** `appsettings.json` stores configuration like database connection strings and JWT secrets. `appsettings.Development.json` overrides those base values when running in the Development environment.

---

## Flashcard 6: The .csproj File
**Question:** What does the `<TargetFramework>net9.0</TargetFramework>` tag in the `.csproj` file indicate?
**Answer:** It tells the MSBuild compiler to build the application targeting the .NET 9.0 framework.

---

## Flashcard 7: launchSettings.json
**Question:** Does the `launchSettings.json` file get deployed to the production server?
**Answer:** No. It is strictly used on the developer's local machine to define launch profiles (like the application URL or environment variables) for running/debugging.

---

## Flashcard 8: Implicit Usings
**Question:** What feature is enabled by `<ImplicitUsings>enable</ImplicitUsings>` in the `.csproj` file?
**Answer:** It automatically adds common `using` statements (like `System`, `System.Linq`) so you don't have to manually type them at the top of every C# file.
