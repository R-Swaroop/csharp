# Mastering ASP.NET Core Web API
## PHASE 6 – SQL Server: From Architecture to Production

> **Principal Architect's Note:** SQL Server is the backbone of enterprise .NET banking applications. A developer who understands SQL Server internals—indexes, transactions, isolation levels, execution plans—is worth 10x more than one who just writes LINQ queries. This phase will make you that developer.

---

## 6.1 SQL Server Internal Architecture

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                         SQL SERVER ENGINE ARCHITECTURE                        │
│                                                                               │
│  ┌─────────────────────────────────────────────────────────────────────────┐ │
│  │                         RELATIONAL ENGINE                               │ │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────────────────┐   │ │
│  │  │ Query Parser  │→ │ Query Optim.  │→ │   Query Executor          │   │ │
│  │  │ (Parses SQL)  │  │ (Best Plan)   │  │ (Runs the plan)           │   │ │
│  │  └───────────────┘  └───────────────┘  └───────────────────────────┘   │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
│                                    │                                          │
│                                    ▼                                          │
│  ┌─────────────────────────────────────────────────────────────────────────┐ │
│  │                         STORAGE ENGINE                                  │ │
│  │  ┌──────────────────────┐  ┌──────────────────────────────────────────┐│ │
│  │  │   Buffer Pool         │  │    Transaction Log Manager               ││ │
│  │  │  (In-Memory Cache)    │  │  (Write-Ahead Log - WAL)                 ││ │
│  │  │  8KB Data Pages       │  │  Ensures durability (ACID)               ││ │
│  │  └──────────────────────┘  └──────────────────────────────────────────┘│ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
│                                    │                                          │
│                                    ▼                                          │
│  ┌─────────────────────────────────────────────────────────────────────────┐ │
│  │                           DISK (MDF / LDF)                              │ │
│  │   .mdf = Primary Data File    .ldf = Transaction Log File               │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────────────┘
```

### Key Concepts:
- **Buffer Pool:** SQL Server caches frequently used 8KB data pages in memory. A cache hit is thousands of times faster than a disk read.
- **Write-Ahead Logging (WAL):** Before any data page is written to disk, the transaction log entry is written first. This guarantees durability and enables rollback.
- **Query Optimizer:** Automatically chooses the most efficient execution plan (uses indexes, hash joins, nested loops). Understanding this helps you write better queries.

---

## 6.2 Database Design for Banking

### Creating the Banking Database:
```sql
-- Always create the database first
CREATE DATABASE BankingDb
ON PRIMARY
(
    NAME = 'BankingDb',
    FILENAME = 'C:\SQLData\BankingDb.mdf',
    SIZE = 100MB,
    MAXSIZE = 10GB,
    FILEGROWTH = 100MB
)
LOG ON
(
    NAME = 'BankingDb_Log',
    FILENAME = 'C:\SQLData\BankingDb_Log.ldf',
    SIZE = 50MB,
    MAXSIZE = 5GB,
    FILEGROWTH = 50MB
);

USE BankingDb;
GO
```

### Schema Design – Banking Tables:
```sql
-- ─── Branches Table ──────────────────────────────────────────────────────────
CREATE TABLE Branches
(
    BranchId        INT IDENTITY(1,1) PRIMARY KEY,
    BranchCode      VARCHAR(10)      NOT NULL UNIQUE,
    BranchName      NVARCHAR(100)    NOT NULL,
    Address         NVARCHAR(500),
    City            NVARCHAR(50),
    IFSC            VARCHAR(11)      NOT NULL UNIQUE,
    IsActive        BIT              NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE()
);

-- ─── Customers Table ──────────────────────────────────────────────────────────
CREATE TABLE Customers
(
    CustomerId      INT IDENTITY(1,1) PRIMARY KEY,
    CustomerNumber  VARCHAR(20)     NOT NULL,
    FirstName       NVARCHAR(50)    NOT NULL,
    LastName        NVARCHAR(50)    NOT NULL,
    Email           NVARCHAR(100)   NOT NULL,
    PhoneNumber     VARCHAR(15),
    NationalId      VARCHAR(20),
    Address         NVARCHAR(500),
    DateOfBirth     DATE            NOT NULL,
    IsActive        BIT             NOT NULL DEFAULT 1,
    BranchId        INT             NOT NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2,

    -- Constraints
    CONSTRAINT UQ_Customers_CustomerNumber UNIQUE (CustomerNumber),
    CONSTRAINT UQ_Customers_Email          UNIQUE (Email),
    CONSTRAINT FK_Customers_Branches       FOREIGN KEY (BranchId) 
                                           REFERENCES Branches(BranchId),
    CONSTRAINT CK_Customers_Email          CHECK (Email LIKE '%@%.%'),
    CONSTRAINT CK_Customers_DOB            CHECK (DateOfBirth < CAST(GETDATE() AS DATE))
);

-- ─── Accounts Table ──────────────────────────────────────────────────────────
CREATE TABLE Accounts
(
    AccountId       INT IDENTITY(1,1) PRIMARY KEY,
    AccountNumber   VARCHAR(20)     NOT NULL,
    AccountType     TINYINT         NOT NULL,  -- 1=Savings, 2=Current, 3=FD, 4=RD
    Balance         DECIMAL(18,2)   NOT NULL DEFAULT 0,
    Currency        CHAR(3)         NOT NULL DEFAULT 'INR',
    InterestRate    DECIMAL(5,2)    NOT NULL DEFAULT 0,
    IsActive        BIT             NOT NULL DEFAULT 1,
    OpenedAt        DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    ClosedAt        DATETIME2,
    CustomerId      INT             NOT NULL,

    CONSTRAINT UQ_Accounts_AccountNumber   UNIQUE (AccountNumber),
    CONSTRAINT FK_Accounts_Customers       FOREIGN KEY (CustomerId) 
                                           REFERENCES Customers(CustomerId),
    CONSTRAINT CK_Accounts_Balance         CHECK (Balance >= 0),
    CONSTRAINT CK_Accounts_AccountType     CHECK (AccountType IN (1,2,3,4))
);

-- ─── Transactions Table ──────────────────────────────────────────────────────
-- This table will be VERY large in production (millions of rows).
-- Design it for performance from day one.
CREATE TABLE Transactions
(
    TransactionId           BIGINT IDENTITY(1,1) PRIMARY KEY,  -- BIGINT for millions of rows
    TransactionReference    VARCHAR(50)     NOT NULL,
    TransactionType         TINYINT         NOT NULL,  -- 1=Deposit, 2=Withdrawal, 3=Transfer
    Amount                  DECIMAL(18,2)   NOT NULL,
    BalanceAfterTransaction DECIMAL(18,2)   NOT NULL,
    Description             NVARCHAR(500),
    TransactionDate         DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    Status                  VARCHAR(20)     NOT NULL DEFAULT 'Completed',
    AccountId               INT             NOT NULL,

    CONSTRAINT UQ_Transactions_Reference   UNIQUE (TransactionReference),
    CONSTRAINT FK_Transactions_Accounts    FOREIGN KEY (AccountId) 
                                           REFERENCES Accounts(AccountId),
    CONSTRAINT CK_Transactions_Amount      CHECK (Amount > 0),
    CONSTRAINT CK_Transactions_Type        CHECK (TransactionType IN (1,2,3,4,5))
);

-- ─── Loans Table ─────────────────────────────────────────────────────────────
CREATE TABLE Loans
(
    LoanId          INT IDENTITY(1,1) PRIMARY KEY,
    LoanNumber      VARCHAR(20)     NOT NULL UNIQUE,
    LoanType        TINYINT         NOT NULL,  -- 1=Personal, 2=Home, 3=Car, 4=Education
    Principal       DECIMAL(18,2)   NOT NULL,
    InterestRate    DECIMAL(5,2)    NOT NULL,
    TenureMonths    INT             NOT NULL,
    EMI             DECIMAL(18,2)   NOT NULL,
    OutstandingAmount DECIMAL(18,2) NOT NULL,
    Status          VARCHAR(20)     NOT NULL DEFAULT 'Active', -- Active/Closed/NPA
    DisbursedAt     DATETIME2       NOT NULL,
    MaturityDate    DATE            NOT NULL,
    CustomerId      INT             NOT NULL,
    AccountId       INT             NOT NULL,  -- Disbursement account

    CONSTRAINT FK_Loans_Customers          FOREIGN KEY (CustomerId) 
                                           REFERENCES Customers(CustomerId),
    CONSTRAINT FK_Loans_Accounts           FOREIGN KEY (AccountId) 
                                           REFERENCES Accounts(AccountId),
    CONSTRAINT CK_Loans_Principal          CHECK (Principal > 0),
    CONSTRAINT CK_Loans_Tenure             CHECK (TenureMonths > 0)
);
```

---

## 6.3 Normalization

Normalization is the process of organizing a database to reduce data redundancy and improve integrity.

```text
NORMALIZATION LEVELS FOR BANKING DATABASE:

First Normal Form (1NF):
✅ Each column contains atomic (indivisible) values.
✅ No repeating groups.
BAD:  CustomerName, Phone1, Phone2, Phone3  (repeating)
GOOD: Customers table + CustomerPhones table (separate table)

Second Normal Form (2NF):
✅ In 1NF + every non-key column depends on the WHOLE primary key.
BAD:  OrderItem(OrderId, ProductId, ProductName, Qty)  — ProductName only depends on ProductId
GOOD: Separate Products table, OrderItems only has OrderId + ProductId + Qty

Third Normal Form (3NF):
✅ In 2NF + no transitive dependencies (non-key columns depend on other non-key columns).
BAD:  Employees(EmpId, DeptId, DeptName)  — DeptName depends on DeptId, not EmpId
GOOD: Departments(DeptId, DeptName), Employees(EmpId, DeptId)
```

---

## 6.4 Indexes – The Most Important Performance Concept

An index is a separate data structure that allows SQL Server to find rows faster (like the index of a book).

### Clustered Index:
- **The physical order of rows on disk matches the index key order.**
- Every table can have only ONE clustered index.
- The Primary Key is the clustered index by default.
- Data pages form a B-tree structure.

```text
CLUSTERED INDEX ON Accounts(AccountId):

                    Root Page
                   [50 | 100]
                  /    |     \
        [1..49]   [50..99]  [100..149]   ← Branch pages
           |           |          |
    [Data Pages:  [Data Pages:  [Data Pages:
    actual rows]  actual rows]  actual rows]
```

### Non-Clustered Index:
- A **separate** data structure containing the indexed column(s) + a pointer to the data row.
- A table can have **many** non-clustered indexes (but be careful – too many slow down writes).

```sql
-- ─── Critical Indexes for Banking Performance ──────────────────────────────

-- Customers: searched by email frequently (login)
CREATE NONCLUSTERED INDEX IX_Customers_Email
    ON Customers(Email)
    INCLUDE (CustomerId, FirstName, LastName); -- Covering index: avoids key lookup

-- Accounts: searched by AccountNumber constantly
CREATE NONCLUSTERED INDEX IX_Accounts_AccountNumber
    ON Accounts(AccountNumber)
    INCLUDE (Balance, IsActive, AccountType);

-- Transactions: most common query is "get last N transactions for account"
-- Composite index on AccountId + TransactionDate (DESC for most recent first)
CREATE NONCLUSTERED INDEX IX_Transactions_AccountId_Date
    ON Transactions(AccountId ASC, TransactionDate DESC)
    INCLUDE (Amount, TransactionType, Description, BalanceAfterTransaction);

-- Transactions: queried by date range for statements
CREATE NONCLUSTERED INDEX IX_Transactions_Date
    ON Transactions(TransactionDate DESC)
    WHERE Status = 'Completed';  -- Filtered index (only index completed transactions)
```

### When are indexes slow?
```text
WRITE PERFORMANCE IMPACT OF INDEXES:

No Index:    INSERT → write to 1 place (data page)
1 Index:     INSERT → write to 2 places (data page + index page)
5 Indexes:   INSERT → write to 6 places
10 Indexes:  INSERT → write to 11 places

Rule of Thumb for Banking:
✅ Read-heavy tables (Transactions, AuditLogs): More indexes
✅ Write-heavy tables (EventQueue, Sessions): Fewer indexes
```

---

## 6.5 Views

Views are named, stored SELECT queries. They simplify complex queries and provide a security layer.

```sql
-- View: Customer account summary (used by API for dashboard)
CREATE OR ALTER VIEW vw_CustomerAccountSummary
AS
    SELECT
        c.CustomerId,
        c.CustomerNumber,
        c.FirstName + ' ' + c.LastName AS CustomerName,
        c.Email,
        COUNT(a.AccountId)             AS TotalAccounts,
        SUM(a.Balance)                 AS TotalBalance,
        MAX(a.OpenedAt)                AS LastAccountOpened
    FROM Customers c
    LEFT JOIN Accounts a ON c.CustomerId = a.CustomerId AND a.IsActive = 1
    WHERE c.IsActive = 1
    GROUP BY c.CustomerId, c.CustomerNumber, c.FirstName, c.LastName, c.Email;
GO

-- View: Recent transactions (last 90 days) - for performance, narrow the data
CREATE OR ALTER VIEW vw_RecentTransactions
AS
    SELECT
        t.TransactionId,
        t.TransactionReference,
        t.TransactionDate,
        t.Amount,
        t.TransactionType,
        t.Description,
        t.BalanceAfterTransaction,
        a.AccountNumber,
        c.CustomerNumber,
        c.FirstName + ' ' + c.LastName AS CustomerName
    FROM Transactions t
    INNER JOIN Accounts a ON t.AccountId = a.AccountId
    INNER JOIN Customers c ON a.CustomerId = c.CustomerId
    WHERE t.TransactionDate >= DATEADD(DAY, -90, GETUTCDATE());
GO

-- Use views in queries:
SELECT * FROM vw_CustomerAccountSummary WHERE CustomerId = 1;
SELECT * FROM vw_RecentTransactions WHERE AccountNumber = 'ACC-000001';
```

---

## 6.6 Stored Procedures

Stored procedures are compiled SQL code stored in the database. Benefits: better performance (execution plan cached), security (grant EXECUTE without SELECT), reusable.

```sql
-- ─── SP: Get account statement ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetAccountStatement
    @AccountNumber  VARCHAR(20),
    @FromDate       DATETIME2,
    @ToDate         DATETIME2,
    @Page           INT = 1,
    @PageSize       INT = 50
AS
BEGIN
    SET NOCOUNT ON;  -- Prevents extra result sets (performance)

    -- Validate account exists
    IF NOT EXISTS (SELECT 1 FROM Accounts WHERE AccountNumber = @AccountNumber)
    BEGIN
        RAISERROR('Account not found: %s', 16, 1, @AccountNumber);
        RETURN;
    END

    -- Calculate total rows first (for pagination metadata)
    DECLARE @TotalRows INT;
    SELECT @TotalRows = COUNT(*)
    FROM Transactions t
    INNER JOIN Accounts a ON t.AccountId = a.AccountId
    WHERE a.AccountNumber = @AccountNumber
      AND t.TransactionDate BETWEEN @FromDate AND @ToDate;

    -- Return paginated results
    SELECT
        t.TransactionReference,
        t.TransactionDate,
        CASE t.TransactionType
            WHEN 1 THEN 'Deposit'
            WHEN 2 THEN 'Withdrawal'
            WHEN 3 THEN 'Transfer'
            WHEN 4 THEN 'Interest'
            ELSE 'Other'
        END AS TransactionType,
        t.Amount,
        t.BalanceAfterTransaction,
        t.Description,
        @TotalRows AS TotalRows  -- Include in every row for client pagination
    FROM Transactions t
    INNER JOIN Accounts a ON t.AccountId = a.AccountId
    WHERE a.AccountNumber = @AccountNumber
      AND t.TransactionDate BETWEEN @FromDate AND @ToDate
    ORDER BY t.TransactionDate DESC
    OFFSET (@Page - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- ─── SP: Process Interest (run by background job nightly) ─────────────────
CREATE OR ALTER PROCEDURE sp_ProcessDailyInterest
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    BEGIN TRY
        DECLARE @ProcessedDate DATETIME2 = GETUTCDATE();
        DECLARE @TotalAccounts INT = 0;

        -- Calculate and credit interest for all active savings accounts
        UPDATE a
        SET a.Balance = a.Balance + ROUND(a.Balance * (a.InterestRate / 100) / 365, 2)
        FROM Accounts a
        WHERE a.AccountType = 1  -- Savings
          AND a.IsActive = 1;

        SET @TotalAccounts = @@ROWCOUNT;

        -- Insert interest credit transactions
        INSERT INTO Transactions (TransactionReference, TransactionType, Amount, 
                                  BalanceAfterTransaction, Description, AccountId)
        SELECT
            'INT-' + CONVERT(VARCHAR, GETUTCDATE(), 112) + '-' + CAST(AccountId AS VARCHAR),
            4,  -- InterestCredit
            ROUND(Balance * (InterestRate / 100) / 365, 2),
            Balance,
            'Daily Interest Credit',
            AccountId
        FROM Accounts
        WHERE AccountType = 1 AND IsActive = 1;

        COMMIT TRANSACTION;

        -- Return summary
        SELECT @TotalAccounts AS AccountsProcessed, @ProcessedDate AS ProcessedAt;

    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;  -- Re-throws the original error
    END CATCH
END
GO
```

---

## 6.7 Transactions and Isolation Levels

### ACID Properties:
```text
ACID = Atomicity + Consistency + Isolation + Durability

Atomicity:   All operations in a transaction succeed, or ALL are rolled back.
             Example: Debit account A AND credit account B - both or neither.

Consistency: The database moves from one valid state to another valid state.
             Example: Total money in the system never changes during a transfer.

Isolation:   Concurrent transactions don't see each other's intermediate state.
             Controlled by Isolation Level.

Durability:  Once committed, data survives system crashes (via transaction log).
```

### Isolation Levels:
```sql
-- Read Uncommitted (Dirty Read): Fastest, least safe. Can read uncommitted data.
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

-- Read Committed (Default): Can only read committed data.
-- Still has "Non-repeatable reads" (same row can change between reads in same txn).
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

-- Repeatable Read: Same row will not change within a transaction.
-- But "phantom reads" possible (new rows added by others).
SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;

-- Serializable: Strongest isolation. Locks the range. No phantoms. Slowest.
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

-- Snapshot (MVCC): Readers don't block writers. Best for banking read queries.
-- Requires: ALTER DATABASE BankingDb SET ALLOW_SNAPSHOT_ISOLATION ON;
SET TRANSACTION ISOLATION LEVEL SNAPSHOT;
```

### Banking Recommendation:
```text
For banking APIs, use:
✅ READ COMMITTED SNAPSHOT (RCSI) – best balance of safety and concurrency.
   - Enable at DB level: ALTER DATABASE BankingDb SET READ_COMMITTED_SNAPSHOT ON;
   - Readers and writers don't block each other (uses row version store).
   - Used by most major banking applications on SQL Server.

Never use READ UNCOMMITTED in banking – you'd be reading uncommitted balance changes!
```

### Deadlock Example and Prevention:
```sql
-- DEADLOCK SCENARIO:
-- Session 1: UPDATE Accounts WHERE AccountId = 1  (holds lock on row 1)
-- Session 2: UPDATE Accounts WHERE AccountId = 2  (holds lock on row 2)
-- Session 1: UPDATE Accounts WHERE AccountId = 2  (waits for Session 2)
-- Session 2: UPDATE Accounts WHERE AccountId = 1  (waits for Session 1) → DEADLOCK!

-- PREVENTION: Always access rows in the SAME ORDER.
-- In a transfer, always lock the account with the LOWER Id first.
-- In code (C#):
var (firstAccount, secondAccount) = fromId < toId
    ? (fromAccount, toAccount)
    : (toAccount, fromAccount);
// Lock firstAccount, then secondAccount → consistent ordering prevents deadlock.
```

---

## 6.8 Execution Plans and Performance Tuning

```sql
-- See the execution plan for a query:
SET STATISTICS IO ON;
SET STATISTICS TIME ON;

EXPLAIN  -- use in SSMS: Query → Include Actual Execution Plan (Ctrl+M)

SELECT c.CustomerNumber, a.AccountNumber, a.Balance
FROM Customers c
INNER JOIN Accounts a ON c.CustomerId = a.CustomerId
WHERE c.Email = 'rajesh.kumar@bank.com';
```

### Common Performance Problems:
```sql
-- ❌ BAD: Function on indexed column prevents index seek → TABLE SCAN!
SELECT * FROM Transactions WHERE YEAR(TransactionDate) = 2024;

-- ✅ GOOD: Sargable predicate allows index seek
SELECT * FROM Transactions
WHERE TransactionDate >= '2024-01-01' AND TransactionDate < '2025-01-01';

-- ❌ BAD: Leading wildcard prevents index use
SELECT * FROM Customers WHERE Email LIKE '%@gmail.com';

-- ✅ GOOD: Trailing wildcard allows index seek
SELECT * FROM Customers WHERE Email LIKE 'rajesh%';

-- ❌ BAD: SELECT * fetches all columns (including BLOBs and unused columns)
SELECT * FROM Transactions WHERE AccountId = 1;

-- ✅ GOOD: Select only what you need
SELECT TransactionId, Amount, TransactionDate, Description
FROM Transactions WHERE AccountId = 1;
```

---

## 6.9 Connection Pooling

SQL Server connections are expensive to establish (TCP handshake, authentication). Connection pooling reuses connections.

```text
CONNECTION POOLING FLOW:

App starts → Pool is empty.

Request 1 → Pool has no connection → Create new → Use → Return to pool.
Request 2 → Pool has connection → Reuse it.
Request 3 → Pool has connection → Reuse it.
...

Pool Settings (in Connection String):
Min Pool Size = 5   → Keep 5 connections always open (warm pool)
Max Pool Size = 100 → Never open more than 100 connections
Connection Timeout = 30s → Wait max 30s for a free connection
```

```csharp
// Enterprise Connection String with Pool Settings:
"DefaultConnection": "Server=localhost;Database=BankingDb;User Id=sa;
    Password=P@ssw0rd!;TrustServerCertificate=True;
    Min Pool Size=5;Max Pool Size=100;Connection Timeout=30;"
```

---

## 6.10 Database Versioning with EF Core Migrations

In enterprise projects, never modify the database manually. Use migrations for version-controlled schema changes.

```text
DATABASE VERSIONING STRATEGY:
┌────────────────────────────────────────────────────────────────┐
│  git commit: "Add Loans table"                                  │
│  → Creates migration: 20240601_AddLoansTable                    │
│  → Migration is committed to Git                                │
│  → CI/CD pipeline runs: dotnet ef database update              │
│  → Schema changes applied to QA, then Production               │
└────────────────────────────────────────────────────────────────┘
```

```powershell
# Create a new migration after changing your entity
dotnet ef migrations add AddLoansTable --project BankingApi.Infrastructure --startup-project BankingApi.Web

# View the generated migration
# File: Migrations/20240601123456_AddLoansTable.cs

# Apply to database
dotnet ef database update --project BankingApi.Infrastructure --startup-project BankingApi.Web

# Roll back to a specific migration
dotnet ef database update PreviousMigrationName --project BankingApi.Infrastructure --startup-project BankingApi.Web

# Generate a SQL script (for DBA review before production deployment)
dotnet ef migrations script --idempotent --output banking_migration.sql
```

---

## 6.11 Database Security

```sql
-- Create dedicated application user (NEVER use SA in production!)
CREATE LOGIN BankingAppUser WITH PASSWORD = 'SecureP@ssword!2024';
CREATE USER BankingAppUser FOR LOGIN BankingAppUser;

-- Grant only necessary permissions (Principle of Least Privilege)
GRANT SELECT, INSERT, UPDATE ON SCHEMA::dbo TO BankingAppUser;
DENY  DELETE                  ON SCHEMA::dbo TO BankingAppUser;  -- No deletes!

-- Grant EXECUTE on stored procedures
GRANT EXECUTE ON sp_GetAccountStatement TO BankingAppUser;
GRANT EXECUTE ON sp_ProcessDailyInterest TO BankingAppUser;

-- Transparent Data Encryption (TDE) – Encrypts data at rest
-- Enterprise standard for banking
USE master;
CREATE MASTER KEY ENCRYPTION BY PASSWORD = 'StrongMasterKeyPassword!2024';
CREATE CERTIFICATE BankingCert WITH SUBJECT = 'Banking Database Certificate';
USE BankingDb;
CREATE DATABASE ENCRYPTION KEY WITH ALGORITHM = AES_256
    ENCRYPTION BY SERVER CERTIFICATE BankingCert;
ALTER DATABASE BankingDb SET ENCRYPTION ON;
```

---

## 6.12 Interview Questions (Phase 6)

**Beginner:**
1. What is the difference between a clustered and non-clustered index?
2. What are the ACID properties of a database transaction?
3. What is a foreign key constraint and why is it important?

**Intermediate:**
1. Explain SQL Server isolation levels. Which would you use for a banking application and why?
2. What is a covering index? How does it eliminate a "key lookup" operation?
3. What is a deadlock and how do you prevent it?

**Senior/Architect:**
1. You notice a query that runs in 10ms in development but takes 30 seconds in production with 100 million rows. Walk me through your investigation process.
2. Explain Read Committed Snapshot Isolation (RCSI). How does the row version store work internally?
3. Design the indexing strategy for a Transactions table that receives 1 million inserts per day and must support: get by account (last 30 days), get by date range, get by reference number.

---

> Phase 6 Complete. Continue to Phase 7.
