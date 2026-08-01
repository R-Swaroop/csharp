# Phase 11: Clean Architecture — Q&A Practice

> **Focus:** Clean Architecture layers, Domain entities, Use cases, Dependency Rule, Solution Structure.

---

## Q1: The Dependency Rule

**Question:** What is the fundamental rule of Clean Architecture, and how does it prevent code rot?

**Answer:**

```text
CLEAN ARCHITECTURE CONCENTRIC CIRCLES:
┌─────────────────────────────────────────────────────────┐
│  Presentation / Web API (Controllers, Swagger)          │
│  ┌───────────────────────────────────────────────────┐  │
│  │  Infrastructure (EF Core, SqlServer, Serilog)      │  │
│  │  ┌─────────────────────────────────────────────┐  │  │
│  │  │  Application / Use Cases (MediatR, DTOs)     │  │  │
│  │  │  ┌───────────────────────────────────────┐  │  │  │
│  │  │  │  Domain (Entities, Value Objects)     │  │  │  │
│  │  │  └───────────────────────────────────────┘  │  │  │
│  │  └─────────────────────────────────────────────┘  │  │
│  └───────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘

THE DEPENDENCY RULE:
Dependencies can ONLY point INWARD!

Inner circles know NOTHING about outer circles.
• Domain has ZERO dependencies (no EF Core, no ASP.NET, no packages).
• Application depends ONLY on Domain.
• Infrastructure depends on Application and Domain.
• Presentation depends on Application and Domain.
```

**Why it prevents code rot:** You can replace EF Core with Dapper or SQL Server with MongoDB without touching a single line of business logic in `Domain` or `Application`.

---

## Q2: Project Dependencies Setup

**Question:** In a .NET solution organized by Clean Architecture, which `.csproj` references which?

**Answer:**

```text
SOLUTION STRUCTURE (.csproj references):

┌───────────────────────┐
│ Banking.Domain        │ ← References NOTHING! Pure C#.
└───────────────────────┘
            ▲
            │
┌───────────────────────┐
│ Banking.Application   │ ← References Banking.Domain
└───────────────────────┘
       ▲         ▲
       │         │
┌──────┴─────────┴──────┐     ┌───────────────────────┐
│ Banking.Infrastructure│ ──→ │ Banking.Application   │
└───────────────────────┘     └───────────────────────┘
       ▲                              ▲
       │                              │
┌──────┴──────────────────────────────┴───────────────┐
│ Banking.Api (Web API)                               │ ← References Application
└─────────────────────────────────────────────────────┘   & Infrastructure
```

```xml
<!-- Banking.Application.csproj -->
<ItemGroup>
  <ProjectReference Include="..\Banking.Domain\Banking.Domain.csproj" />
</ItemGroup>
```

---

## Q3: Domain Entities vs Infrastructure Models

**Question:** Can a Domain entity contain EF Core attributes like `[Table("Customers")]` or `[Key]`?

**Answer:**
**NO!** That violates the Dependency Rule by coupling the Domain to EF Core.

```csharp
// ❌ BAD — Domain coupled to EF Core
namespace Banking.Domain.Entities;
using System.ComponentModel.DataAnnotations.Schema; // ❌ EF Core dependency!

[Table("tbl_Customers")]
public class Customer
{
    [Key]
    public int CustomerId { get; set; }
}

// ✅ GOOD — Domain is pure C#
namespace Banking.Domain.Entities;

public class Customer
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }

    public void Deposit(decimal amount)
    {
        if (amount <= 0) throw new DomainException("Amount must be positive");
        Balance += amount;
    }
}
```

Database mappings belong in **Infrastructure** using `IEntityTypeConfiguration<T>` fluent API:
```csharp
// Banking.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("tbl_Customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Balance).HasPrecision(18, 2);
    }
}
```

---

## Q4: Value Objects vs Entities

**Question:** What is the difference between an Entity and a Value Object in DDD / Clean Architecture?

**Answer:**

```text
ENTITY vs VALUE OBJECT:
┌──────────────────────┬──────────────────────────────┐
│ Entity               │ Value Object                 │
├──────────────────────┼──────────────────────────────┤
│ Defined by Identity  │ Defined by Value/Attributes  │
│ Has an Id (GUID/int) │ No Id property               │
│ Mutable              │ Immutable                    │
│ Two entities with    │ Two value objects with       │
│ same attributes are  │ same attributes are          │
│ NOT equal if Id      │ EQUAL                        │
│ differs              │                              │
│ Examples: Customer,  │ Examples: Money, Address,    │
│ Account, Transaction │ EmailAddress, Currency       │
└──────────────────────┴──────────────────────────────┘
```

```csharp
// Value Object in C# (using record or custom base class)
public record Money(decimal Amount, string Currency)
{
    public static Money Dollar(decimal amount) => new(amount, "USD");

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new DomainException("Currency mismatch");
        return new Money(Amount + other.Amount, Currency);
    }
}
```

---

## Q5: Interface Placement

**Question:** You need a repository `ICustomerRepository` and an email sender `IEmailSender`. In which project should these interfaces be defined, and where should their implementations live?

**Answer:**

```text
INTERFACE PLACEMENT IN CLEAN ARCHITECTURE:

┌─────────────────────────────────────────────────────────┐
│ Banking.Application (Interfaces Defined Here)           │
│   ├── Interfaces/                                       │
│   │   ├── ICustomerRepository.cs  ← Interface           │
│   │   ├── IEmailSender.cs         ← Interface           │
│   │   └── IUnitOfWork.cs          ← Interface           │
└─────────────────────────────────────────────────────────┘
                            │
              Implemented By (Inward Flow)
                            ↓
┌─────────────────────────────────────────────────────────┐
│ Banking.Infrastructure (Implementations Live Here)      │
│   ├── Persistence/                                      │
│   │   └── CustomerRepository.cs  ← Uses EF Core         │
│   └── Services/                                         │
│       └── SmtpEmailSender.cs     ← Uses System.Net.Mail │
└─────────────────────────────────────────────────────────┘
```

The Application layer defines the **interfaces it needs** to do its job. The Infrastructure layer implements them.

---

## Q6: Rich Domain Model vs Anemic Domain Model

**Question:** What is an Anemic Domain Model, and why is it considered an anti-pattern?

**Answer:**

```csharp
// ❌ Anemic Domain Model (Anti-Pattern) — Class is just a data container with getters/setters
public class Account
{
    public int Id { get; set; }
    public decimal Balance { get; set; }
    public bool IsActive { get; set; }
}

// Business logic gets leaked into Services:
public class AccountService
{
    public void Withdraw(Account account, decimal amount)
    {
        if (!account.IsActive) throw new Exception("Account inactive");
        if (account.Balance < amount) throw new Exception("Insufficient funds");
        account.Balance -= amount; // Direct state mutation outside entity!
    }
}
```

```csharp
// ✅ Rich Domain Model — Encapsulated state + behavior inside the entity
public class Account
{
    public int Id { get; private set; }
    public decimal Balance { get; private set; }
    public bool IsActive { get; private set; }

    public void Withdraw(decimal amount)
    {
        if (!IsActive)
            throw new DomainException("Account is inactive");
        if (Balance < amount)
            throw new DomainException("Insufficient funds");

        Balance -= amount;
    }
}
```
