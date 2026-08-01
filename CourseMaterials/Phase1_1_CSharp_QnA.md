# Phase 1.1: C# Language Mastery — Q&A Practice

> **Format:** Code-based "What's the output?" + explanation + diagram.
> **Focus:** C# concepts critical for .NET Core API development.

---

## Q1: Value Type vs Reference Type

**Question:** What's the output?

```csharp
int a = 10;
int b = a;
b = 20;
Console.WriteLine($"a = {a}, b = {b}");

int[] arr1 = { 1, 2, 3 };
int[] arr2 = arr1;
arr2[0] = 99;
Console.WriteLine($"arr1[0] = {arr1[0]}, arr2[0] = {arr2[0]}");
```

**Answer:**
```
a = 10, b = 20
arr1[0] = 99, arr2[0] = 99
```

```text
VALUE TYPE (int): Copy by value
┌─────────┐    ┌─────────┐
│ a = 10  │    │ b = 20  │  ← Independent copies
└─────────┘    └─────────┘

REFERENCE TYPE (int[]): Copy by reference
┌─────────┐    ┌─────────────────┐
│  arr1   │───→│  { 99, 2, 3 }   │←───┐
└─────────┘    └─────────────────┘    │
┌─────────┐                          │
│  arr2   │──────────────────────────┘
└─────────┘    Both point to SAME object on HEAP
```

**API Relevance:** When passing objects to service methods, modifying the object inside the method affects the original. Use DTOs (Data Transfer Objects) to prevent unintended mutations.

---

## Q2: Boxing and Unboxing

**Question:** What's the output, and why is this a performance problem?

```csharp
int number = 42;
object boxed = number;        // Line A
int unboxed = (int)boxed;     // Line B

Console.WriteLine(number == unboxed);
Console.WriteLine(ReferenceEquals(number, number));
```

**Answer:**
```
True
False
```

```text
BOXING (Value → Reference):
┌──────────────────────────────────────────────────┐
│ STACK                    HEAP                     │
│ ┌─────────┐             ┌──────────────────┐     │
│ │ number  │             │ BOXED OBJECT     │     │
│ │   42    │             │ ┌──────────────┐ │     │
│ └─────────┘             │ │ Type: Int32  │ │     │
│ ┌─────────┐             │ │ Value: 42    │ │     │
│ │ boxed   │────────────→│ └──────────────┘ │     │
│ └─────────┘             └──────────────────┘     │
│                                                   │
│ PERFORMANCE COST:                                 │
│ • Heap allocation (GC pressure)                   │
│ • Copy value to heap                              │
│ • Each box/unbox = ~20x slower than direct access │
└──────────────────────────────────────────────────┘
```

`ReferenceEquals` always returns `false` for value types because each call boxes them into **different** heap objects.

**API Relevance:** Avoid boxing in hot paths. Use generic collections (`List<int>`) instead of non-generic (`ArrayList`) which boxes every value type.

---

## Q3: String Immutability

**Question:** What's the output, and what's the memory impact?

```csharp
string s1 = "Hello";
string s2 = s1;
s1 += " World";

Console.WriteLine(s1);
Console.WriteLine(s2);
Console.WriteLine(ReferenceEquals(s1, s2));
```

**Answer:**
```
Hello World
Hello
False
```

```text
STRING IMMUTABILITY:
Step 1: s1 = "Hello"
┌────┐     ┌─────────┐
│ s1 │────→│ "Hello"  │
└────┘     └─────────┘
┌────┐         ↑
│ s2 │─────────┘
└────┘

Step 2: s1 += " World"  (creates NEW string)
┌────┐     ┌──────────────┐
│ s1 │────→│ "Hello World" │  ← NEW object
└────┘     └──────────────┘
┌────┐     ┌─────────┐
│ s2 │────→│ "Hello"  │  ← Still points to original
└────┘     └─────────┘
```

**API Relevance:** Building large JSON strings or log messages in loops? Use `StringBuilder`:
```csharp
// ❌ Bad — creates N string objects
string result = "";
for (int i = 0; i < 10000; i++)
    result += $"Item {i}, ";

// ✅ Good — single buffer
var sb = new StringBuilder();
for (int i = 0; i < 10000; i++)
    sb.Append($"Item {i}, ");
string result = sb.ToString();
```

---

## Q4: Delegates — Func, Action, Predicate

**Question:** What's the output?

```csharp
Func<int, int, int> multiply = (a, b) => a * b;
Action<string> log = msg => Console.WriteLine($"LOG: {msg}");
Predicate<int> isEven = n => n % 2 == 0;

Console.WriteLine(multiply(3, 4));
log("Server started");
Console.WriteLine(isEven(7));
```

**Answer:**
```
12
LOG: Server started
False
```

```text
DELEGATE TYPES:
┌──────────────────────────────────────────────────────┐
│ Func<T1, T2, TResult>                                │
│   → Takes parameters, RETURNS a value                │
│   → Last type parameter is always the return type    │
│   → Func<int, int, int> = (int, int) → int          │
│                                                      │
│ Action<T>                                            │
│   → Takes parameters, returns VOID (no return)       │
│   → Action<string> = (string) → void                │
│                                                      │
│ Predicate<T>                                         │
│   → Takes ONE parameter, returns BOOL                │
│   → Predicate<int> = (int) → bool                   │
│   → Same as Func<int, bool>                          │
└──────────────────────────────────────────────────────┘
```

**API Relevance:** Middleware, LINQ, service registrations all use delegates:
```csharp
app.Use(async (context, next) => { ... });  // Func<HttpContext, Func<Task>, Task>
services.AddScoped<IService>(sp => new Service(sp.GetRequiredService<IDb>())); // Func<IServiceProvider, T>
```

---

## Q5: Properties — The Setter Trap

**Question:** What's the output?

```csharp
class Person
{
    private int age;
    public int Age
    {
        get { return age; }
        set
        {
            if (value < 0)
                age = 0;
            else
                age = value;
        }
    }
}

Person p = new Person();
p.Age = -5;
Console.WriteLine(p.Age);
```

**Answer:**
```
0
```

The setter has validation — negative values are clamped to 0. This is why properties exist instead of public fields.

```text
PROPERTY TYPES IN C#:
┌──────────────────────────────────────────────────────┐
│ // Full property (with backing field)                │
│ private int _age;                                    │
│ public int Age { get { return _age; } set { ... } } │
│                                                      │
│ // Auto-property (compiler creates backing field)    │
│ public string Name { get; set; }                     │
│                                                      │
│ // Init-only (set only during construction)          │
│ public string Id { get; init; }                      │
│                                                      │
│ // Computed (no setter)                              │
│ public string FullName => $"{First} {Last}";         │
│                                                      │
│ // Required (C# 11) — must be set at creation       │
│ public required string Email { get; set; }           │
└──────────────────────────────────────────────────────┘
```

**API Relevance:** Model validation in DTOs:
```csharp
public class TransferRequest
{
    [Required]
    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }
}
```

---

## Q6: Async/Await — What's the Deadlock?

**Question:** This API endpoint hangs forever. Why?

```csharp
[HttpGet("account/{id}")]
public IActionResult GetAccount(int id)
{
    // ❌ .Result blocks the thread!
    var account = _service.GetAccountAsync(id).Result;
    return Ok(account);
}
```

**Answer:**

```text
SYNC-OVER-ASYNC & DEADLOCK / THREADPOOL STARVATION EXPLAINED:
┌────────────────────────────────────────────────────────────────────────┐
│ 🔴 Legacy ASP.NET Framework (SynchronizationContext Deadlock):          │
│ Step 1: Request arrives on Thread #7 (captured by SynchronizationContext)│
│ Step 2: .Result BLOCKS Thread #7 waiting for async Task                │
│ Step 3: Task finishes async DB operation, tries to resume on          │
│         SynchronizationContext (Thread #7)                             │
│ Step 4: Thread #7 is BLOCKED by .Result → DEADLOCK! 💀                 │
├────────────────────────────────────────────────────────────────────────┤
│ 🔴 ASP.NET Core (Thread Pool Starvation / Deadlock):                   │
│ • ASP.NET Core has NO SynchronizationContext.                           │
│ • Calling .Result blocks ThreadPool Thread #7 synchronously.            │
│ • High concurrency → all ThreadPool threads get blocked by .Result.     │
│ • Continuations wait for free ThreadPool threads → None free → DEADLOCK! │
└────────────────────────────────────────────────────────────────────────┘
```

```csharp
// ✅ Fix: Use async/await all the way (no sync-over-async blocking)
[HttpGet("account/{id}")]
public async Task<IActionResult> GetAccount(int id)
{
    var account = await _service.GetAccountAsync(id);
    return Ok(account);
}
```

**Rule: Never use `.Result` or `.Wait()` on async code ("sync-over-async"). Always `await`.**

---

## Q7: Nullable Reference Types

**Question:** What's the warning, and how do you fix it?

```csharp
#nullable enable

public class CustomerDto
{
    public string Name { get; set; }     // ⚠️ Warning!
    public string? Email { get; set; }   // No warning
}
```

**Answer:**
Warning: `Non-nullable property 'Name' must contain a non-null value when exiting constructor.`

```text
NULLABLE REFERENCE TYPES (C# 8+):
┌──────────────────────────────────────────────────────┐
│ string  Name  → MUST always have a value (not null)  │
│ string? Email → CAN be null (explicitly allowed)     │
│                                                      │
│ The compiler warns you about potential null issues    │
│ at compile time, preventing NullReferenceExceptions  │
│ at runtime.                                          │
└──────────────────────────────────────────────────────┘
```

```csharp
// Fix options:
public class CustomerDto
{
    // Option 1: Initialize with default
    public string Name { get; set; } = string.Empty;

    // Option 2: Use required (C# 11)
    public required string Name { get; set; }

    // Option 3: Constructor initialization
    public CustomerDto(string name) { Name = name; }

    public string? Email { get; set; }  // OK — explicitly nullable
}
```

---

## Q8: LINQ — Method vs Query Syntax

**Question:** What's the output?

```csharp
var numbers = new List<int> { 5, 3, 8, 1, 9, 2, 7 };

// Method syntax
var result1 = numbers.Where(n => n > 4).OrderBy(n => n).Select(n => n * 10);

// Query syntax
var result2 = from n in numbers
              where n > 4
              orderby n
              select n * 10;

Console.WriteLine(string.Join(", ", result1));
Console.WriteLine(result1.SequenceEqual(result2));
```

**Answer:**
```
50, 70, 80, 90
True
```

Both syntaxes produce identical results — **method syntax is preferred in enterprise code** because it's more flexible (supports all LINQ operators).

```text
LINQ EXECUTION:
numbers = { 5, 3, 8, 1, 9, 2, 7 }
                    │
    Where(n => n > 4)│→ { 5, 8, 9, 7 }
                    │
    OrderBy(n => n)  │→ { 5, 7, 8, 9 }
                    │
    Select(n => n*10)│→ { 50, 70, 80, 90 }

⚠️ IMPORTANT: LINQ is DEFERRED (lazy)!
   The query only executes when you iterate (foreach/ToList/etc.)
```

**API Relevance:** EF Core LINQ translates to SQL:
```csharp
// This C# LINQ → becomes SQL
var activeCustomers = await _context.Customers
    .Where(c => c.IsActive)
    .OrderBy(c => c.Name)
    .Select(c => new CustomerDto { Name = c.Name, Email = c.Email })
    .ToListAsync();  // ← Executes the SQL HERE

// SQL generated:
// SELECT Name, Email FROM Customers WHERE IsActive = 1 ORDER BY Name
```

---

## Q9: Generics

**Question:** Why does this fail to compile?

```csharp
public T CreateDefault<T>()
{
    return new T();  // ❌ Compile error!
}
```

**Answer:**
The compiler doesn't know if `T` has a parameterless constructor. You need a **generic constraint**:

```csharp
// ✅ Fix with constraint
public T CreateDefault<T>() where T : new()
{
    return new T();
}

// All generic constraints:
public void Process<T>(T item)
    where T : class          // T must be a reference type
    where T : struct         // T must be a value type
    where T : new()          // T must have parameterless constructor
    where T : IComparable    // T must implement interface
    where T : BaseClass      // T must derive from BaseClass
    where T : notnull        // T must not be nullable
```

```text
GENERIC CONSTRAINTS IN API CONTEXT:
┌────────────────────────────────────────────────────────┐
│ // Generic repository pattern                          │
│ public interface IRepository<T> where T : BaseEntity   │
│ {                                                      │
│     Task<T?> GetByIdAsync(int id);                     │
│     Task<IEnumerable<T>> GetAllAsync();                │
│     Task AddAsync(T entity);                           │
│     Task UpdateAsync(T entity);                        │
│     Task DeleteAsync(int id);                          │
│ }                                                      │
│                                                        │
│ // Usage:                                              │
│ IRepository<Customer> customerRepo;                    │
│ IRepository<Account> accountRepo;                      │
│ // Both share the same implementation logic!           │
└────────────────────────────────────────────────────────┘
```

---

## Q10: Exception Handling in APIs

**Question:** What's wrong with this code?

```csharp
[HttpGet("{id}")]
public IActionResult GetCustomer(int id)
{
    try
    {
        var customer = _service.GetById(id);
        return Ok(customer);
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}
```

**Answer:**
Three problems:

1. **Leaking exception details** — `ex.Message` might contain SQL connection strings, stack traces, or internal implementation details → security vulnerability!
2. **Catching `Exception`** — catches everything including `OutOfMemoryException`, `StackOverflowException` which should crash the app
3. **No logging** — errors silently disappear

```csharp
// ✅ Correct approach: Use global exception middleware
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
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
            _logger.LogWarning(ex, "Resource not found");
            context.Response.StatusCode = 404;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Validation failed");
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { errors = ex.Errors });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception"); // LOG it!
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "An internal error occurred"  // GENERIC message
            });
        }
    }
}
```

```text
EXCEPTION HANDLING ARCHITECTURE:
┌────────────────────────────────────────────────────────┐
│ Controller → Service → Repository                      │
│                                                        │
│ ❌ BAD: Try-catch in every controller action            │
│ ✅ GOOD: Global exception middleware catches everything │
│                                                        │
│ Layer          │ Throws                                 │
│ ───────────────┼─────────────────────────────────       │
│ Repository     │ DbException, SqlException              │
│ Service        │ NotFoundException, ValidationException │
│ Controller     │ Nothing — let middleware handle it     │
│ Middleware     │ Catches all, logs, returns safe error  │
└────────────────────────────────────────────────────────┘
```

---

## Q11: Records vs Classes

**Question:** What's the output?

```csharp
// Class
class CustomerClass
{
    public string Name { get; set; }
    public CustomerClass(string name) => Name = name;
}

// Record
record CustomerRecord(string Name);

var c1 = new CustomerClass("John");
var c2 = new CustomerClass("John");
Console.WriteLine(c1 == c2);   // ?

var r1 = new CustomerRecord("John");
var r2 = new CustomerRecord("John");
Console.WriteLine(r1 == r2);   // ?
```

**Answer:**
```
False
True
```

```text
CLASS vs RECORD:
┌──────────────────────────────────────────────────────┐
│ CLASS (reference equality):                          │
│   c1 == c2 → Are they the SAME object? NO → false   │
│   (Two different objects at different heap addresses) │
│                                                      │
│ RECORD (value equality):                             │
│   r1 == r2 → Do they have the SAME values? YES → true│
│   (Compiler generates Equals/GetHashCode for you)    │
│                                                      │
│ RECORDS also give you:                               │
│   • Immutability (init-only properties by default)   │
│   • with expressions: r1 with { Name = "Jane" }     │
│   • ToString(): CustomerRecord { Name = John }      │
│   • Deconstruction: var (name) = r1;                 │
└──────────────────────────────────────────────────────┘
```

**API Relevance:** Use records for DTOs — they're immutable and perfect for request/response models:
```csharp
public record CreateAccountRequest(string CustomerName, string AccountType);
public record AccountResponse(int Id, string CustomerName, decimal Balance);
```

---

## Q12: Collection Types

**Question:** Which collection should you use for each scenario?

| Scenario | Best Collection? |
|----------|-----------------|
| Store customers by ID for O(1) lookup | ? |
| Store unique transaction IDs, no duplicates | ? |
| First-in-first-out processing of requests | ? |
| Last-in-first-out undo operations | ? |
| Thread-safe addition from multiple API requests | ? |

**Answer:**

| Scenario | Collection | Why |
|----------|-----------|-----|
| O(1) lookup by ID | `Dictionary<int, Customer>` | Hash-based key lookup |
| Unique transaction IDs | `HashSet<string>` | Automatically prevents duplicates |
| FIFO processing | `Queue<Request>` | Dequeue in order received |
| LIFO undo | `Stack<Operation>` | Last operation undone first |
| Thread-safe from multiple requests | `ConcurrentDictionary<K,V>` | Lock-free thread safety |

```text
COLLECTION PERFORMANCE:
┌──────────────────────┬────────┬────────┬─────────┐
│ Operation            │ List   │ Dict   │ HashSet │
├──────────────────────┼────────┼────────┼─────────┤
│ Add                  │ O(1)*  │ O(1)   │ O(1)    │
│ Search by value      │ O(n)   │ O(1)   │ O(1)    │
│ Search by index      │ O(1)   │ N/A    │ N/A     │
│ Remove               │ O(n)   │ O(1)   │ O(1)    │
│ Contains             │ O(n)   │ O(1)   │ O(1)    │
└──────────────────────┴────────┴────────┴─────────┘
* Amortized — occasionally O(n) when resizing
```

---

## Q13: Pattern Matching (C# 8-12)

**Question:** Rewrite this using modern pattern matching:

```csharp
// ❌ Old approach
public decimal CalculateFee(object transaction)
{
    if (transaction is Withdrawal)
    {
        var w = (Withdrawal)transaction;
        if (w.Amount > 10000) return 50;
        return 20;
    }
    else if (transaction is Transfer)
    {
        var t = (Transfer)transaction;
        if (t.IsInternational) return 100;
        return 30;
    }
    return 0;
}
```

**Answer:**
```csharp
// ✅ Modern pattern matching (C# 11+)
public decimal CalculateFee(object transaction) => transaction switch
{
    Withdrawal w when w.Amount > 10000 => 50m,
    Withdrawal => 20m,
    Transfer { IsInternational: true } => 100m,
    Transfer => 30m,
    _ => 0m  // discard pattern (default)
};
```

```text
PATTERN MATCHING TYPES:
┌─────────────────────────────────────────────────────┐
│ Type pattern:     obj is string s                   │
│ Property pattern: obj is { Length: > 0 }            │
│ Positional:       point is (0, 0)                   │
│ Relational:       n is > 0 and < 100                │
│ Logical:          n is > 0 and < 100 or 999         │
│ List pattern:     arr is [1, 2, ..]  (C# 11)       │
│ Discard:          _ => default case                 │
└─────────────────────────────────────────────────────┘
```

---

## Q14: Async/Await — Task vs ValueTask

**Question:** When should you use `ValueTask<T>` instead of `Task<T>`?

**Answer:**

```csharp
// Task<T> — allocates on the heap EVERY time
public async Task<Account> GetAccountAsync(int id)
{
    return await _context.Accounts.FindAsync(id);
}

// ValueTask<T> — avoids allocation if result is already available
public ValueTask<Account?> GetCachedAccountAsync(int id)
{
    if (_cache.TryGetValue(id, out Account? cached))
        return new ValueTask<Account?>(cached); // NO heap allocation!

    return new ValueTask<Account?>(LoadFromDatabaseAsync(id));
}
```

```text
Task<T> vs ValueTask<T>:
┌──────────────────────┬──────────────────────────────┐
│ Task<T>              │ ValueTask<T>                  │
├──────────────────────┼──────────────────────────────┤
│ Always heap allocated│ Stack allocated (if sync)     │
│ Can be awaited       │ Can be awaited once ONLY     │
│ multiple times       │                              │
│ Safe to store        │ ❌ Don't store or re-await   │
│ Standard choice      │ Use for hot paths with cache │
└──────────────────────┴──────────────────────────────┘

Rule: Use Task<T> by default. Use ValueTask<T> only when
profiling shows allocation pressure in high-frequency methods.
```

---

## Q15: Interface vs Abstract Class

**Question:** When do you use each in a .NET Core API?

**Answer:**

```csharp
// INTERFACE — defines a contract (what to do)
public interface IPaymentProcessor
{
    Task<PaymentResult> ProcessAsync(PaymentRequest request);
    Task<PaymentResult> RefundAsync(string transactionId);
}

// ABSTRACT CLASS — provides shared base implementation (how to do it)
public abstract class BasePaymentProcessor : IPaymentProcessor
{
    protected readonly ILogger _logger;

    protected BasePaymentProcessor(ILogger logger)
    {
        _logger = logger;
    }

    public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
    {
        _logger.LogInformation("Processing payment...");
        ValidateRequest(request); // Shared logic
        return await ExecutePaymentAsync(request); // Override in derived
    }

    protected abstract Task<PaymentResult> ExecutePaymentAsync(PaymentRequest request);
    public abstract Task<PaymentResult> RefundAsync(string transactionId);

    private void ValidateRequest(PaymentRequest request)
    {
        if (request.Amount <= 0) throw new ValidationException("Amount must be positive");
    }
}
```

```text
INTERFACE vs ABSTRACT CLASS:
┌─────────────────────┬──────────────────────────────────┐
│ Interface           │ Abstract Class                    │
├─────────────────────┼──────────────────────────────────┤
│ Contract only       │ Contract + shared implementation  │
│ Multiple inheritance│ Single inheritance only           │
│ No constructors     │ Has constructors                  │
│ No state (fields)   │ Can have state                    │
│ DI registration     │ Base class for related types      │
│                     │                                   │
│ Use for:            │ Use for:                          │
│ Service contracts   │ Shared behavior across            │
│ Repository pattern  │ related implementations           │
│ Strategy pattern    │ Template method pattern            │
└─────────────────────┴──────────────────────────────────┘

In .NET Core API: Register INTERFACES in DI container.
services.AddScoped<IPaymentProcessor, StripePaymentProcessor>();
```

---

## Q16: The `using` Statement and IDisposable

**Question:** What's the memory leak in this code?

```csharp
[HttpPost("upload")]
public IActionResult Upload(IFormFile file)
{
    var stream = file.OpenReadStream();
    var reader = new StreamReader(stream);
    var content = reader.ReadToEnd();
    // Process content...
    return Ok("Processed");
    // ❌ stream and reader never disposed!
}
```

**Answer:**
```csharp
// ✅ Fix with using statements
[HttpPost("upload")]
public IActionResult Upload(IFormFile file)
{
    using var stream = file.OpenReadStream();    // Disposed at end of scope
    using var reader = new StreamReader(stream); // Disposed at end of scope
    var content = reader.ReadToEnd();
    return Ok("Processed");
}
// Both stream and reader are automatically disposed here
```

```text
IDisposable PATTERN:
┌──────────────────────────────────────────────────────┐
│ Resources that need disposal in .NET Core API:       │
│                                                      │
│ • DbContext (EF Core)        → Use DI (auto-disposed)│
│ • HttpClient                 → Use IHttpClientFactory │
│ • File streams               → Use "using"           │
│ • Database connections       → Use "using"           │
│ • SqlCommand                 → Use "using"           │
│                                                      │
│ // Old syntax (C# 7 and earlier):                    │
│ using (var stream = file.OpenReadStream())            │
│ {                                                    │
│     // ...                                           │
│ }  // Disposed here                                  │
│                                                      │
│ // New syntax (C# 8+):                               │
│ using var stream = file.OpenReadStream();             │
│ // ... disposed when variable goes out of scope      │
└──────────────────────────────────────────────────────┘
```

---

## Q17: Tuple and Deconstruction

**Question:** What's the output?

```csharp
(string Name, int Age) GetCustomerInfo()
{
    return ("Swaroop", 25);
}

var (name, age) = GetCustomerInfo();
Console.WriteLine($"{name} is {age}");

var info = GetCustomerInfo();
Console.WriteLine($"{info.Name} is {info.Age}");
```

**Answer:**
```
Swaroop is 25
Swaroop is 25
```

**API Relevance:** Return multiple values from service methods without creating a class:
```csharp
public async Task<(bool Success, string ErrorMessage)> ValidateTransfer(TransferRequest request)
{
    if (request.Amount > 100000)
        return (false, "Amount exceeds daily limit");
    return (true, string.Empty);
}
```

---

## Q18: Extension Methods

**Question:** What does this do, and why is it useful?

```csharp
public static class StringExtensions
{
    public static string Mask(this string input, int visibleChars = 4)
    {
        if (string.IsNullOrEmpty(input) || input.Length <= visibleChars)
            return input;

        return new string('*', input.Length - visibleChars)
             + input[^visibleChars..];
    }
}

// Usage:
string accountNumber = "1234567890";
Console.WriteLine(accountNumber.Mask());
```

**Answer:**
```
******7890
```

Extension methods add methods to existing types without modifying them. The `this` keyword on the first parameter makes it callable as an instance method.

**API Relevance:** Masking sensitive data in logs, responses, and audit trails — account numbers, card numbers, phone numbers.

---

## Q19: IEnumerable vs IQueryable

**Question:** What's the critical difference in an API context?

```csharp
// Option A:
IEnumerable<Customer> customers = _context.Customers;
var active = customers.Where(c => c.IsActive).Take(10).ToList();

// Option B:
IQueryable<Customer> customers = _context.Customers;
var active = customers.Where(c => c.IsActive).Take(10).ToList();
```

**Answer:**

```text
IEnumerable vs IQueryable:
┌──────────────────────────────────────────────────────┐
│ Option A (IEnumerable):                              │
│   SQL: SELECT * FROM Customers    ← ALL rows loaded! │
│   C#:  Filter 1 million rows in memory               │
│   Result: SLOW, high memory usage 🐢                 │
│                                                      │
│ Option B (IQueryable):                               │
│   SQL: SELECT TOP 10 * FROM Customers                │
│         WHERE IsActive = 1        ← Filtered in DB!  │
│   C#:  Only 10 rows loaded into memory               │
│   Result: FAST, low memory usage 🚀                  │
│                                                      │
│ IEnumerable = filter in MEMORY (C# side)             │
│ IQueryable  = filter in DATABASE (SQL side)          │
└──────────────────────────────────────────────────────┘

RULE: Always use IQueryable with EF Core until you need
      to materialize the results (ToList/ToArray/etc.)
```

---

## Q20: Closure Trap

**Question:** What's the output?

```csharp
var actions = new List<Action>();

for (int i = 0; i < 5; i++)
{
    actions.Add(() => Console.Write(i + " "));
}

foreach (var action in actions)
    action();
```

**Answer:**
```
5 5 5 5 5
```

NOT `0 1 2 3 4`! All lambdas capture the **same variable** `i`, which is 5 after the loop ends.

```csharp
// ✅ Fix: Create a local copy
for (int i = 0; i < 5; i++)
{
    int local = i;  // Captured separately per iteration
    actions.Add(() => Console.Write(local + " "));
}
// Output: 0 1 2 3 4
```

```text
CLOSURE TRAP:
┌─────────────────────────────────────────────────┐
│ Lambda captures the VARIABLE, not the VALUE!    │
│                                                 │
│ All 5 lambdas → point to same "i" variable      │
│ After loop: i = 5                               │
│ All lambdas print: 5                            │
│                                                 │
│ Fix: "int local = i" creates a new variable     │
│      per iteration, each lambda captures its own│
└─────────────────────────────────────────────────┘
```
