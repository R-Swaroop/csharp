# Phase 6: SQL Server — Q&A Practice

> **Focus:** SQL Server internals, indexes, transactions, isolation levels, deadlocks, stored procedures.

---

## Q1: Clustered vs Non-Clustered Index

**Question:** You have a `Transactions` table with 10 million rows. Queries by `AccountId` are slow. What index do you create, and why?

**Answer:**

```sql
-- Create non-clustered index on AccountId
CREATE NONCLUSTERED INDEX IX_Transactions_AccountId
ON Transactions (AccountId)
INCLUDE (Amount, CreatedAt); -- Include columns needed in SELECT
```

```text
CLUSTERED vs NON-CLUSTERED:
┌──────────────────────────────────────────────────────┐
│ CLUSTERED INDEX (only 1 per table):                  │
│   → The table IS the index (data stored in order)    │
│   → Usually the Primary Key (Id)                    │
│   → Data rows physically sorted on disk             │
│                                                      │
│   Table stored as:                                   │
│   ┌────┬────────┬─────────┬────────────┐             │
│   │ Id │ AcctId │ Amount  │ CreatedAt  │             │
│   ├────┼────────┼─────────┼────────────┤             │
│   │  1 │ ACC001 │  500.00 │ 2024-01-01 │ ← sorted   │
│   │  2 │ ACC003 │ 1000.00 │ 2024-01-02 │   by Id    │
│   │  3 │ ACC001 │  200.00 │ 2024-01-03 │             │
│   └────┴────────┴─────────┴────────────┘             │
│                                                      │
│ NON-CLUSTERED INDEX (up to 999 per table):           │
│   → Separate structure pointing to data rows         │
│   → Like the index at the back of a book            │
│                                                      │
│   Index on AccountId:                                │
│   ┌────────┬──────────────┐                          │
│   │ AcctId │ Pointer to   │                          │
│   │        │ data row     │                          │
│   ├────────┼──────────────┤                          │
│   │ ACC001 │ → Row 1, 3   │ ← sorted by AcctId     │
│   │ ACC003 │ → Row 2      │                          │
│   └────────┴──────────────┘                          │
└──────────────────────────────────────────────────────┘
```

**INCLUDE columns** avoid "key lookups" — SQL Server can get all needed data from the index without going back to the table.

---

## Q2: ACID Properties

**Question:** Explain ACID with a banking transfer example.

**Answer:**

```text
TRANSFERRING ₹5000 FROM ACCOUNT A TO ACCOUNT B:

ATOMICITY (All or Nothing):
┌──────────────────────────────────────┐
│ BEGIN TRANSACTION                    │
│   UPDATE Accounts SET Balance -= 5000│
│     WHERE Id = 'A';                  │
│   UPDATE Accounts SET Balance += 5000│  ← Either BOTH execute
│     WHERE Id = 'B';                  │    or NEITHER does
│ COMMIT                               │
│                                      │
│ If step 2 fails → step 1 ROLLED BACK│
│ Money is never "lost"                │
└──────────────────────────────────────┘

CONSISTENCY (Valid state to valid state):
┌──────────────────────────────────────┐
│ Before: A=₹10,000  B=₹5,000         │
│         Total = ₹15,000              │
│ After:  A=₹5,000   B=₹10,000        │
│         Total = ₹15,000  ✅ Same!    │
│                                      │
│ Constraints enforced:                │
│   CHECK (Balance >= 0)               │
│   If transfer would make A negative  │
│   → Transaction REJECTED             │
└──────────────────────────────────────┘

ISOLATION (Transactions don't interfere):
┌──────────────────────────────────────┐
│ Transaction 1: Transfer A→B         │
│ Transaction 2: Check balance of A   │
│                                      │
│ T2 should NOT see A's balance after  │
│ T1 deducted but before T1 committed  │
│ (that's a "dirty read")             │
└──────────────────────────────────────┘

DURABILITY (Committed = Permanent):
┌──────────────────────────────────────┐
│ Once COMMIT succeeds:                │
│   → Data written to Transaction Log  │
│   → Even if server crashes 1ms later │
│   → Data is recoverable from log     │
│   → Write-Ahead Logging (WAL)        │
└──────────────────────────────────────┘
```

---

## Q3: Isolation Levels

**Question:** Your banking API shows a customer's balance. Two transactions run simultaneously — one reads, one writes. What problems can occur at each isolation level?

**Answer:**

```text
ISOLATION LEVEL PROBLEMS:

READ UNCOMMITTED (no locks):
  "Dirty Read" — T2 reads data T1 hasn't committed yet
  T1: UPDATE Balance = 0 WHERE Id = 'A'  (not committed)
  T2: SELECT Balance FROM Accounts WHERE Id = 'A'
  T2 sees: Balance = 0  ← BUT T1 might ROLLBACK!
  T1: ROLLBACK  → Balance is actually still ₹10,000

READ COMMITTED (default in SQL Server):
  No dirty reads ✅
  "Non-Repeatable Read" — T2 reads different values
  T2: SELECT Balance → ₹10,000
  T1: UPDATE Balance = ₹5,000 (committed)
  T2: SELECT Balance → ₹5,000  ← Changed!

REPEATABLE READ:
  No dirty reads ✅, No non-repeatable reads ✅
  "Phantom Read" — new rows appear
  T2: SELECT COUNT(*) FROM Transactions → 10
  T1: INSERT INTO Transactions (committed)
  T2: SELECT COUNT(*) FROM Transactions → 11  ← New row!

SERIALIZABLE (strictest):
  No dirty reads ✅, No non-repeatable reads ✅, No phantoms ✅
  ⚠️ SLOW — full table locks, high contention
  Used for: critical financial calculations

SNAPSHOT (SQL Server special):
  Uses row versioning (tempdb)
  Each transaction sees a consistent snapshot
  No locks on reads ✅
  ✅ Best for read-heavy banking APIs
```

```text
ISOLATION LEVEL COMPARISON:
┌───────────────────┬───────┬──────────┬─────────┬──────────┐
│ Level             │ Dirty │ Non-Rep  │ Phantom │ Perf     │
│                   │ Read  │ Read     │ Read    │          │
├───────────────────┼───────┼──────────┼─────────┼──────────┤
│ READ UNCOMMITTED  │ ❌    │ ❌       │ ❌      │ ⚡ Fast  │
│ READ COMMITTED    │ ✅    │ ❌       │ ❌      │ 🔵 Good  │
│ REPEATABLE READ   │ ✅    │ ✅       │ ❌      │ 🟡 Med   │
│ SERIALIZABLE      │ ✅    │ ✅       │ ✅      │ 🔴 Slow  │
│ SNAPSHOT           │ ✅    │ ✅       │ ✅      │ 🟢 Good* │
└───────────────────┴───────┴──────────┴─────────┴──────────┘
*Snapshot uses extra tempdb space
```

---

## Q4: Deadlocks

**Question:** Why does this scenario cause a deadlock?

```sql
-- Transaction 1:
BEGIN TRAN
  UPDATE Accounts SET Balance -= 1000 WHERE Id = 1  -- Locks Row 1
  WAITFOR DELAY '00:00:02'
  UPDATE Accounts SET Balance += 1000 WHERE Id = 2  -- Needs Row 2 (locked by T2!)

-- Transaction 2 (concurrent):
BEGIN TRAN
  UPDATE Accounts SET Balance -= 500 WHERE Id = 2   -- Locks Row 2
  WAITFOR DELAY '00:00:02'
  UPDATE Accounts SET Balance += 500 WHERE Id = 1   -- Needs Row 1 (locked by T1!)
```

**Answer:**

```text
DEADLOCK:
┌──────────────────────────────────────────────────────┐
│ T1 holds lock on Row 1 → Needs lock on Row 2        │
│        ↕                        ↕                    │
│ T2 holds lock on Row 2 → Needs lock on Row 1        │
│                                                      │
│ Both waiting for each other → DEADLOCK! 💀           │
│                                                      │
│ SQL Server detects it and kills one transaction:     │
│ "Transaction was deadlocked on resources and         │
│  has been chosen as the deadlock victim."            │
│                                                      │
│ FIX: Always access resources in SAME ORDER!          │
│ T1: Lock Row 1, then Row 2                          │
│ T2: Lock Row 1, then Row 2 (same order!)            │
│ → No circular dependency → No deadlock              │
└──────────────────────────────────────────────────────┘
```

**Prevention in .NET Core API:**
```csharp
// Use retry policy for deadlock victims
services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: new[] { 1205 } // 1205 = deadlock error
        )));
```

---

## Q5: Execution Plans

**Question:** How do you find out why a query is slow?

**Answer:**

```sql
-- View execution plan
SET STATISTICS IO ON;
SET STATISTICS TIME ON;

SELECT c.Name, a.Balance, t.Amount
FROM Customers c
JOIN Accounts a ON c.Id = a.CustomerId
JOIN Transactions t ON a.Id = t.AccountId
WHERE c.Name = 'John'
AND t.CreatedAt > '2024-01-01';

-- Key things to look for in execution plan:
```

```text
EXECUTION PLAN RED FLAGS:
┌──────────────────────────────────────────────────────┐
│ 🔴 Table Scan (no index used)                        │
│    → Solution: Create appropriate index              │
│                                                      │
│ 🔴 Key Lookup (index doesn't cover query)            │
│    → Solution: Add INCLUDE columns to index          │
│                                                      │
│ 🔴 High Estimated Row Count (wrong statistics)       │
│    → Solution: UPDATE STATISTICS tableName           │
│                                                      │
│ 🔴 Sort operation (no index for ORDER BY)            │
│    → Solution: Index on sort column                  │
│                                                      │
│ 🟢 Index Seek (targeted lookup — fast!)              │
│ 🟢 Nested Loop Join (small result sets)              │
│ 🟢 Low actual row count                             │
└──────────────────────────────────────────────────────┘
```

---

## Q6: Connection String in .NET Core

**Question:** What's wrong with this connection string?

```json
{
    "ConnectionStrings": {
        "DefaultConnection": "Server=localhost;Database=BankDB;User Id=sa;Password=MyPassword123;"
    }
}
```

**Answer:**

```text
PROBLEMS:
┌──────────────────────────────────────────────────────┐
│ 1. Password in appsettings.json → committed to Git! │
│    Fix: Use User Secrets or environment variables    │
│                                                      │
│ 2. Using 'sa' (system admin) → too much privilege!  │
│    Fix: Create specific app user with limited perms  │
│                                                      │
│ 3. No connection pooling settings                    │
│    Fix: Add pooling parameters                       │
│                                                      │
│ 4. No encryption                                     │
│    Fix: Add Encrypt=True for production             │
└──────────────────────────────────────────────────────┘

✅ ENTERPRISE CONNECTION STRING:
"Server=db-server;Database=BankDB;
 User Id=app_user;Password=***;
 Encrypt=True;TrustServerCertificate=False;
 Connection Timeout=30;
 Max Pool Size=100;Min Pool Size=5;
 MultipleActiveResultSets=True;
 Application Name=BankingApi"

✅ WINDOWS AUTH (no password needed):
"Server=db-server;Database=BankDB;
 Integrated Security=True;
 Encrypt=True;TrustServerCertificate=False"
```

---

## Q7: Stored Procedures — When to Use?

**Question:** Should you use stored procedures in a .NET Core API?

**Answer:**

```text
STORED PROCEDURES vs EF CORE/LINQ:
┌────────────────────┬────────────────────────────────┐
│ Use Stored Procs   │ Use EF Core / LINQ             │
├────────────────────┼────────────────────────────────┤
│ Complex reports    │ Standard CRUD operations       │
│ Batch operations   │ Simple queries                 │
│ Performance-       │ Entity relationships           │
│   critical queries │ Migrations (schema changes)    │
│ Legacy DB access   │ Unit of Work pattern           │
│ Security (limited  │ Change tracking                │
│   direct table     │ Most business operations       │
│   access)          │                                │
└────────────────────┴────────────────────────────────┘
```

```csharp
// Calling stored procedure from EF Core
var customers = await _context.Customers
    .FromSqlRaw("EXEC sp_GetActiveCustomers @MinBalance = {0}", 1000)
    .ToListAsync();

// With output parameter (use ADO.NET)
using var connection = _context.Database.GetDbConnection();
using var command = connection.CreateCommand();
command.CommandText = "sp_GetAccountBalance";
command.CommandType = CommandType.StoredProcedure;
command.Parameters.Add(new SqlParameter("@AccountId", accountId));

var outputParam = new SqlParameter("@Balance", SqlDbType.Decimal)
    { Direction = ParameterDirection.Output };
command.Parameters.Add(outputParam);

await connection.OpenAsync();
await command.ExecuteNonQueryAsync();
var balance = (decimal)outputParam.Value;
```

---

## Q8: N+1 Query Problem (Preview for Phase 7)

**Question:** This code generates 101 SQL queries for 100 customers. Why?

```csharp
var customers = await _context.Customers.ToListAsync(); // Query 1
foreach (var customer in customers)
{
    var accounts = customer.Accounts; // Query 2, 3, 4... 101!
    Console.WriteLine($"{customer.Name}: {accounts.Count} accounts");
}
```

**Answer:**

```text
N+1 PROBLEM:
┌──────────────────────────────────────────────────────┐
│ Query 1: SELECT * FROM Customers          (1 query)  │
│ Query 2: SELECT * FROM Accounts WHERE CustId = 1     │
│ Query 3: SELECT * FROM Accounts WHERE CustId = 2     │
│ Query 4: SELECT * FROM Accounts WHERE CustId = 3     │
│ ...                                                  │
│ Query 101: SELECT * FROM Accounts WHERE CustId = 100 │
│                                                      │
│ Total: 1 + N queries = 101 queries! 🐢               │
└──────────────────────────────────────────────────────┘

FIX: Use .Include() (eager loading)
var customers = await _context.Customers
    .Include(c => c.Accounts)  // JOIN in single query
    .ToListAsync();            // 1 query total! 🚀

SQL generated:
SELECT c.*, a.*
FROM Customers c
LEFT JOIN Accounts a ON c.Id = a.CustomerId
```

---

## Q9: SQL Injection

**Question:** What's the vulnerability here?

```csharp
var query = $"SELECT * FROM Customers WHERE Name = '{searchName}'";
var customers = await _context.Customers.FromSqlRaw(query).ToListAsync();
```

If `searchName` = `' OR 1=1 --`?

**Answer:**

```text
SQL INJECTION:
┌──────────────────────────────────────────────────────┐
│ Input: ' OR 1=1 --                                   │
│                                                      │
│ Generated SQL:                                       │
│ SELECT * FROM Customers WHERE Name = '' OR 1=1 --'   │
│                                          ↑     ↑     │
│                              Always true! Comment!   │
│                                                      │
│ Result: Returns ALL customers! 💥                    │
│ Worse: ' ; DROP TABLE Customers --                    │
│ → Deletes entire table!                              │
└──────────────────────────────────────────────────────┘

✅ FIX: Always use parameterized queries
var customers = await _context.Customers
    .FromSqlRaw("SELECT * FROM Customers WHERE Name = {0}", searchName)
    .ToListAsync();
// {0} is parameterized — SQL Server treats input as DATA, not CODE

✅ BETTER: Use LINQ (always parameterized)
var customers = await _context.Customers
    .Where(c => c.Name == searchName)
    .ToListAsync();
```

---

## Q10: Transactions in .NET Core

**Question:** How do you ensure multiple database operations are atomic?

**Answer:**

```csharp
// Option 1: EF Core SaveChanges (implicit transaction)
_context.Customers.Add(customer);
_context.Accounts.Add(account);
await _context.SaveChangesAsync(); // One transaction — atomic!

// Option 2: Explicit transaction (multiple SaveChanges)
using var transaction = await _context.Database.BeginTransactionAsync();
try
{
    _context.Customers.Add(customer);
    await _context.SaveChangesAsync();

    _context.Accounts.Add(new Account { CustomerId = customer.Id });
    await _context.SaveChangesAsync();

    await transaction.CommitAsync();  // Both committed
}
catch
{
    await transaction.RollbackAsync(); // Both rolled back
    throw;
}

// Option 3: TransactionScope (spans multiple DbContexts)
using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
await _sqlContext.SaveChangesAsync();
await _auditContext.SaveChangesAsync();
scope.Complete(); // Both committed
```
