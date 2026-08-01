# Mastering ASP.NET Core Web API
## PHASE 7 – Entity Framework Core: From Fundamentals to Enterprise

> **Principal Architect's Note:** EF Core is the standard ORM for .NET applications. Understanding it deeply—tracking, migrations, performance pitfalls, concurrency—is essential. We will also cover where EF Core should NOT be used (batch operations, complex analytics) and when to drop to Dapper instead.

---

## 7.1 What is an ORM and Why EF Core?

### Without ORM (Raw ADO.NET):
```csharp
// Manual, verbose, error-prone
using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
var command = new SqlCommand("SELECT * FROM Customers WHERE Id = @id", connection);
command.Parameters.AddWithValue("@id", id);
using var reader = await command.ExecuteReaderAsync();
if (await reader.ReadAsync())
{
    // Manually map each column – tedious and fragile
    var customer = new Customer
    {
        Id = reader.GetInt32(0),
        FirstName = reader.GetString(1),
        // ... 10 more columns ...
    };
}
```

### With EF Core:
```csharp
// Clean, strongly-typed, automatically mapped
var customer = await _context.Customers.FindAsync(id);
```

### When to Use What:
```text
┌─────────────────────────────────────────────────────────────────┐
│              EF CORE vs DAPPER DECISION GUIDE                    │
├────────────────────────┬────────────────────────────────────────┤
│ Use EF Core when:      │ Use Dapper when:                        │
├────────────────────────┼────────────────────────────────────────┤
│ Standard CRUD ops      │ Complex reporting queries               │
│ Simple queries         │ Batch operations (update 1M rows)      │
│ Relationship loading   │ Stored procedure output mapping        │
│ Migrations needed      │ Maximum query control needed           │
│ Unit of Work pattern   │ Legacy database with weird schema      │
│ Audit/tracking needed  │ Real-time dashboards                   │
└────────────────────────┴────────────────────────────────────────┘
Enterprise Best Practice: Use EF Core as default. Drop to Dapper for
specific performance-critical or complex queries.
```

---

## 7.2 DbContext – The Central Class

DbContext is the gateway to the database. It manages:
- Database connections (via connection pooling)
- Entity tracking (change tracker)
- Transaction management
- Migration management

### Creating a Production-Ready DbContext:
```csharp
using BankingApi.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace BankingApi.Infrastructure.Data;

public class BankingDbContext : DbContext
{
    // Constructor takes DbContextOptions (injected by DI)
    public BankingDbContext(DbContextOptions<BankingDbContext> options)
        : base(options) { }

    // ─── DbSets ────────────────────────────────────────────────────────────
    // Each DbSet<T> represents a table. Use the lambda syntax for null safety.
    public DbSet<Customer>    Customers    => Set<Customer>();
    public DbSet<Account>     Accounts     => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Loan>        Loans        => Set<Loan>();
    public DbSet<Branch>      Branches     => Set<Branch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations from this assembly
        // This avoids a giant OnModelCreating method
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankingDbContext).Assembly);
    }

    // Override SaveChangesAsync to implement automatic auditing
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Auto-set UpdatedAt for modified entities that implement IAuditable
        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = DateTime.UtcNow;

            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
```

### Separate Entity Configuration (IEntityTypeConfiguration):
```csharp
// BankingApi.Infrastructure/Data/Configurations/CustomerConfiguration.cs
using BankingApi.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankingApi.Infrastructure.Data.Configurations;

// Implement IEntityTypeConfiguration<T> instead of putting config in OnModelCreating
// This keeps the DbContext clean and each entity self-contained.
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityColumn();

        builder.Property(e => e.CustomerNumber)
               .IsRequired()
               .HasMaxLength(20)
               .IsUnicode(false);  // VARCHAR not NVARCHAR (ASCII data)

        builder.HasIndex(e => e.CustomerNumber)
               .IsUnique()
               .HasDatabaseName("UQ_Customers_CustomerNumber");

        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(100);

        builder.HasIndex(e => e.Email)
               .IsUnique()
               .HasDatabaseName("UQ_Customers_Email");

        builder.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

        // Ignore computed properties
        builder.Ignore(e => e.FullName);
        builder.Ignore(e => e.Age);

        // Relationship: Customer has many Accounts
        builder.HasMany(c => c.Accounts)
               .WithOne(a => a.Customer)
               .HasForeignKey(a => a.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
```

---

## 7.3 Migrations in Depth

### Migration Lifecycle:
```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                          MIGRATION LIFECYCLE                                  │
│                                                                               │
│  1. Developer changes entity (e.g., adds Address property to Customer)        │
│                          │                                                    │
│  2. Run: dotnet ef migrations add AddCustomerAddress                          │
│     EF Core compares current model snapshot vs. database schema               │
│     Generates: Migrations/20240601_AddCustomerAddress.cs                     │
│                          │                                                    │
│  3. Review the generated migration file (always do this!)                     │
│                          │                                                    │
│  4. Run: dotnet ef database update                                            │
│     EF Core applies pending migrations in order                               │
│     Records applied migrations in __EFMigrationsHistory table                 │
│                          │                                                    │
│  5. Commit migration file to Git → Team members apply it                      │
└──────────────────────────────────────────────────────────────────────────────┘
```

### Understanding a Generated Migration:
```csharp
// Migrations/20240601123456_AddCustomerAddress.cs
public partial class AddCustomerAddress : Migration
{
    // Up() is called when migrating forward (applying the migration)
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Address",
            table: "Customers",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Customers_Email",
            table: "Customers",
            column: "Email",
            unique: true);
    }

    // Down() is called when rolling back the migration
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Customers_Email",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "Address",
            table: "Customers");
    }
}
```

### Production Migration Strategy:
```powershell
# NEVER run dotnet ef database update in production directly!
# Instead, generate an idempotent SQL script and have the DBA review it.

dotnet ef migrations script --idempotent \
    --output Scripts/migration_v2.1.sql \
    --project BankingApi.Infrastructure \
    --startup-project BankingApi.Web

# The SQL script checks if each migration was already applied
# Safe to run multiple times (idempotent)
```

---

## 7.4 LINQ Queries – Patterns and Anti-Patterns

### Basic LINQ:
```csharp
// Single entity by primary key (fastest – uses key lookup)
var customer = await _context.Customers.FindAsync(id);

// First matching record (throws if not found)
var customer = await _context.Customers
    .FirstAsync(c => c.Email == "test@test.com");

// First matching record (returns null if not found – more common)
var customer = await _context.Customers
    .FirstOrDefaultAsync(c => c.Email == "test@test.com");

// Filter + projection (only select what you need)
var emails = await _context.Customers
    .Where(c => c.IsActive)
    .Select(c => new { c.Id, c.Email, c.FirstName })
    .ToListAsync();

// Pagination
var page = await _context.Customers
    .Where(c => c.IsActive)
    .OrderBy(c => c.LastName)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

### LINQ Anti-Patterns (very common mistakes):
```csharp
// ❌ TERRIBLE: Client-side evaluation – loads ALL rows into memory then filters!
var activeCustomers = _context.Customers.ToList()  // 1M rows loaded!
    .Where(c => c.IsActive);                        // Filtered in C#, not SQL

// ✅ CORRECT: Filter in SQL
var activeCustomers = await _context.Customers
    .Where(c => c.IsActive)
    .ToListAsync();

// ❌ N+1 QUERY PROBLEM: Runs 1 query for customers + 1 query PER customer for accounts
var customers = await _context.Customers.ToListAsync();
foreach (var customer in customers)
{
    var accounts = customer.Accounts;  // This triggers a NEW query for EACH customer!
}

// ✅ CORRECT: Use Include() to eager load in ONE query with JOIN
var customers = await _context.Customers
    .Include(c => c.Accounts)
    .ToListAsync();

// ❌ Tracking query for read-only data (wastes memory with change tracker)
var customers = await _context.Customers.ToListAsync();  // All tracked!

// ✅ AsNoTracking() for read-only queries (30-50% faster)
var customers = await _context.Customers
    .AsNoTracking()
    .ToListAsync();
```

---

## 7.5 Loading Strategies

### Eager Loading (Include):
```csharp
// Load customer WITH accounts and each account's transactions in one query
var customer = await _context.Customers
    .Include(c => c.Accounts)
        .ThenInclude(a => a.Transactions.OrderByDescending(t => t.TransactionDate).Take(10))
    .AsNoTracking()
    .FirstOrDefaultAsync(c => c.Id == customerId);

// ⚠ Warning: Including many levels can produce very large queries (cartesian explosion).
// Use Split Queries for large includes:
var customer = await _context.Customers
    .Include(c => c.Accounts)
        .ThenInclude(a => a.Transactions)
    .AsSplitQuery()  // Runs separate queries instead of one big JOIN
    .FirstOrDefaultAsync(c => c.Id == customerId);
```

### Explicit Loading (load on demand):
```csharp
var customer = await _context.Customers.FindAsync(customerId);

// Later, explicitly load accounts when needed
await _context.Entry(customer)
    .Collection(c => c.Accounts)
    .LoadAsync();
```

### No Tracking with Projections (Best for Read APIs):
```csharp
// Most efficient read pattern: project directly to DTO in database query
var customerDto = await _context.Customers
    .AsNoTracking()
    .Where(c => c.Id == customerId)
    .Select(c => new CustomerDetailDto(
        c.Id,
        c.CustomerNumber,
        c.FirstName + " " + c.LastName,
        c.Email,
        c.PhoneNumber,
        c.NationalId,
        c.Address,
        c.DateOfBirth,
        DateTime.UtcNow.Year - c.DateOfBirth.Year,
        c.IsActive,
        c.CreatedAt,
        c.Accounts.Select(a => new AccountSummaryDto(
            a.Id, a.AccountNumber, a.AccountType.ToString(), a.Balance, a.Currency))
    ))
    .FirstOrDefaultAsync();
```

---

## 7.6 Concurrency Control

### The Concurrency Problem in Banking:
```text
Timeline:
T1: User A reads account balance: 1000
T2: User B reads account balance: 1000
T3: User A deducts 200, saves 800  → DB: 800
T4: User B deducts 300, saves 700  → DB: 700  ← WRONG! Should be 500!

This is the "Lost Update" problem. Without concurrency control,
money can be lost!
```

### Optimistic Concurrency with Row Version:
```csharp
// Add to entity:
public class Account
{
    // ... existing properties ...

    // RowVersion is a SQL Server TIMESTAMP/ROWVERSION column.
    // SQL Server automatically increments it on every UPDATE.
    // EF Core uses this as a concurrency token.
    [Timestamp]
    public byte[]? RowVersion { get; set; }
}

// In DbContext configuration:
builder.Property(e => e.RowVersion)
       .IsRowVersion()
       .IsConcurrencyToken();

// When EF Core updates a row, it adds WHERE RowVersion = @original_version
// If another transaction updated the row first, the WHERE clause matches 0 rows
// → EF Core throws DbUpdateConcurrencyException → we handle it:

public async Task<Result<AccountDto>> WithdrawAsync(string accountNumber, decimal amount)
{
    int retries = 0;
    while (retries < 3)
    {
        try
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);

            if (account!.Balance < amount)
                return Result<AccountDto>.Failure("Insufficient funds.");

            account.Balance -= amount;
            await _context.SaveChangesAsync();

            return Result<AccountDto>.Success(MapToDto(account));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            retries++;
            if (retries >= 3) throw;

            // Reload the entity from database and retry
            await ex.Entries.Single().ReloadAsync();
        }
    }

    return Result<AccountDto>.Failure("Transaction failed after retries.");
}
```

---

## 7.7 Raw SQL and Stored Procedures with EF Core

### Calling Stored Procedures:
```csharp
// Execute a stored procedure that returns entities
var transactions = await _context.Transactions
    .FromSqlRaw(
        "EXEC sp_GetAccountStatement @AccountNumber, @FromDate, @ToDate",
        new SqlParameter("@AccountNumber", accountNumber),
        new SqlParameter("@FromDate", fromDate),
        new SqlParameter("@ToDate", toDate))
    .AsNoTracking()
    .ToListAsync();

// Execute a stored procedure with no return set (like process interest)
await _context.Database.ExecuteSqlRawAsync(
    "EXEC sp_ProcessDailyInterest",
    cancellationToken);

// Raw SQL query (returns custom projection – not a mapped entity)
var summary = await _context.Database
    .SqlQueryRaw<AccountSummaryDto>(
        @"SELECT a.AccountNumber, SUM(t.Amount) as TotalDeposits
          FROM Accounts a
          JOIN Transactions t ON a.AccountId = t.AccountId
          WHERE t.TransactionType = 1
          GROUP BY a.AccountNumber")
    .ToListAsync();
```

---

## 7.8 Repository and Unit of Work Pattern

### Generic Repository:
```csharp
// BankingApi.Core/Interfaces/Repositories/IRepository.cs
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(T entity, CancellationToken ct = default);
}

// BankingApi.Infrastructure/Repositories/Repository.cs
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly BankingDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(BankingDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _dbSet.FindAsync(new object[] { id }, ct);

    public async Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default)
        => await _dbSet.AsNoTracking().ToListAsync(ct);

    public async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await _dbSet.AddAsync(entity, ct);
        return entity;
    }

    public Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        _dbSet.Update(entity);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(T entity, CancellationToken ct = default)
    {
        _dbSet.Remove(entity);
        return Task.CompletedTask;
    }
}
```

### Unit of Work Pattern:
```csharp
// The Unit of Work coordinates multiple repositories under a single transaction.
// CRITICAL for banking: account debit + account credit must happen atomically.

// BankingApi.Core/Interfaces/IUnitOfWork.cs
public interface IUnitOfWork : IDisposable
{
    ICustomerRepository Customers { get; }
    IAccountRepository Accounts { get; }
    ITransactionRepository Transactions { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}

// BankingApi.Infrastructure/Data/UnitOfWork.cs
public class UnitOfWork : IUnitOfWork
{
    private readonly BankingDbContext _context;
    private IDbContextTransaction? _transaction;

    public ICustomerRepository Customers { get; }
    public IAccountRepository Accounts { get; }
    public ITransactionRepository Transactions { get; }

    public UnitOfWork(BankingDbContext context,
                      ICustomerRepository customers,
                      IAccountRepository accounts,
                      ITransactionRepository transactions)
    {
        _context = context;
        Customers = customers;
        Accounts = accounts;
        Transactions = transactions;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
        => _transaction = await _context.Database.BeginTransactionAsync(ct);

    public async Task CommitAsync(CancellationToken ct = default)
    {
        await _context.SaveChangesAsync(ct);
        if (_transaction is not null)
            await _transaction.CommitAsync(ct);
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
            await _transaction.RollbackAsync(ct);
    }

    public void Dispose() => _context.Dispose();
}

// Usage in AccountService:
public async Task<Result> TransferAsync(string from, string to, decimal amount)
{
    await _unitOfWork.BeginTransactionAsync();
    try
    {
        var fromAccount = await _unitOfWork.Accounts.GetByAccountNumberAsync(from);
        var toAccount   = await _unitOfWork.Accounts.GetByAccountNumberAsync(to);

        fromAccount!.Balance -= amount;
        toAccount!.Balance   += amount;

        await _unitOfWork.Accounts.UpdateAsync(fromAccount);
        await _unitOfWork.Accounts.UpdateAsync(toAccount);

        // Both changes committed in ONE transaction
        await _unitOfWork.CommitAsync();
        return Result.Success();
    }
    catch
    {
        await _unitOfWork.RollbackAsync();
        throw;
    }
}
```

---

## 7.9 EF Core Performance Optimization Summary

```text
PERFORMANCE CHECKLIST FOR EF CORE:

✅ Use AsNoTracking() for all read-only queries
✅ Project to DTOs directly in the query (Select() before ToListAsync())
✅ Use FindAsync() for primary key lookups (uses identity map cache)
✅ Use AnyAsync() instead of CountAsync() > 0 (AnyAsync stops at first match)
✅ Use pagination (Skip/Take) – never return unbounded result sets
✅ Add indexes for all WHERE and JOIN columns
✅ Use AsSplitQuery() for queries with multiple Include() levels
✅ Batch inserts with AddRangeAsync() not AddAsync() in a loop
✅ Use ExecuteUpdateAsync() for bulk updates (EF Core 7+) instead of load-modify-save
✅ Pool DbContext (enabled by default in ASP.NET Core DI)

❌ Never use .ToList() before .Where()
❌ Never load navigation properties you don't need
❌ Never use lazy loading in web API contexts (causes N+1 queries)
❌ Never use synchronous EF Core methods (.Find(), .SaveChanges()) in ASP.NET Core
```

### EF Core 7+ Bulk Operations:
```csharp
// Update all savings accounts interest rate (without loading them into memory!)
await _context.Accounts
    .Where(a => a.AccountType == AccountType.Savings && a.IsActive)
    .ExecuteUpdateAsync(setters => setters
        .SetProperty(a => a.InterestRate, a => a.InterestRate + 0.25m));

// Delete all closed accounts older than 7 years (without loading them!)
await _context.Accounts
    .Where(a => !a.IsActive && a.ClosedAt < DateTime.UtcNow.AddYears(-7))
    .ExecuteDeleteAsync();
```

---

## 7.10 Dapper for Complex Queries

```csharp
// Install: dotnet add package Dapper

public class ReportRepository : IReportRepository
{
    private readonly string _connectionString;

    public ReportRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public async Task<IEnumerable<MonthlyTransactionSummary>> GetMonthlyReportAsync(int year)
    {
        const string sql = @"
            SELECT
                MONTH(t.TransactionDate) AS Month,
                YEAR(t.TransactionDate)  AS Year,
                SUM(CASE WHEN t.TransactionType = 1 THEN t.Amount ELSE 0 END) AS TotalDeposits,
                SUM(CASE WHEN t.TransactionType = 2 THEN t.Amount ELSE 0 END) AS TotalWithdrawals,
                COUNT(*) AS TransactionCount
            FROM Transactions t
            WHERE YEAR(t.TransactionDate) = @Year
            GROUP BY YEAR(t.TransactionDate), MONTH(t.TransactionDate)
            ORDER BY Month;";

        // Dapper opens and closes the connection automatically
        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<MonthlyTransactionSummary>(sql, new { Year = year });
    }

    public async Task<CustomerRiskProfile> GetCustomerRiskProfileAsync(int customerId)
    {
        // Multi-query: Dapper fetches two result sets in one round trip
        const string sql = @"
            SELECT c.*, SUM(a.Balance) as TotalBalance
            FROM Customers c JOIN Accounts a ON c.CustomerId = a.CustomerId
            WHERE c.CustomerId = @CustomerId
            GROUP BY c.CustomerId;

            SELECT LoanId, LoanType, OutstandingAmount, Status
            FROM Loans WHERE CustomerId = @CustomerId;";

        using var connection = new SqlConnection(_connectionString);
        using var multi = await connection.QueryMultipleAsync(sql, new { CustomerId = customerId });

        var profile = await multi.ReadFirstOrDefaultAsync<CustomerRiskProfile>();
        var loans   = await multi.ReadAsync<LoanSummary>();

        profile!.Loans = loans.ToList();
        return profile;
    }
}
```

---

## 7.11 Interview Questions (Phase 7)

**Beginner:**
1. What is the difference between `FirstOrDefault()` and `Find()` in EF Core?
2. What is `AsNoTracking()` and when should you use it?
3. What does `SaveChangesAsync()` actually do?

**Intermediate:**
1. Explain the N+1 query problem in EF Core and how to solve it.
2. What is the difference between eager loading (`Include`), explicit loading, and lazy loading? Which do you use in Web APIs?
3. What is the Unit of Work pattern and why is it important for banking transactions?

**Senior/Architect:**
1. How does EF Core's change tracker work internally? What is the difference between `Attached`, `Added`, `Modified`, `Deleted`, and `Detached` states?
2. Explain optimistic concurrency with `RowVersion`. What happens at the database level when a concurrency conflict occurs?
3. When would you choose Dapper over EF Core in a banking application? Give a concrete example.

---

> Phase 7 Complete. Continue to Phase 8.
