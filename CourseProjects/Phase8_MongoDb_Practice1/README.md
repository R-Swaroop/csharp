# Phase 8 Practice Assignment: MongoDB Integration

## Objective
Learn how to connect a .NET application to MongoDB and perform basic CRUD operations using the official `MongoDB.Driver`.

## Prerequisites
- You should have reviewed **Phase 8: MongoDB**.
- You must have MongoDB installed locally or access to a MongoDB Atlas cluster.

## Instructions

### Step 1: Set Up the Project
Run the following commands to create a console application and install the MongoDB driver:
```powershell
dotnet new console -n MongoPractice -f net8.0
cd MongoPractice
dotnet add package MongoDB.Driver
```

### Step 2: Create the BSON Document Class
1. Create a class called `AuditLog.cs`.
2. Add the following properties:
   ```csharp
   using MongoDB.Bson;
   using MongoDB.Bson.Serialization.Attributes;
   using System;

   public class AuditLog
   {
       [BsonId]
       [BsonRepresentation(BsonType.ObjectId)]
       public string? Id { get; set; }

       public string Action { get; set; } = null!;
       public string Username { get; set; } = null!;
       public DateTime Timestamp { get; set; }
   }
   ```

### Step 3: Write the Connection Code
In `Program.cs`, write the code to connect to MongoDB, get the database, and get the collection:
```csharp
using MongoDB.Driver;

// Connection string (default local)
var client = new MongoClient("mongodb://localhost:27017");

// Get database and collection
var database = client.GetDatabase("BankingDb");
var collection = database.GetCollection<AuditLog>("AuditLogs");
```

### Step 4: Perform CRUD Operations
Append code to `Program.cs` to do the following:
1. **Insert**: Create a new `AuditLog` object and use `collection.InsertOneAsync()` to save it.
2. **Read**: Use `collection.Find(log => log.Username == "admin").ToListAsync()` to retrieve it.
3. **Update**: Update the `Action` property using `collection.UpdateOneAsync()`.
4. **Delete**: Delete the log using `collection.DeleteOneAsync()`.

## Verification
- Run your application using `dotnet run`.
- Use MongoDB Compass to verify that the `BankingDb` database and `AuditLogs` collection were created and that the document was successfully manipulated.
