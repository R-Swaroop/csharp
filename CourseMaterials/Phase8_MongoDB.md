# Mastering ASP.NET Core Web API
## PHASE 8 – MongoDB: NoSQL for Enterprise Banking

> **Principal Architect's Note:** MongoDB is not a replacement for SQL Server in banking—it is a complement. Relational data (accounts, balances, transactions) lives in SQL Server. Unstructured, high-volume, schema-flexible data (audit logs, event logs, notification templates, document uploads) lives in MongoDB. This phase teaches you when, why, and how to use both together.

---

## 8.1 SQL Server vs MongoDB – When to Use What

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│              SQL SERVER vs MONGODB: DECISION FRAMEWORK                        │
├──────────────────────┬──────────────────────────────────────────────────────┤
│ USE SQL SERVER WHEN: │ USE MONGODB WHEN:                                      │
├──────────────────────┼──────────────────────────────────────────────────────┤
│ Financial data       │ Audit logs (high volume, flexible schema)             │
│ Account balances     │ Notification/email templates                          │
│ Loan calculations    │ Session/token storage                                 │
│ ACID transactions    │ Product catalog (flexible attributes)                 │
│ Complex JOINs        │ Event sourcing / event store                         │
│ Regulatory reports   │ User activity/behavior data                           │
│ Referential integrity│ Log aggregation                                        │
│ Known, fixed schema  │ Frequently changing schema                            │
│ Complex queries      │ Simple CRUD with flexible documents                   │
└──────────────────────┴──────────────────────────────────────────────────────┘

Banking Hybrid Architecture:
  SQL Server → Customers, Accounts, Transactions, Loans (ACID critical)
  MongoDB    → AuditLogs, Notifications, EventLogs, DocumentStorage
```

---

## 8.2 MongoDB Core Concepts

### Terminology Comparison:
```text
┌─────────────────────────────────────────────────────────────┐
│            RELATIONAL vs MONGODB TERMINOLOGY                  │
├──────────────────────┬──────────────────────────────────────┤
│ SQL Server           │ MongoDB                              │
├──────────────────────┼──────────────────────────────────────┤
│ Database             │ Database                             │
│ Table                │ Collection                           │
│ Row/Record           │ Document (BSON)                      │
│ Column               │ Field                                │
│ Primary Key          │ _id (ObjectId by default)            │
│ Index                │ Index                                │
│ JOIN                 │ $lookup (aggregation) / Embedding    │
│ Foreign Key          │ No enforcement (manual in code)      │
│ Stored Procedure     │ No equivalent (aggregation pipeline) │
│ Schema               │ Schema-less (flexible by default)    │
└──────────────────────┴──────────────────────────────────────┘
```

### What is BSON?
BSON (Binary JSON) is the wire format MongoDB uses internally. It is a binary-encoded serialization of JSON-like documents that also supports additional types like Date, Binary, ObjectId.

### ObjectId Structure:
```text
ObjectId: 64-bit9e 2a 7f 3c  00 00 01  a3 b4 c5
          ├────────────────┤ ├───────┤ ├────────┤
          4-byte timestamp  3-byte    3-byte
          (Unix epoch)      machine   process+random
                            id        counter

Properties:
✅ Globally unique (no coordination needed across servers)
✅ Sortable by creation time (newest ObjectId = lexicographically last)
✅ 12 bytes (smaller than UUID/GUID)
```

---

## 8.3 Schema Design: Embedding vs Referencing

This is the most critical MongoDB design decision. Unlike SQL Server where normalization is the rule, in MongoDB you often **embed** related data in a single document.

### Embedding (Denormalization):
```json
// Customer document with embedded accounts
{
  "_id": ObjectId("64a1b2c3d4e5f6789012345a"),
  "customerNumber": "CUST-000001",
  "fullName": "Rajesh Kumar",
  "email": "rajesh@bank.com",
  "accounts": [
    {
      "accountNumber": "ACC-000001",
      "accountType": "Savings",
      "balance": 15000.50,
      "currency": "INR"
    },
    {
      "accountNumber": "ACC-000002",
      "accountType": "Current",
      "balance": 250000.00,
      "currency": "INR"
    }
  ]
}
```

**When to embed:**
- The embedded data is always accessed together with the parent (high read locality).
- The embedded data does not grow unboundedly.
- Example: Customer address, account summary.

### Referencing (Normalization):
```json
// Transaction document references the account (not embedded)
{
  "_id": ObjectId("64a1b2c3d4e5f6789012345b"),
  "transactionReference": "TXN-20240601-ABC123",
  "accountId": ObjectId("64a1b2c3d4e5f6789012345c"),  // Reference
  "amount": 5000.00,
  "type": "Deposit",
  "timestamp": ISODate("2024-06-01T10:30:00Z"),
  "description": "Salary credit"
}
```

**When to reference:**
- The related data grows unboundedly (like transactions – millions of rows).
- The related data is accessed independently.
- Example: Transactions, audit logs.

---

## 8.4 MongoDB Setup with ASP.NET Core

### Install NuGet Package:
```powershell
dotnet add package MongoDB.Driver
```

### MongoDB Settings (appsettings.json):
```json
{
  "MongoDbSettings": {
    "ConnectionString": "mongodb://admin:P@ssw0rd123@localhost:27017",
    "DatabaseName": "BankingAuditDb"
  }
}
```

### Settings POCO:
```csharp
// BankingApi.Core/Settings/MongoDbSettings.cs
public class MongoDbSettings
{
    public const string SectionName = "MongoDbSettings";
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}
```

### MongoDB Context:
```csharp
// BankingApi.Infrastructure/Data/MongoDbContext.cs
using MongoDB.Driver;
using Microsoft.Extensions.Options;
using BankingApi.Core.Settings;

namespace BankingApi.Infrastructure.Data;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IOptions<MongoDbSettings> settings)
    {
        // MongoClient is thread-safe and should be a singleton.
        // It maintains an internal connection pool.
        var client = new MongoClient(settings.Value.ConnectionString);
        _database = client.GetDatabase(settings.Value.DatabaseName);
    }

    // Strongly-typed collection accessors
    public IMongoCollection<AuditLog>     AuditLogs     => _database.GetCollection<AuditLog>("AuditLogs");
    public IMongoCollection<Notification> Notifications => _database.GetCollection<Notification>("Notifications");
    public IMongoCollection<EventLog>     EventLogs     => _database.GetCollection<EventLog>("EventLogs");
}
```

### Registration in Program.cs:
```csharp
// Configure MongoDB settings
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection(MongoDbSettings.SectionName));

// Register MongoDB context as Singleton (MongoClient is thread-safe)
builder.Services.AddSingleton<MongoDbContext>();
```

---

## 8.5 Domain Models for MongoDB Collections

### AuditLog Document:
```csharp
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BankingApi.Core.Entities.Mongo;

public class AuditLog
{
    // BsonId marks this as the _id field in MongoDB
    [BsonId]
    // BsonRepresentation converts ObjectId to/from string for C# use
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string EntityType { get; set; } = string.Empty;    // "Customer", "Account"
    public string EntityId { get; set; } = string.Empty;      // The SQL Server entity Id
    public string Action { get; set; } = string.Empty;         // "Created", "Updated", "Deleted"
    public string PerformedBy { get; set; } = string.Empty;   // UserId/username
    public string? OldValues { get; set; }                     // JSON of previous state
    public string? NewValues { get; set; }                     // JSON of new state
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Additional flexible metadata using BsonDocument (fully schema-less)
    [BsonExtraElements]
    public BsonDocument? AdditionalData { get; set; }
}
```

### Notification Document:
```csharp
public class Notification
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string CustomerId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;          // "Email", "SMS", "Push"
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";           // Pending/Sent/Failed
    public int RetryCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public string? FailureReason { get; set; }

    // Strongly-typed metadata instead of BsonDocument
    public Dictionary<string, string> Metadata { get; set; } = new();
}
```

---

## 8.6 CRUD Operations

### Repository Interface and Implementation:
```csharp
// BankingApi.Core/Interfaces/Repositories/IAuditLogRepository.cs
public interface IAuditLogRepository
{
    Task InsertAsync(AuditLog log, CancellationToken ct = default);
    Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, string entityId,
                                                  CancellationToken ct = default);
    Task<IEnumerable<AuditLog>> GetByUserAsync(string userId, int limit = 100,
                                               CancellationToken ct = default);
}

// BankingApi.Infrastructure/Repositories/AuditLogRepository.cs
using MongoDB.Driver;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly IMongoCollection<AuditLog> _collection;

    public AuditLogRepository(MongoDbContext context)
    {
        _collection = context.AuditLogs;
        // Create indexes on startup (idempotent – safe to call multiple times)
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        // Compound index: EntityType + EntityId (for audit trail queries)
        var entityIndex = Builders<AuditLog>.IndexKeys
            .Ascending(x => x.EntityType)
            .Ascending(x => x.EntityId);

        // Time-based index for querying by user and time
        var userIndex = Builders<AuditLog>.IndexKeys
            .Ascending(x => x.PerformedBy)
            .Descending(x => x.Timestamp);

        // TTL index: automatically delete audit logs after 7 years (regulatory requirement)
        var ttlIndex = Builders<AuditLog>.IndexKeys
            .Ascending(x => x.Timestamp);

        _collection.Indexes.CreateMany(new[]
        {
            new CreateIndexModel<AuditLog>(entityIndex),
            new CreateIndexModel<AuditLog>(userIndex),
            new CreateIndexModel<AuditLog>(ttlIndex, new CreateIndexOptions
            {
                ExpireAfter = TimeSpan.FromDays(365 * 7)  // 7 years
            })
        });
    }

    public async Task InsertAsync(AuditLog log, CancellationToken ct = default)
    {
        await _collection.InsertOneAsync(log, cancellationToken: ct);
    }

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(
        string entityType, string entityId, CancellationToken ct = default)
    {
        // Build a strongly-typed filter using the Builders API
        var filter = Builders<AuditLog>.Filter.And(
            Builders<AuditLog>.Filter.Eq(x => x.EntityType, entityType),
            Builders<AuditLog>.Filter.Eq(x => x.EntityId, entityId)
        );

        return await _collection
            .Find(filter)
            .SortByDescending(x => x.Timestamp)
            .Limit(500)
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<AuditLog>> GetByUserAsync(
        string userId, int limit = 100, CancellationToken ct = default)
    {
        var filter = Builders<AuditLog>.Filter.Eq(x => x.PerformedBy, userId);

        return await _collection
            .Find(filter)
            .SortByDescending(x => x.Timestamp)
            .Limit(limit)
            .ToListAsync(ct);
    }
}
```

---

## 8.7 Aggregation Pipeline

The Aggregation Pipeline is MongoDB's equivalent to SQL GROUP BY, JOIN, and complex analytics. It processes documents through a series of stages.

```csharp
// Example: Get daily transaction summary for the last 30 days
public async Task<IEnumerable<DailyTransactionSummary>> GetDailySummaryAsync()
{
    var pipeline = new[]
    {
        // Stage 1: $match – filter documents (like SQL WHERE)
        new BsonDocument("$match", new BsonDocument
        {
            { "Timestamp", new BsonDocument("$gte", DateTime.UtcNow.AddDays(-30)) }
        }),

        // Stage 2: $group – group and aggregate (like SQL GROUP BY)
        new BsonDocument("$group", new BsonDocument
        {
            { "_id", new BsonDocument("$dateToString",
                new BsonDocument { { "format", "%Y-%m-%d" }, { "date", "$Timestamp" } }) },
            { "totalAmount",  new BsonDocument("$sum", "$Amount") },
            { "count",        new BsonDocument("$sum", 1) }
        }),

        // Stage 3: $sort – order results (like SQL ORDER BY)
        new BsonDocument("$sort", new BsonDocument("_id", 1)),

        // Stage 4: $project – shape the output (like SQL SELECT)
        new BsonDocument("$project", new BsonDocument
        {
            { "Date",        "$_id" },
            { "TotalAmount", "$totalAmount" },
            { "Count",       "$count" },
            { "_id",         0 }  // Exclude the _id field from output
        })
    };

    return await _collection
        .Aggregate<DailyTransactionSummary>(pipeline)
        .ToListAsync();
}

// Strongly-typed aggregation using C# LINQ-style:
public async Task<IEnumerable<NotificationSummary>> GetNotificationSummaryAsync()
{
    return await _notificationCollection
        .Aggregate()
        .Group(
            n => n.Status,
            g => new NotificationSummary
            {
                Status = g.Key,
                Count  = g.Count(),
                LatestAt = g.Max(n => n.CreatedAt)
            })
        .SortByDescending(x => x.Count)
        .ToListAsync();
}
```

---

## 8.8 Notification Repository – Complete Implementation

```csharp
public class NotificationRepository : INotificationRepository
{
    private readonly IMongoCollection<Notification> _collection;

    public NotificationRepository(MongoDbContext context)
    {
        _collection = context.Notifications;
        EnsureIndexes();
    }

    private void EnsureIndexes()
    {
        _collection.Indexes.CreateMany(new[]
        {
            // Pending notifications by customer (for sending)
            new CreateIndexModel<Notification>(
                Builders<Notification>.IndexKeys
                    .Ascending(x => x.CustomerId)
                    .Ascending(x => x.Status)),
            // Failed notifications for retry
            new CreateIndexModel<Notification>(
                Builders<Notification>.IndexKeys
                    .Ascending(x => x.Status)
                    .Ascending(x => x.RetryCount),
                new CreateIndexOptions
                {
                    PartialFilterExpression = Builders<Notification>.Filter.Eq(x => x.Status, "Failed")
                })
        });
    }

    // ─── CREATE ────────────────────────────────────────────────────────────
    public async Task<Notification> CreateAsync(Notification notification, CancellationToken ct = default)
    {
        await _collection.InsertOneAsync(notification, cancellationToken: ct);
        return notification;
    }

    // ─── CREATE MANY ───────────────────────────────────────────────────────
    public async Task CreateManyAsync(IEnumerable<Notification> notifications, CancellationToken ct = default)
    {
        await _collection.InsertManyAsync(notifications, cancellationToken: ct);
    }

    // ─── READ ──────────────────────────────────────────────────────────────
    public async Task<Notification?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await _collection
            .Find(n => n.Id == id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IEnumerable<Notification>> GetPendingAsync(int limit = 50, CancellationToken ct = default)
    {
        var filter = Builders<Notification>.Filter.And(
            Builders<Notification>.Filter.Eq(x => x.Status, "Pending"),
            Builders<Notification>.Filter.Lt(x => x.RetryCount, 3)
        );

        return await _collection
            .Find(filter)
            .Sort(Builders<Notification>.Sort.Ascending(x => x.CreatedAt))
            .Limit(limit)
            .ToListAsync(ct);
    }

    // ─── UPDATE ────────────────────────────────────────────────────────────
    public async Task MarkAsSentAsync(string id, CancellationToken ct = default)
    {
        var filter = Builders<Notification>.Filter.Eq(x => x.Id, id);
        var update = Builders<Notification>.Update
            .Set(x => x.Status, "Sent")
            .Set(x => x.SentAt, DateTime.UtcNow);

        await _collection.UpdateOneAsync(filter, update, cancellationToken: ct);
    }

    public async Task MarkAsFailedAsync(string id, string reason, CancellationToken ct = default)
    {
        var filter = Builders<Notification>.Filter.Eq(x => x.Id, id);
        var update = Builders<Notification>.Update
            .Set(x => x.Status, "Failed")
            .Set(x => x.FailureReason, reason)
            .Inc(x => x.RetryCount, 1);  // Atomically increment retry count

        await _collection.UpdateOneAsync(filter, update, cancellationToken: ct);
    }

    // ─── DELETE ────────────────────────────────────────────────────────────
    public async Task DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        var filter = Builders<Notification>.Filter.And(
            Builders<Notification>.Filter.Eq(x => x.Status, "Sent"),
            Builders<Notification>.Filter.Lt(x => x.SentAt, cutoff)
        );
        await _collection.DeleteManyAsync(filter, ct);
    }
}
```

---

## 8.9 MongoDB Transactions (Multi-Document)

MongoDB supports multi-document ACID transactions starting from version 4.0 (with Replica Set).

```csharp
// Use transactions when you need to update multiple documents atomically
public async Task TransferAuditEntryAsync(string fromAccountId, string toAccountId, decimal amount)
{
    using var session = await _mongoClient.StartSessionAsync();
    session.StartTransaction();

    try
    {
        var debitLog = new AuditLog
        {
            EntityType = "Account", EntityId = fromAccountId,
            Action = "Debit", OldValues = null, NewValues = $"Amount: -{amount}"
        };

        var creditLog = new AuditLog
        {
            EntityType = "Account", EntityId = toAccountId,
            Action = "Credit", OldValues = null, NewValues = $"Amount: +{amount}"
        };

        await _auditCollection.InsertOneAsync(session, debitLog);
        await _auditCollection.InsertOneAsync(session, creditLog);

        await session.CommitTransactionAsync();
    }
    catch
    {
        await session.AbortTransactionAsync();
        throw;
    }
}
```

---

## 8.10 Hybrid Architecture in Practice

```csharp
// CustomerService.cs – saves to SQL Server AND creates audit log in MongoDB
public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;  // SQL Server
    private readonly IAuditLogRepository _auditLogRepository;  // MongoDB
    private readonly ILogger<CustomerService> _logger;

    public async Task<Result<CustomerDto>> CreateCustomerAsync(
        CreateCustomerRequest request, CancellationToken ct = default)
    {
        // 1. Save to SQL Server (primary data store)
        var customer = MapToEntity(request);
        var created = await _customerRepository.AddAsync(customer, ct);

        // 2. Log to MongoDB (audit store – non-critical, don't fail if this fails)
        try
        {
            await _auditLogRepository.InsertAsync(new AuditLog
            {
                EntityType  = "Customer",
                EntityId    = created.Id.ToString(),
                Action      = "Created",
                NewValues   = System.Text.Json.JsonSerializer.Serialize(created),
                PerformedBy = "system",
                Timestamp   = DateTime.UtcNow
            }, ct);
        }
        catch (Exception auditEx)
        {
            // Audit failure is non-critical. Log it but don't fail the main operation.
            _logger.LogError(auditEx, "Failed to write audit log for customer {CustomerId}", created.Id);
        }

        return Result<CustomerDto>.Success(MapToDto(created));
    }
}
```

---

## 8.11 Interview Questions (Phase 8)

**Beginner:**
1. What is the difference between a MongoDB Collection and a SQL Server Table?
2. What is an ObjectId in MongoDB?
3. What is the difference between embedding and referencing in MongoDB?

**Intermediate:**
1. When would you choose MongoDB over SQL Server in a banking application?
2. Explain the MongoDB Aggregation Pipeline. What stages does it support?
3. How do you create indexes in MongoDB programmatically with the .NET driver?

**Senior/Architect:**
1. Design a hybrid SQL Server + MongoDB architecture for a banking system handling 10 million transactions per day. What goes where and why?
2. Explain MongoDB's multi-document transaction support. What are its limitations compared to SQL Server?
3. How would you implement a TTL (Time-To-Live) index in MongoDB for automated data expiration of old audit logs?

---

> Phase 8 Complete. Continue to Phase 9.
