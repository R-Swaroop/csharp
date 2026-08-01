# Phase 7 Practice Assignment: Entity Framework Core

## Objective
Practice configuring Entity Framework Core by creating a `DbContext` and setting up entity relationships (One-to-Many).

## Prerequisites
- You should have reviewed **Phase 7: Entity Framework Core**.

## Instructions

### Step 1: Create the Project
Run the following commands in this folder to scaffold a project and install the EF Core packages:
```powershell
dotnet new webapi -n EFCorePractice -f net8.0
cd EFCorePractice
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Microsoft.EntityFrameworkCore.Tools
```

### Step 2: Create the Entities
1. Create a `Models` folder.
2. Create `Blog.cs` with `Id` (int), `Url` (string), and a navigation property: `public List<Post> Posts { get; set; }`
3. Create `Post.cs` with `Id` (int), `Title` (string), `Content` (string), `BlogId` (int), and a navigation property: `public Blog Blog { get; set; }`

### Step 3: Create the DbContext
1. Create a `Data` folder.
2. Create `AppDbContext.cs` that inherits from `DbContext`.
3. Add `DbSet<Blog>` and `DbSet<Post>`.
4. Override `OnConfiguring` (for this simple practice) or use Dependency Injection in `Program.cs` to set up the connection string.

### Step 4: Create Migrations
Run the EF Core CLI tools to create your first migration and update the database:
```powershell
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Verification
- Check your SQL Server (using SSMS or Azure Data Studio) to ensure the `Blogs` and `Posts` tables were successfully created with the correct Foreign Key relationship.
