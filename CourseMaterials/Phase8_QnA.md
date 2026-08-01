# Phase 8: MongoDB — Q&A Practice

> **Focus:** MongoDB vs SQL Server, BSON, MongoDB.Driver, document model, when to use NoSQL.

---

## Q1: When MongoDB, When SQL Server?

**Question:** For each data type in a banking system, choose the right database:

| Data | Database? |
|------|-----------|
| Customer accounts and balances | ? |
| Audit logs (10 million per day) | ? |
| Email/notification templates | ? |
| Loan calculations with JOINs | ? |
| User activity tracking | ? |
| Transaction history (ACID required) | ? |

**Answer:**

| Data | Database | Why |
|------|----------|-----|
| Accounts & balances | **SQL Server** | ACID, referential integrity |
| Audit logs | **MongoDB** | High volume, flexible schema, append-only |
| Email templates | **MongoDB** | Flexible content, varies per template |
| Loan calculations | **SQL Server** | Complex JOINs, relationships |
| User activity | **MongoDB** | Schema-less events, high write throughput |
| Transaction history | **SQL Server** | ACID required for financial data |

```text
HYBRID ARCHITECTURE:
┌────────────────────────────────────────────┐
│         .NET Core API                       │
│              │                              │
│     ┌────────┴────────┐                     │
│     ↓                 ↓                     │
│ ┌──────────┐    ┌──────────┐                │
│ │SQL Server│    │ MongoDB  │                │
│ │          │    │          │                │
│ │Customers │    │AuditLogs │                │
│ │Accounts  │    │Templates │                │
│ │Loans     │    │Events    │                │
│ │Transact. │    │Activity  │                │
│ └──────────┘    └──────────┘                │
│ ACID + JOINs    Flexible + Fast writes      │
└────────────────────────────────────────────┘
```

---

## Q2: Document Model vs Relational

**Question:** How does customer data look in MongoDB vs SQL Server?

**Answer:**

```text
SQL SERVER (Relational — separate tables):
┌─────────────────────────────┐
│ Customers Table             │
│ Id │ Name   │ Email         │
│ 1  │ John   │ j@mail.com   │
└────┴────────┴───────────────┘
        │ 1:N
┌───────┴─────────────────────┐
│ Addresses Table             │
│ Id │ CustId │ City │ State  │
│ 1  │ 1      │ Mumbai │ MH  │
│ 2  │ 1      │ Delhi  │ DL  │
└────┴────────┴──────┴────────┘
→ Need JOIN to get full customer data

MONGODB (Document — embedded):
{
    "_id": ObjectId("65a..."),
    "name": "John",
    "email": "j@mail.com",
    "addresses": [
        { "city": "Mumbai", "state": "MH" },
        { "city": "Delhi", "state": "DL" }
    ]
}
→ Single document, no JOINs needed!
```

---

## Q3: MongoDB.Driver in .NET Core

**Question:** Set up MongoDB in a .NET Core API.

**Answer:**

```csharp
// appsettings.json
{
    "MongoDbSettings": {
        "ConnectionString": "mongodb://localhost:27017",
        "DatabaseName": "BankingLogs"
    }
}

// Settings class
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}

// Program.cs
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDbSettings"));

builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return new MongoClient(settings.ConnectionString);
});

builder.Services.AddScoped<IMongoDatabase>(sp =>
{
    var client = sp.GetRequiredService<IMongoClient>();
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return client.GetDatabase(settings.DatabaseName);
});
```

```text
MONGODB .NET DRIVER HIERARCHY:
MongoClient (Singleton — connection pool)
    └─ IMongoDatabase (Scoped — per request)
        └─ IMongoCollection<T> (per document type)
            ├─ Find / FindAsync
            ├─ InsertOne / InsertOneAsync
            ├─ UpdateOne / ReplaceOne
            └─ DeleteOne / DeleteOneAsync
```

---

## Q4: CRUD Operations with MongoDB.Driver

**Question:** Write CRUD operations for an AuditLog collection.

**Answer:**

```csharp
public class AuditLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public BsonDocument Details { get; set; } = new();
}

public class AuditLogRepository
{
    private readonly IMongoCollection<AuditLog> _collection;

    public AuditLogRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<AuditLog>("auditLogs");
    }

    // CREATE
    public async Task AddAsync(AuditLog log)
    {
        await _collection.InsertOneAsync(log);
    }

    // READ
    public async Task<List<AuditLog>> GetByUserAsync(string userId)
    {
        var filter = Builders<AuditLog>.Filter.Eq(x => x.UserId, userId);
        return await _collection.Find(filter).ToListAsync();
    }

    // UPDATE
    public async Task UpdateActionAsync(string id, string newAction)
    {
        var filter = Builders<AuditLog>.Filter.Eq(x => x.Id, id);
        var update = Builders<AuditLog>.Update.Set(x => x.Action, newAction);
        await _collection.UpdateOneAsync(filter, update);
    }

    // DELETE
    public async Task DeleteOldLogsAsync(DateTime cutoff)
    {
        var filter = Builders<AuditLog>.Filter.Lt(x => x.Timestamp, cutoff);
        await _collection.DeleteManyAsync(filter);
    }
}
```

---

## Q5: MongoDB Transactions

**Question:** Does MongoDB support ACID transactions like SQL Server?

**Answer:**

```text
MONGODB TRANSACTIONS:
┌──────────────────────────────────────────────────────┐
│ MongoDB 4.0+ supports multi-document transactions!   │
│                                                      │
│ BUT with caveats:                                    │
│ ⚠️ Requires Replica Set (not standalone)            │
│ ⚠️ Performance penalty compared to single-doc ops   │
│ ⚠️ Not as mature as SQL Server transactions         │
│                                                      │
│ Design principle:                                    │
│   If you need frequent multi-document transactions   │
│   → You probably should use SQL Server instead       │
│                                                      │
│   MongoDB's strength is:                             │
│   → Single document = atomic (always!)               │
│   → Embed related data in one document               │
│   → Avoid the need for transactions                  │
└──────────────────────────────────────────────────────┘
```

```csharp
// MongoDB transaction in .NET Core
using var session = await _client.StartSessionAsync();
session.StartTransaction();
try
{
    await _auditCollection.InsertOneAsync(session, auditLog);
    await _eventCollection.InsertOneAsync(session, eventLog);
    await session.CommitTransactionAsync();
}
catch
{
    await session.AbortTransactionAsync();
    throw;
}
```

---

## Q6: Aggregation Pipeline

**Question:** Get the total number of audit logs per user, sorted by count descending.

**Answer:**

```csharp
var pipeline = _collection.Aggregate()
    .Group(x => x.UserId, g => new
    {
        UserId = g.Key,
        TotalLogs = g.Count(),
        LastActivity = g.Max(x => x.Timestamp)
    })
    .SortByDescending(x => x.TotalLogs)
    .Limit(10);

var results = await pipeline.ToListAsync();
```

```text
AGGREGATION PIPELINE:
┌──────────────────────────────────────────────────────┐
│ Collection → $group → $sort → $limit → Results      │
│                                                      │
│ Stage 1: $group (GROUP BY UserId)                    │
│   { "user1": count=150, last="2024-01-15" }          │
│   { "user2": count=89, last="2024-01-14" }           │
│                                                      │
│ Stage 2: $sort (ORDER BY count DESC)                 │
│   user1: 150                                         │
│   user2: 89                                          │
│                                                      │
│ Stage 3: $limit (TOP 10)                             │
│   Returns top 10 results                             │
│                                                      │
│ ≈ SQL equivalent:                                    │
│   SELECT UserId, COUNT(*), MAX(Timestamp)            │
│   FROM AuditLogs                                     │
│   GROUP BY UserId                                    │
│   ORDER BY COUNT(*) DESC                             │
│   LIMIT 10                                           │
└──────────────────────────────────────────────────────┘
```
