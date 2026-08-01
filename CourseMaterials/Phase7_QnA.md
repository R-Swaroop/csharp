# Phase 7: Entity Framework Core — Q&A Practice

> **Focus:** DbContext, change tracking, migrations, loading strategies, N+1, AsNoTracking, concurrency.

---

## Q1: DbContext Lifetime

**Question:** What's wrong with this registration?

```csharp
builder.Services.AddSingleton<AppDbContext>();
```

**Answer:**
DbContext must be **Scoped** — one per request. As a Singleton:
- Connection stays open forever (connection pool exhaustion)
- Change tracker accumulates tracked entities (memory leak)
- Not thread-safe — concurrent requests corrupt state

```csharp
// ✅ Correct — Scoped by default
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// This is equivalent to:
builder.Services.AddScoped<AppDbContext>();
```

```text
DbContext LIFECYCLE:
┌──────────────────────────────────────────────────────┐
│ Request 1:                                           │
│   → DbContext created (connection opened)           │
│   → Queries execute (entities tracked)              │
│   → SaveChanges (changes committed)                 │
│   → DbContext disposed (connection returned to pool)│
│                                                      │
│ Request 2:                                           │
│   → NEW DbContext created (clean tracker)           │
│   → Separate connection from pool                   │
│   → Independent of Request 1                        │
│                                                      │
│ ⚠️ DbContext is NOT thread-safe!                    │
│    One request = one DbContext = one thread          │
└──────────────────────────────────────────────────────┘
```

---

## Q2: Change Tracking

**Question:** What's the output of `_context.Entry(customer).State` at each step?

```csharp
var customer = new Customer { Name = "John" };
// State = ?

_context.Customers.Add(customer);
// State = ?

await _context.SaveChangesAsync();
// State = ?

customer.Name = "Jane";
// State = ?

await _context.SaveChangesAsync();
// State = ?
```

**Answer:**

```text
CHANGE TRACKER STATES:
┌────────────────────────────────────┬─────────────────┐
│ Step                               │ State           │
├────────────────────────────────────┼─────────────────┤
│ new Customer()                     │ Detached        │
│ _context.Add(customer)             │ Added           │
│ SaveChangesAsync() [INSERT]        │ Unchanged       │
│ customer.Name = "Jane"             │ Modified        │
│ SaveChangesAsync() [UPDATE]        │ Unchanged       │
└────────────────────────────────────┴─────────────────┘

STATE TRANSITIONS:
Detached ──Add()──→ Added ──SaveChanges──→ Unchanged
                                              │
                                    Modify property
                                              ↓
                                          Modified ──SaveChanges──→ Unchanged
                                              
Unchanged ──Remove()──→ Deleted ──SaveChanges──→ Detached
```

---

## Q3: AsNoTracking

**Question:** When should you use `AsNoTracking()`, and what's the performance impact?

**Answer:**

```csharp
// WITH tracking (default) — for data you'll modify
var customer = await _context.Customers.FindAsync(id);
customer.Name = "Updated"; // Change detected automatically
await _context.SaveChangesAsync(); // UPDATE generated

// WITHOUT tracking — for read-only data (faster!)
var customers = await _context.Customers
    .AsNoTracking()
    .Where(c => c.IsActive)
    .ToListAsync();
// ✅ 30-50% faster for large result sets
// ❌ Cannot call SaveChanges — changes won't be detected
```

```text
AsNoTracking PERFORMANCE:
┌──────────────────────────────────────────────────────┐
│ With Tracking:                                       │
│   1. Execute SQL query                              │
│   2. Create entity objects                          │
│   3. Register in Change Tracker (identity map)      │
│   4. Check if entity already tracked (dedup)        │
│   5. Create snapshot for change detection            │
│   → Memory: ~2x per entity                          │
│   → Speed: Slower                                   │
│                                                      │
│ AsNoTracking:                                        │
│   1. Execute SQL query                              │
│   2. Create entity objects                          │
│   → Memory: ~1x per entity                          │
│   → Speed: 30-50% faster                            │
│                                                      │
│ RULE: Use AsNoTracking for all READ-ONLY queries    │
│       (API GET endpoints, reports, listings)         │
└──────────────────────────────────────────────────────┘
```

---

## Q4: N+1 Query Problem

**Question:** How many SQL queries does this generate?

```csharp
var customers = await _context.Customers.ToListAsync(); // 100 customers

foreach (var c in customers)
{
    Console.WriteLine($"{c.Name} has {c.Accounts.Count} accounts");
}
```

**Answer:**
**101 queries** — 1 for customers + 100 lazy load queries for accounts.

```csharp
// ✅ Fix 1: Eager Loading (Include)
var customers = await _context.Customers
    .Include(c => c.Accounts)           // JOIN — 1 query total
    .ToListAsync();

// ✅ Fix 2: Explicit Loading
var customer = await _context.Customers.FindAsync(id);
await _context.Entry(customer)
    .Collection(c => c.Accounts)
    .LoadAsync();                        // 2 queries total

// ✅ Fix 3: Projection (best for APIs!)
var customers = await _context.Customers
    .Select(c => new CustomerDto
    {
        Name = c.Name,
        AccountCount = c.Accounts.Count  // SQL COUNT, no loading
    })
    .ToListAsync();                      // 1 query, minimal data!
```

```text
LOADING STRATEGIES:
┌──────────────────┬───────────────┬──────────────────┐
│ Strategy         │ Queries       │ When to Use      │
├──────────────────┼───────────────┼──────────────────┤
│ Lazy Loading     │ 1 + N         │ ❌ Avoid in APIs │
│ Eager (.Include) │ 1 (JOIN)      │ ✅ Related data  │
│ Explicit Loading │ 2 (separate)  │ ✅ Conditional   │
│ Projection       │ 1 (SELECT)    │ ✅ Best for DTOs │
│  (.Select)       │               │    API responses │
└──────────────────┴───────────────┴──────────────────┘
```

---

## Q5: Migrations

**Question:** You need to add an `Email` column to the `Customers` table in production. What's the process?

**Answer:**

```bash
# Step 1: Add property to entity
# public string Email { get; set; } = string.Empty;

# Step 2: Create migration
dotnet ef migrations add AddCustomerEmail

# Step 3: Review generated migration!
# Migrations/20240115_AddCustomerEmail.cs
```

```csharp
// Generated migration — ALWAYS review before applying!
public partial class AddCustomerEmail : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Email",
            table: "Customers",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");  // ← Safe default for existing rows
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Email",
            table: "Customers");
    }
}
```

```bash
# Step 4: Apply to database
dotnet ef database update          # Development
dotnet ef migrations script        # Production — generates SQL script
```

```text
MIGRATION BEST PRACTICES:
┌──────────────────────────────────────────────────────┐
│ ✅ ALWAYS review generated migration code            │
│ ✅ Use SQL scripts for production (not auto-migrate) │
│ ✅ Test Down() migration works (rollback)            │
│ ✅ Add default values for new non-nullable columns   │
│ ❌ NEVER edit published migrations                    │
│ ❌ NEVER use EnsureCreated() in production           │
│ ❌ NEVER auto-migrate in production startup          │
└──────────────────────────────────────────────────────┘
```

---

## Q6: Concurrency — Optimistic vs Pessimistic

**Question:** Two bank tellers update the same account balance simultaneously. Both read balance = ₹10,000. Teller A adds ₹5,000. Teller B subtracts ₹2,000. What's the final balance?

**Answer:**

```text
LOST UPDATE PROBLEM:
┌──────────────────────────────────────────────────────┐
│ Teller A: Read balance = ₹10,000                     │
│ Teller B: Read balance = ₹10,000                     │
│                                                      │
│ Teller A: Balance = 10,000 + 5,000 = ₹15,000 (SAVE)│
│ Teller B: Balance = 10,000 - 2,000 = ₹8,000 (SAVE) │
│                                                      │
│ Final: ₹8,000 ❌ (Teller A's update is LOST!)       │
│ Expected: ₹13,000 ✅                                │
└──────────────────────────────────────────────────────┘
```

**Fix — Optimistic Concurrency with RowVersion:**

```csharp
public class Account
{
    public int Id { get; set; }
    public decimal Balance { get; set; }

    [Timestamp] // Automatically updated on each save
    public byte[] RowVersion { get; set; }
}

// In DbContext
modelBuilder.Entity<Account>()
    .Property(a => a.RowVersion)
    .IsRowVersion();

// What happens:
// UPDATE Accounts SET Balance = 15000
//   WHERE Id = 1 AND RowVersion = 0x00000001
// If RowVersion changed (someone else saved) → 0 rows affected
// → DbUpdateConcurrencyException thrown!

try
{
    await _context.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException)
{
    // Reload and retry, or inform user
}
```

---

## Q7: EF Core vs Dapper

**Question:** When should you drop down to Dapper instead of using EF Core?

**Answer:**

```csharp
// EF Core — standard CRUD (use this 90% of the time)
var customer = await _context.Customers
    .Include(c => c.Accounts)
    .FirstOrDefaultAsync(c => c.Id == id);

// Dapper — complex/performance-critical queries
using var connection = new SqlConnection(connectionString);
var report = await connection.QueryAsync<MonthlyReport>(
    @"SELECT
        MONTH(t.CreatedAt) AS Month,
        SUM(CASE WHEN t.Type = 'Credit' THEN t.Amount ELSE 0 END) AS TotalCredits,
        SUM(CASE WHEN t.Type = 'Debit' THEN t.Amount ELSE 0 END) AS TotalDebits,
        COUNT(*) AS TransactionCount
    FROM Transactions t
    WHERE t.AccountId = @AccountId
      AND t.CreatedAt >= @StartDate
    GROUP BY MONTH(t.CreatedAt)
    ORDER BY Month",
    new { AccountId = accountId, StartDate = startDate });
```

```text
EF CORE vs DAPPER:
┌──────────────────────┬──────────────────────────────┐
│ EF Core              │ Dapper                       │
├──────────────────────┼──────────────────────────────┤
│ Full ORM             │ Micro-ORM (raw SQL mapper)   │
│ Change tracking      │ No tracking                  │
│ Migrations           │ No migrations                │
│ LINQ queries         │ Raw SQL                      │
│ Relationships        │ Manual JOINs                 │
│ ~100ms overhead      │ ~5ms overhead                │
│                      │                              │
│ Use for:             │ Use for:                     │
│ 90% of operations    │ Reports & analytics          │
│ CRUD                 │ Batch operations             │
│ Entity relationships │ Complex multi-table queries  │
│ Audit/tracking       │ Performance-critical paths   │
└──────────────────────┴──────────────────────────────┘

Enterprise: Use BOTH. Default to EF Core, drop to Dapper
when you need raw SQL control or maximum performance.
```

---

## Q8: Compiled Queries

**Question:** This query runs 1000 times per second. How do you optimize it?

```csharp
var customer = await _context.Customers
    .FirstOrDefaultAsync(c => c.Id == id);
```

**Answer:**

```csharp
// EF Core compiles LINQ to SQL on every call.
// For hot paths, pre-compile the query:

private static readonly Func<AppDbContext, int, Task<Customer?>> _getById =
    EF.CompileAsyncQuery((AppDbContext context, int id) =>
        context.Customers.FirstOrDefault(c => c.Id == id));

// Usage (skips LINQ compilation — much faster!):
var customer = await _getById(_context, id);
```

```text
COMPILED QUERY BENEFIT:
┌──────────────────────────────────────────────────────┐
│ Normal query:                                        │
│   1. Parse LINQ expression tree        (~2ms)        │
│   2. Translate to SQL                  (~1ms)        │
│   3. Execute SQL                       (~5ms)        │
│   Total: ~8ms per call                              │
│                                                      │
│ Compiled query:                                      │
│   1. (Pre-compiled — skip!)            (0ms)         │
│   2. (Pre-translated — skip!)          (0ms)         │
│   3. Execute SQL                       (~5ms)        │
│   Total: ~5ms per call (37% faster!)                │
│                                                      │
│ Use for: Hot-path queries called 100+ times/sec     │
│ Skip for: Rarely-called queries (not worth it)      │
└──────────────────────────────────────────────────────┘
```

---

## Q9: Global Query Filters

**Question:** How do you automatically exclude soft-deleted and tenant-specific data from ALL queries?

**Answer:**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Soft delete filter — auto-excludes deleted records
    modelBuilder.Entity<Customer>()
        .HasQueryFilter(c => !c.IsDeleted);

    // Multi-tenant filter — auto-filters by tenant
    modelBuilder.Entity<Account>()
        .HasQueryFilter(a => a.TenantId == _tenantId);
}

// Every query automatically filtered:
var customers = await _context.Customers.ToListAsync();
// SQL: SELECT * FROM Customers WHERE IsDeleted = 0

// To bypass (admin operations):
var allCustomers = await _context.Customers
    .IgnoreQueryFilters()
    .ToListAsync();
// SQL: SELECT * FROM Customers (includes deleted)
```

---

## Q10: Connection Pooling

**Question:** Your API handles 1000 concurrent requests. Does it open 1000 database connections?

**Answer:**

```text
CONNECTION POOLING:
┌──────────────────────────────────────────────────────┐
│ WITHOUT pooling:                                     │
│   1000 requests → 1000 connections opened            │
│   Each: TCP handshake + authentication + setup       │
│   → Slow! DB overwhelmed! 💥                        │
│                                                      │
│ WITH pooling (default in .NET):                      │
│   1000 requests → Reuse ~100 pooled connections      │
│   ┌─────────────────────────────────┐                │
│   │ CONNECTION POOL (Max Size: 100) │                │
│   │ ┌──┐ ┌──┐ ┌──┐ ┌──┐    ┌──┐   │                │
│   │ │C1│ │C2│ │C3│ │C4│....│C100│  │                │
│   │ └──┘ └──┘ └──┘ └──┘    └──┘   │                │
│   └─────────────────────────────────┘                │
│     Request borrows connection ──→ uses ──→ returns  │
│                                                      │
│ Connection string settings:                          │
│   Max Pool Size=100   (max connections in pool)      │
│   Min Pool Size=5     (keep 5 warm connections)      │
│   Connection Timeout=30 (wait 30s for available)     │
│                                                      │
│ If pool exhausted → TimeoutException!               │
│ Fix: Return connections faster (shorter queries)     │
│      or increase pool size                           │
└──────────────────────────────────────────────────────┘
```
