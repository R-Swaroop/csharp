# Phase 5: Monolithic Banking API — Q&A Practice

> **Focus:** N-Layer architecture, Controller→Service→Repository, DTOs, validation, error handling, AutoMapper.

---

## Q1: Why Layers?

**Question:** A junior developer puts database queries directly in the controller. What's wrong?

```csharp
[HttpGet("{id}")]
public async Task<IActionResult> GetCustomer(int id)
{
    var customer = await _context.Customers
        .Include(c => c.Accounts)
        .FirstOrDefaultAsync(c => c.Id == id); // ❌ DB query in controller!

    return Ok(customer); // ❌ Returns entity directly!
}
```

**Answer:**
Two major violations:

```text
PROBLEMS:
┌──────────────────────────────────────────────────────┐
│ 1. CONTROLLER has DB access (should only handle HTTP)│
│    → Can't unit test without database                │
│    → Business logic scattered everywhere             │
│    → Changing DB requires changing controllers       │
│                                                      │
│ 2. ENTITY exposed directly to client                 │
│    → Exposes internal DB schema                      │
│    → Circular references cause serialization crash   │
│    → Changes to DB schema break API contract         │
│    → Password/sensitive fields might be exposed!     │
└──────────────────────────────────────────────────────┘
```

```csharp
// ✅ Correct layered approach:

// Controller (only handles HTTP)
[HttpGet("{id}")]
public async Task<ActionResult<CustomerDto>> GetCustomer(int id)
{
    var customer = await _customerService.GetByIdAsync(id);
    if (customer == null) return NotFound();
    return customer;  // Returns DTO, not entity
}

// Service (business logic)
public async Task<CustomerDto?> GetByIdAsync(int id)
{
    var entity = await _customerRepository.GetByIdAsync(id);
    if (entity == null) return null;
    return _mapper.Map<CustomerDto>(entity);
}

// Repository (data access only)
public async Task<Customer?> GetByIdAsync(int id)
{
    return await _context.Customers
        .Include(c => c.Accounts)
        .FirstOrDefaultAsync(c => c.Id == id);
}
```

```text
N-LAYER ARCHITECTURE:
┌─────────────────────────────────────┐
│ Controller (Presentation Layer)     │
│  → Receives HTTP request           │
│  → Validates input (model binding) │
│  → Calls Service                    │
│  → Returns HTTP response            │
│                ↓                    │
│ Service (Business Logic Layer)      │
│  → Contains ALL business rules     │
│  → Orchestrates repositories       │
│  → Maps Entity ↔ DTO               │
│  → No DB knowledge                 │
│                ↓                    │
│ Repository (Data Access Layer)      │
│  → ONLY knows about database       │
│  → No business logic               │
│  → Returns entities                 │
│                ↓                    │
│ Database (SQL Server / MongoDB)     │
└─────────────────────────────────────┘
```

---

## Q2: DTO vs Entity

**Question:** Why can't we just return the database entity directly?

**Answer:**

```csharp
// ❌ Entity — maps to database table
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string PasswordHash { get; set; }     // EXPOSED! 💥
    public string SocialSecurityNumber { get; set; } // EXPOSED! 💥
    public virtual ICollection<Account> Accounts { get; set; } // Circular ref!
    public virtual ICollection<AuditLog> AuditLogs { get; set; } // Huge data!
}

// ✅ DTO — only what the client needs
public class CustomerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AccountCount { get; set; } // Computed, not raw navigation
}
```

```text
ENTITY vs DTO:
┌──────────────────────┬──────────────────────────────┐
│ Entity               │ DTO                          │
├──────────────────────┼──────────────────────────────┤
│ Maps to DB table     │ Maps to API response         │
│ Has ALL columns      │ Has ONLY needed fields       │
│ Has navigation props │ No navigation properties     │
│ Has EF Core tracking │ Plain C# object              │
│ Internal to app      │ External API contract        │
│ May have secrets     │ Never has secrets             │
│                      │                              │
│ Lives in: Data layer │ Lives in: Contracts/DTOs     │
└──────────────────────┴──────────────────────────────┘

DTO TYPES:
  CreateCustomerRequest → POST body
  UpdateCustomerRequest → PUT/PATCH body
  CustomerResponse      → GET response
  CustomerListItem      → GET list response (lighter)
```

---

## Q3: AutoMapper

**Question:** What does this code do?

```csharp
// MappingProfile.cs
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Customer, CustomerDto>()
            .ForMember(dest => dest.AccountCount,
                       opt => opt.MapFrom(src => src.Accounts.Count));

        CreateMap<CreateCustomerRequest, Customer>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));
    }
}

// Program.cs
builder.Services.AddAutoMapper(typeof(Program));
```

**Answer:**

```text
AUTOMAPPER FLOW:
┌──────────────────────────────────────────────────────┐
│ Customer (Entity) → CustomerDto (Response)           │
│   Id: 1              Id: 1                           │
│   Name: "John"       Name: "John"                    │
│   Accounts: [3 items] AccountCount: 3  ← Computed!  │
│   PasswordHash: xxx  (NOT mapped — no matching prop) │
│                                                      │
│ CreateCustomerRequest → Customer (Entity)            │
│   Name: "John"          Name: "John"                 │
│   Email: "j@mail.com"   Email: "j@mail.com"          │
│                         Id: 0  ← Ignored!           │
│                         CreatedAt: DateTime.UtcNow   │
│                                    ← Auto-set!       │
└──────────────────────────────────────────────────────┘

WHY AUTOMAPPER:
  Without: 20 lines of manual c.Name = dto.Name...
  With:    1 line: _mapper.Map<CustomerDto>(customer)
```

---

## Q4: FluentValidation vs DataAnnotations

**Question:** When should you use FluentValidation instead of `[Required]`, `[StringLength]`, etc.?

**Answer:**

```csharp
// DataAnnotations — simple validation
public class TransferRequest
{
    [Required]
    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }
}

// FluentValidation — complex business rules
public class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator(IAccountRepository accountRepo)
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be positive")
            .LessThanOrEqualTo(1000000).WithMessage("Exceeds max transfer limit");

        RuleFor(x => x.FromAccountId)
            .MustAsync(async (id, ct) => await accountRepo.ExistsAsync(id))
            .WithMessage("Source account doesn't exist");

        RuleFor(x => x)
            .Must(x => x.FromAccountId != x.ToAccountId)
            .WithMessage("Cannot transfer to same account");
    }
}
```

```text
WHEN TO USE WHICH:
┌───────────────────────┬──────────────────────────────┐
│ DataAnnotations       │ FluentValidation             │
├───────────────────────┼──────────────────────────────┤
│ Simple checks         │ Complex business rules       │
│ Required, Range, etc. │ Cross-field validation       │
│ No dependencies       │ Can inject services (DB!)    │
│ On the model itself   │ Separate class (SRP!)        │
│ Built-in to .NET      │ NuGet package                │
│                       │ Async validation             │
│                       │ Conditional rules            │
│                       │ Custom error messages        │
├───────────────────────┴──────────────────────────────┤
│ Enterprise APIs: Use FluentValidation for             │
│ business rules, DataAnnotations for simple checks.   │
└──────────────────────────────────────────────────────┘
```

---

## Q5: Global Exception Handling

**Question:** What happens when an unhandled exception occurs in a controller? How should you handle it?

**Answer:**

```csharp
// ❌ Without global handling:
// Client sees: 500 Internal Server Error + raw exception details
// Stack trace, connection strings, internal class names EXPOSED!

// ✅ With global exception middleware:
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning(ex, "Not found: {Message}", ex.Message);
            await WriteErrorResponse(context, 404, ex.Message);
        }
        catch (BusinessRuleException ex)
        {
            _logger.LogWarning(ex, "Business rule violation: {Message}", ex.Message);
            await WriteErrorResponse(context, 422, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await WriteErrorResponse(context, 500,
                "An unexpected error occurred. Please try again.");
        }
    }

    private static async Task WriteErrorResponse(
        HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = statusCode,
            error = message,
            traceId = Activity.Current?.Id ?? context.TraceIdentifier
        });
    }
}
```

```text
EXCEPTION HIERARCHY IN BANKING API:
┌──────────────────────────────────────────────────────┐
│ Custom Exception Classes:                            │
│                                                      │
│ Exception (base)                                     │
│   └─ AppException (base for our exceptions)          │
│       ├─ NotFoundException (404)                      │
│       │    "Account ACC001 not found"                │
│       ├─ BusinessRuleException (422)                 │
│       │    "Insufficient funds for transfer"         │
│       ├─ ValidationException (400)                   │
│       │    "Amount must be positive"                 │
│       ├─ UnauthorizedException (401)                 │
│       │    "Invalid credentials"                     │
│       └─ ForbiddenException (403)                    │
│            "You don't have permission"               │
│                                                      │
│ Controller NEVER catches exceptions.                 │
│ Service THROWS specific exceptions.                  │
│ Middleware CATCHES and maps to HTTP status codes.     │
└──────────────────────────────────────────────────────┘
```

---

## Q6: Repository Pattern

**Question:** Why use a Repository pattern when EF Core already abstracts the database?

**Answer:**

```text
WITHOUT REPOSITORY:
┌──────────┐     ┌──────────┐     ┌──────────┐
│Controller│ ──→ │ Service  │ ──→ │ DbContext│
│          │     │          │     │(EF Core) │
└──────────┘     └──────────┘     └──────────┘
                       ↑
              Tightly coupled to EF Core!
              Can't unit test without DB!
              Can't switch to Dapper!

WITH REPOSITORY:
┌──────────┐     ┌──────────┐     ┌────────────────┐     ┌──────────┐
│Controller│ ──→ │ Service  │ ──→ │ IRepository    │ ──→ │ DbContext│
│          │     │          │     │ (Interface)    │     │          │
└──────────┘     └──────────┘     └────────────────┘     └──────────┘
                       ↑                   ↑
              Depends on interface!   Can mock for testing!
              Can swap implementation! Can switch to Dapper!
```

```csharp
// Interface
public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id);
    Task<IEnumerable<Customer>> GetAllAsync();
    Task AddAsync(Customer customer);
    Task UpdateAsync(Customer customer);
    Task DeleteAsync(int id);
}

// EF Core implementation
public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _context;

    public CustomerRepository(AppDbContext context) { _context = context; }

    public async Task<Customer?> GetByIdAsync(int id)
        => await _context.Customers.FindAsync(id);

    // ... other implementations
}

// Registration
services.AddScoped<ICustomerRepository, CustomerRepository>();
```

---

## Q7: Pagination

**Question:** Your API returns 50,000 customers in a single `GET /api/customers` call. What's wrong?

**Answer:**

```csharp
// ❌ BAD — returns ALL records
[HttpGet]
public async Task<IActionResult> GetAll()
{
    var customers = await _service.GetAllAsync(); // 50,000 records!
    return Ok(customers); // Huge JSON, slow, memory spike
}

// ✅ GOOD — paginated
[HttpGet]
public async Task<ActionResult<PagedResult<CustomerDto>>> GetAll(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    var result = await _service.GetPagedAsync(page, pageSize);
    return Ok(result);
}

public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;
}

// Service implementation
public async Task<PagedResult<CustomerDto>> GetPagedAsync(int page, int pageSize)
{
    var query = _context.Customers.AsQueryable();
    var totalCount = await query.CountAsync();
    var items = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(c => new CustomerDto { Id = c.Id, Name = c.Name })
        .ToListAsync();

    return new PagedResult<CustomerDto>
    {
        Items = items,
        TotalCount = totalCount,
        Page = page,
        PageSize = pageSize
    };
}
```

```text
PAGINATION RESPONSE:
GET /api/customers?page=2&pageSize=20

{
    "items": [ ... 20 customers ... ],
    "totalCount": 50000,
    "page": 2,
    "pageSize": 20,
    "totalPages": 2500,
    "hasNext": true,
    "hasPrevious": true
}
```

---

## Q8: Soft Delete vs Hard Delete

**Question:** Your banking API deletes customer records with `DELETE FROM Customers WHERE Id = 5`. Why is this dangerous in banking?

**Answer:**

```text
HARD DELETE vs SOFT DELETE:
┌──────────────────────────────────────────────────────┐
│ HARD DELETE:                                         │
│   DELETE FROM Customers WHERE Id = 5                 │
│   ❌ Data is GONE forever                            │
│   ❌ Breaks audit trail                              │
│   ❌ Violates banking regulations (data retention)   │
│   ❌ Can't undo                                      │
│                                                      │
│ SOFT DELETE:                                         │
│   UPDATE Customers SET IsDeleted = 1,                │
│     DeletedAt = GETUTCDATE() WHERE Id = 5            │
│   ✅ Data preserved for audit/compliance             │
│   ✅ Can be "undeleted"                              │
│   ✅ Regulatory compliance                           │
│   ✅ Query filter hides from normal queries          │
└──────────────────────────────────────────────────────┘
```

```csharp
// Entity with soft delete
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}

// EF Core global query filter (auto-excludes deleted)
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Customer>()
        .HasQueryFilter(c => !c.IsDeleted);
}

// Service
public async Task DeleteAsync(int id)
{
    var customer = await _repository.GetByIdAsync(id);
    customer.IsDeleted = true;
    customer.DeletedAt = DateTime.UtcNow;
    await _repository.UpdateAsync(customer);
}

// To include deleted (admin only):
var allCustomers = await _context.Customers
    .IgnoreQueryFilters()
    .ToListAsync();
```

---

## Q9: Service Layer Business Rules

**Question:** Where should this business logic live?

```
"If a customer tries to withdraw more than their balance,
 AND they don't have overdraft protection,
 reject the transaction."
```

**Answer:**
In the **Service Layer** — NEVER in the controller or repository.

```csharp
// ✅ Service contains ALL business logic
public class TransactionService : ITransactionService
{
    private readonly IAccountRepository _accountRepo;
    private readonly ITransactionRepository _transactionRepo;

    public async Task<TransactionResult> WithdrawAsync(int accountId, decimal amount)
    {
        var account = await _accountRepo.GetByIdAsync(accountId)
            ?? throw new NotFoundException($"Account {accountId} not found");

        // Business Rule 1: Check balance
        if (amount > account.Balance && !account.HasOverdraftProtection)
            throw new BusinessRuleException("Insufficient funds");

        // Business Rule 2: Daily limit
        var todayTotal = await _transactionRepo.GetDailyTotalAsync(accountId);
        if (todayTotal + amount > 50000)
            throw new BusinessRuleException("Daily withdrawal limit exceeded");

        // Execute
        account.Balance -= amount;
        var transaction = new Transaction
        {
            AccountId = accountId,
            Amount = -amount,
            Type = TransactionType.Withdrawal,
            CreatedAt = DateTime.UtcNow
        };

        await _transactionRepo.AddAsync(transaction);
        await _accountRepo.UpdateAsync(account);

        return new TransactionResult { Success = true, NewBalance = account.Balance };
    }
}
```

```text
LAYER RESPONSIBILITIES:
┌──────────────┬──────────────────────────────────────┐
│ Controller   │ ❌ No business logic                  │
│              │ ✅ HTTP concerns only                 │
│              │ ✅ Input validation (model binding)   │
│              │ ✅ Status code selection              │
├──────────────┼──────────────────────────────────────┤
│ Service      │ ✅ ALL business rules                 │
│              │ ✅ Orchestration of repositories      │
│              │ ✅ Entity ↔ DTO mapping               │
│              │ ❌ No HTTP knowledge                  │
│              │ ❌ No DbContext direct access         │
├──────────────┼──────────────────────────────────────┤
│ Repository   │ ✅ Database queries only              │
│              │ ❌ No business logic                  │
│              │ ❌ No HTTP knowledge                  │
│              │ ❌ No DTO mapping                     │
└──────────────┴──────────────────────────────────────┘
```

---

## Q10: Unit of Work Pattern

**Question:** You need to create a customer AND their default account in one transaction. If account creation fails, the customer should also be rolled back. How?

**Answer:**

```csharp
// ❌ Without Unit of Work — partial failure possible!
public async Task CreateCustomerWithAccountAsync(CreateCustomerRequest request)
{
    var customer = _mapper.Map<Customer>(request);
    await _customerRepo.AddAsync(customer);  // Saves to DB ✅
    await _customerRepo.SaveChangesAsync();

    var account = new Account { CustomerId = customer.Id, Balance = 0 };
    await _accountRepo.AddAsync(account);    // Fails! 💥
    await _accountRepo.SaveChangesAsync();
    // Customer exists but has no account! Data inconsistency!
}

// ✅ With Unit of Work — atomic operation
public async Task CreateCustomerWithAccountAsync(CreateCustomerRequest request)
{
    var customer = _mapper.Map<Customer>(request);
    await _customerRepo.AddAsync(customer);  // Not saved yet

    var account = new Account { CustomerId = customer.Id, Balance = 0 };
    await _accountRepo.AddAsync(account);    // Not saved yet

    await _unitOfWork.SaveChangesAsync();    // ALL or NOTHING!
}
```

```text
UNIT OF WORK:
┌──────────────────────────────────────────────────────┐
│ EF Core's DbContext IS a Unit of Work!               │
│                                                      │
│ _context.Customers.Add(customer);  // Tracked        │
│ _context.Accounts.Add(account);    // Tracked        │
│ await _context.SaveChangesAsync(); // ONE transaction │
│                                                      │
│ If SaveChanges fails → BOTH are rolled back          │
│ This is atomic — all-or-nothing                      │
│                                                      │
│ ⚠️ Don't call SaveChanges in each repository!       │
│    Call it ONCE at the service level.                │
└──────────────────────────────────────────────────────┘
```

---

## Q11: API Response Envelope

**Question:** Should you wrap all API responses in a standard envelope?

**Answer:**

```csharp
// Standard response wrapper
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public string TraceId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

// Success response:
{
    "success": true,
    "data": {
        "id": 1,
        "name": "John",
        "balance": 50000
    },
    "error": null,
    "traceId": "abc-123",
    "timestamp": "2024-01-15T10:30:00Z"
}

// Error response:
{
    "success": false,
    "data": null,
    "error": "Insufficient funds for transfer",
    "traceId": "def-456",
    "timestamp": "2024-01-15T10:30:05Z"
}
```

```text
ENVELOPE PATTERN:
┌──────────────────────────────────────────────────────┐
│ PROS:                                                │
│ ✅ Consistent format for ALL endpoints               │
│ ✅ Frontend team knows exact structure               │
│ ✅ TraceId for debugging across services             │
│ ✅ Timestamp for logging/audit                       │
│                                                      │
│ CONS:                                                │
│ ❌ Extra nesting in responses                        │
│ ❌ Some REST purists prefer raw + HTTP status codes  │
│                                                      │
│ Banking APIs: Usually USE envelopes for consistency  │
└──────────────────────────────────────────────────────┘
```

---

## Q12: Async All the Way

**Question:** What's the performance impact of this code?

```csharp
// Controller
[HttpGet]
public IActionResult GetCustomers()
{
    var customers = _service.GetAllAsync().Result; // ❌ .Result
    return Ok(customers);
}

// Service
public async Task<List<CustomerDto>> GetAllAsync()
{
    var entities = await _repository.GetAllAsync();
    return entities.Select(e => _mapper.Map<CustomerDto>(e)).ToList();
}
```

**Answer:**

```text
THREAD POOL STARVATION:
┌──────────────────────────────────────────────────────┐
│ .Result BLOCKS the calling thread                    │
│                                                      │
│ Thread Pool (limited threads):                       │
│ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐                 │
│ │ T1   │ │ T2   │ │ T3   │ │ T4   │                 │
│ │BLOCKED│ │BLOCKED│ │BLOCKED│ │BLOCKED│               │
│ │waiting│ │waiting│ │waiting│ │waiting│               │
│ └──────┘ └──────┘ └──────┘ └──────┘                 │
│                                                      │
│ NEW REQUESTS: No threads available! → 503 errors!    │
│                                                      │
│ With async/await:                                    │
│ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐                 │
│ │ T1   │ │ T2   │ │ T3   │ │ T4   │                 │
│ │FREE  │ │FREE  │ │FREE  │ │handling│               │
│ │(await)│ │(await)│ │(await)│ │request │               │
│ └──────┘ └──────┘ └──────┘ └──────┘                 │
│                                                      │
│ Threads released during I/O wait → handles MORE reqs!│
└──────────────────────────────────────────────────────┘

RULE: async all the way — Controller → Service → Repository
      NEVER use .Result or .Wait()
```
