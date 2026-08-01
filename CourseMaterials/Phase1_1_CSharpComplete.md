# C# Complete Guide: Fundamentals to Advanced
## PHASE 1.1 – C# Language Mastery (C# 12 / .NET 8+)

> **Goal:** Complete mastery of C# from beginner to expert. Every concept, every keyword, latest syntax, with quizzes and interview questions. Use this as your reference while working through the course.

---

## TABLE OF CONTENTS

1. C# Basics: Types, Variables, Operators
2. Control Flow
3. Methods
4. Object-Oriented Programming (OOP)
5. Generics
6. Collections
7. Exception Handling
8. Delegates, Events, Lambdas
9. LINQ
10. Async/Await & Task Parallel Library
11. Pattern Matching (C# 8-12)
12. Records, Structs, and Value Types
13. Nullable Reference Types
14. C# 12 / Latest Features
15. Complete C# Keyword Reference
16. Quizzes
17. Interview Questions

---

# PART 1 – TYPES, VARIABLES, OPERATORS

## 1.1 Type System

C# is a **statically typed** language: every variable has a type known at compile time.

```text
C# TYPE SYSTEM:
                     System.Object (root of everything)
                           │
              ┌────────────┴────────────┐
              │                         │
         Value Types               Reference Types
              │                         │
   ┌──────────┴──────┐       ┌──────────┴──────────┐
   │                 │       │                      │
Primitives        Structs  Classes               Interfaces
int, bool,       DateTime  string, List<T>       IEnumerable
double, char     Point     Customer, Account     IDisposable
```

### Value Types vs Reference Types:
```csharp
// VALUE TYPE: stored on STACK. Copy-by-value.
int a = 10;
int b = a;   // b is a COPY of a
b = 99;
Console.WriteLine(a);  // 10 — a is unchanged

// REFERENCE TYPE: stored on HEAP. Copy-by-reference.
var list1 = new List<int> { 1, 2, 3 };
var list2 = list1;  // list2 points to the SAME list
list2.Add(4);
Console.WriteLine(list1.Count);  // 4 — list1 also changed!
```

---

## 1.2 Built-in Types

```csharp
// ─── INTEGER TYPES ─────────────────────────────────────────────────────────
byte   b = 255;           // 0 to 255         (8-bit unsigned)
sbyte  sb = -128;         // -128 to 127      (8-bit signed)
short  s = 32767;         // -32,768 to 32,767 (16-bit)
int    i = 2_147_483_647; // ~±2.1 billion     (32-bit) ← most common
long   l = 9_223_372_036_854_775_807L;  // 64-bit ← use for large IDs
ulong  ul = 18_446_744_073_709_551_615UL;

// ─── FLOATING POINT TYPES ──────────────────────────────────────────────────
float   f = 3.14f;       // 7 digits precision  (32-bit)  ← avoid for money!
double  d = 3.14159265;  // 15 digits precision (64-bit)  ← scientific calc
decimal m = 3.14159265358979M; // 28 digits (128-bit) ← ALWAYS use for money!

// ─── OTHER PRIMITIVES ──────────────────────────────────────────────────────
bool   flag = true;
char   c = 'A';       // Single Unicode character (UTF-16)
string str = "Hello"; // Immutable sequence of chars (reference type!)

// ─── SPECIAL TYPES ─────────────────────────────────────────────────────────
object  obj = 42;         // Root of all types
dynamic dyn = "anything"; // Runtime typing (bypass compile-time checks)
var     x = 42;           // Compiler infers type (int) – NOT dynamic!
```

### ⚠️ The `decimal` vs `double` Rule for Banking:
```csharp
// WHY decimal IS CRITICAL IN BANKING:
double amount = 0.1 + 0.2;
Console.WriteLine(amount);      // 0.30000000000000004 ← WRONG!
Console.WriteLine(amount == 0.3); // FALSE ← disaster for banking!

decimal exact = 0.1M + 0.2M;
Console.WriteLine(exact);       // 0.3 ← CORRECT
Console.WriteLine(exact == 0.3M); // TRUE
```

---

## 1.3 var, const, readonly

```csharp
// var – type inferred by compiler (strongly typed, not dynamic)
var name     = "Rajesh";     // string (inferred)
var age      = 25;           // int (inferred)
var accounts = new List<int>(); // List<int> (inferred)

// const – compile-time constant (must initialize at declaration)
// Replaced at compile time with literal value.
const double Pi         = 3.14159;
const string AppVersion = "1.0.0";
const int MaxRetries    = 3;

// ✅ Pros: Fastest access, no memory overhead
// ❌ Cons: Cannot be instance-level. Cannot be set at runtime.

// readonly – runtime constant (set once: at declaration OR in constructor)
public class BankConfig
{
    public readonly string BankName = "NeoBank";  // Set at declaration
    public readonly decimal MaxTransactionLimit;

    public BankConfig(decimal limit)
    {
        MaxTransactionLimit = limit;  // Set in constructor
    }
    // MaxTransactionLimit cannot be changed after this point.
}

// ✅ Pros: Can be instance-level, can be set in constructor
// ❌ Cons: Slightly more overhead than const
```

---

## 1.4 String Operations (C# Latest)

```csharp
// ─── INTERPOLATION (most common) ──────────────────────────────────────────
string name = "Rajesh";
decimal balance = 15000.50m;
string message = $"Customer: {name}, Balance: {balance:C}";  // Currency format

// ─── RAW STRING LITERALS (C# 11) – multi-line without escaping ───────────
string json = """
{
    "customerId": 1,
    "name": "Rajesh Kumar",
    "balance": 15000.50
}
""";

// ─── UTF-8 STRING LITERALS (C# 11) – zero allocation ─────────────────────
ReadOnlySpan<byte> utf8Bytes = "Hello"u8;  // u8 suffix = UTF-8 bytes

// ─── VERBATIM STRINGS – no escape sequences ───────────────────────────────
string path = @"C:\Users\Rajesh\Documents";  // @ prefix

// ─── STRING METHODS ───────────────────────────────────────────────────────
string s = "  NeoBank Banking API  ";
s.Trim();                           // "NeoBank Banking API"
s.ToUpper();                        // "  NEOBANK BANKING API  "
s.Contains("Banking");              // true
s.Replace("Banking", "Finance");    // "  NeoBank Finance API  "
s.Split(' ');                       // string[]
s.StartsWith("  Neo");              // true

// ─── STRING COMPARISON ────────────────────────────────────────────────────
// ❌ BAD: Depends on OS culture
bool bad = "rajesh" == "Rajesh";  // false (case-sensitive)

// ✅ GOOD: Explicit comparison
bool good = string.Equals("rajesh", "Rajesh",
    StringComparison.OrdinalIgnoreCase);  // true

// ─── SPAN<CHAR> – zero allocation string slicing (C# 7.2+) ───────────────
ReadOnlySpan<char> accountNum = "ACC-000001".AsSpan();
var prefix = accountNum[..3];   // "ACC" – no allocation!
var number = accountNum[4..];   // "000001" – no allocation!
```


Mutable Types (Can be changed after creation):
Type	Example
Arrays	int[], string[]
Lists	List<T>
Dictionaries	Dictionary<TKey, TValue>
StringBuilder	StringBuilder
Most Classes	Custom classes, DateTime (but methods return new instances)
Collections	Queue<T>, Stack<T>, HashSet<T>

Immutable Types (Cannot be changed after creation):
Type	Example
string	string
All primitive/value types	int, double, bool, char, decimal
DateTime (sort of)	Methods like AddDays() return a new DateTime
TimeSpan	Same behavior as DateTime
Tuples	Tuple<T1, T2>, ValueTuple
Anonymous Types	Created with new { ... }

Key Point: When you "modify" an immutable type like string, you're actually creating a new object. That's why you must assign the result.

Now, back to the question you missed:
csharp

string name = "John";
name = name.Replace("o", "a");
Console.WriteLine(name);

What's the output?



---

# PART 2 – CONTROL FLOW

## 2.1 if / else / switch

```csharp
// ─── IF / ELSE ────────────────────────────────────────────────────────────
int creditScore = 720;

if (creditScore >= 750)
    Console.WriteLine("Excellent credit");
else if (creditScore >= 650)
    Console.WriteLine("Good credit");       // ← This branch executes
else
    Console.WriteLine("Poor credit");

// ─── SWITCH STATEMENT (classic) ───────────────────────────────────────────
string accountType = "Savings";
switch (accountType)
{
    case "Savings":
        Console.WriteLine("Interest: 3.5%");
        break;
    case "Current":
        Console.WriteLine("No interest");
        break;
    default:
        Console.WriteLine("Unknown type");
        break;
}

// ─── SWITCH EXPRESSION (C# 8+) – concise, returns a value ─────────────────
decimal interestRate = accountType switch
{
    "Savings"      => 3.5m,
    "Current"      => 0m,
    "FixedDeposit" => 6.5m,
    _              => throw new ArgumentException($"Unknown type: {accountType}")
};

// ─── PATTERN MATCHING IN SWITCH (C# 9+) ──────────────────────────────────
object input = 42;
string description = input switch
{
    int n when n > 100   => "large number",
    int n when n > 0     => "positive number",  // ← matches here
    string s             => $"string: {s}",
    null                 => "null value",
    _                    => "something else"
};
```

## 2.2 Loops

```csharp
// ─── FOR ──────────────────────────────────────────────────────────────────
for (int i = 0; i < 10; i++)
    Console.Write($"{i} ");   // 0 1 2 3 4 5 6 7 8 9

// ─── WHILE ────────────────────────────────────────────────────────────────
int retries = 0;
while (retries < 3)
{
    bool success = TrySendSms();
    if (success) break;
    retries++;
}

// ─── DO-WHILE (always executes at least once) ─────────────────────────────
do
{
    Console.Write("Enter PIN: ");
    string? pin = Console.ReadLine();
    if (pin == "1234") break;
} while (true);

// ─── FOREACH ──────────────────────────────────────────────────────────────
var accounts = new List<string> { "ACC-001", "ACC-002", "ACC-003" };
foreach (var account in accounts)
    Console.WriteLine(account);

// ─── break, continue, goto ────────────────────────────────────────────────
for (int i = 0; i < 10; i++)
{
    if (i == 3) continue;  // Skip 3
    if (i == 7) break;     // Stop at 7
    Console.Write($"{i} "); // 0 1 2 4 5 6
}
// goto: exists but almost never use it (creates spaghetti code)
```

---

# PART 3 – METHODS

## 3.1 Method Fundamentals

```csharp
// ─── ACCESS MODIFIERS + RETURN TYPE + NAME + PARAMETERS ───────────────────
public decimal CalculateInterest(decimal principal, decimal rate, int years)
{
    return principal * rate / 100m * years;
}

// ─── OPTIONAL PARAMETERS (default values) ─────────────────────────────────
public string FormatAccount(string number, string prefix = "ACC", int padding = 6)
{
    return $"{prefix}-{number.PadLeft(padding, '0')}";
}

FormatAccount("1");           // "ACC-000001" (uses defaults)
FormatAccount("5", padding: 8); // "ACC-00000005" (named argument + partial defaults)

// ─── params – VARIABLE ARGUMENT LIST ──────────────────────────────────────
public decimal Sum(params decimal[] amounts)
{
    return amounts.Sum();  // Works for any number of arguments
}

Sum(100m, 200m, 300m);  // 600
Sum(50m);               // 50

// ─── ref, out, in PARAMETERS ──────────────────────────────────────────────
// ref: pass by reference (caller must initialize)
public void Swap(ref int a, ref int b)
{
    int temp = a;
    a = b;
    b = temp;
}
int x = 10, y = 20;
Swap(ref x, ref y);  // x=20, y=10

// out: output parameter (method MUST assign before returning)
public bool TryParse(string input, out decimal amount)
{
    return decimal.TryParse(input, out amount);
}
if (TryParse("1500.00", out decimal value))
    Console.WriteLine(value);  // 1500.00

// in: read-only reference (prevents copying large structs)
public decimal GetBalance(in Account account)  // account cannot be modified
{
    return account.Balance;
}

// ─── Expression-bodied members (C# 6+) ────────────────────────────────────
public decimal CalculateEmi(decimal principal, decimal rate, int months)
    => Math.Round(principal * (rate / 12 / 100) / (1 - (decimal)Math.Pow(1 + (double)rate / 12 / 100, -months)), 2);

// ─── LOCAL FUNCTIONS (C# 7+) ──────────────────────────────────────────────
public decimal ProcessLoan(decimal principal, decimal rate, int months)
{
    // Helper only visible inside ProcessLoan
    decimal CalculateMonthlyRate() => rate / 12m / 100m;

    var monthlyRate = CalculateMonthlyRate();
    return principal * monthlyRate / (1m - (decimal)Math.Pow(1 + (double)monthlyRate, -months));
}

// ─── STATIC LOCAL FUNCTIONS (C# 8+) – cannot capture outer variables ──────
public string GenerateReference()
{
    return $"TXN-{GetTimestamp()}-{GetRandom()}";

    static string GetTimestamp() => DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    static string GetRandom()    => Guid.NewGuid().ToString()[..8].ToUpper();
}
```

---

# PART 4 – OBJECT-ORIENTED PROGRAMMING

## 4.1 Classes

```csharp
// ─── COMPLETE CLASS ANATOMY ────────────────────────────────────────────────
public class BankAccount
{
    // ─── Fields (private, backing store) ──────────────────────────────────
    private decimal _balance;
    private readonly string _accountNumber;
    private static int _totalAccounts = 0;  // Shared across all instances

    // ─── Properties ───────────────────────────────────────────────────────
    // Auto-property
    public string CustomerName { get; set; } = string.Empty;

    // Computed property (no backing field)
    public bool HasFunds => _balance > 0;

    // Property with validation in setter
    public decimal Balance
    {
        get => _balance;
        private set  // Only settable within this class
        {
            if (value < 0) throw new ArgumentException("Balance cannot be negative.");
            _balance = value;
        }
    }

    // Init-only property (C# 9+) – set in constructor or object initializer only
    public string AccountType { get; init; } = "Savings";

    // ─── Static Property ──────────────────────────────────────────────────
    public static int TotalAccounts => _totalAccounts;

    // ─── Constructor ──────────────────────────────────────────────────────
    public BankAccount(string accountNumber, decimal initialBalance)
    {
        _accountNumber = accountNumber;
        Balance        = initialBalance;
        _totalAccounts++;
    }

    // Constructor overloading
    public BankAccount(string accountNumber) : this(accountNumber, 0m) { }

    // ─── Methods ──────────────────────────────────────────────────────────
    public void Deposit(decimal amount)
    {
        if (amount <= 0) throw new ArgumentException("Deposit amount must be positive.");
        Balance += amount;
    }

    public bool Withdraw(decimal amount)
    {
        if (amount > Balance) return false;
        Balance -= amount;
        return true;
    }

    // ─── Override Object Methods ───────────────────────────────────────────
    public override string ToString() => $"Account[{_accountNumber}] Balance={Balance:C}";
    public override bool Equals(object? obj) =>
        obj is BankAccount other && _accountNumber == other._accountNumber;
    public override int GetHashCode() => _accountNumber.GetHashCode();

    // ─── Operator overloading ──────────────────────────────────────────────
    public static BankAccount operator +(BankAccount account, decimal amount)
    {
        account.Deposit(amount);
        return account;
    }

    // ─── Destructor / Finalizer (rarely needed in modern C#) ──────────────
    ~BankAccount()
    {
        _totalAccounts--;  // Cleanup when GC collects
    }
}

// ─── Object initializer ────────────────────────────────────────────────────
var account = new BankAccount("ACC-001")
{
    CustomerName = "Rajesh Kumar",
    AccountType  = "Current"   // init-only
};

// ─── Pattern matching with object ─────────────────────────────────────────
if (account is { Balance: > 0, CustomerName: not null } richAccount)
    Console.WriteLine($"{richAccount.CustomerName} has funds.");
```

---

## 4.2 Inheritance

```csharp
// ─── BASE CLASS ───────────────────────────────────────────────────────────
public abstract class Account  // abstract = cannot be instantiated directly
{
    public string AccountNumber { get; protected set; } = string.Empty;
    public decimal Balance { get; protected set; }
    public abstract string AccountType { get; }  // Must be implemented by subclasses

    // Virtual method (can be overridden)
    public virtual bool CanWithdraw(decimal amount) => Balance >= amount;

    // Non-virtual (cannot be overridden)
    public void PrintStatement() => Console.WriteLine($"{AccountNumber}: {Balance:C}");

    // sealed on abstract method: doesn't make sense. sealed is for virtual/override.
}

// ─── DERIVED CLASSES ──────────────────────────────────────────────────────
public class SavingsAccount : Account
{
    public const decimal MinimumBalance = 500m;

    public override string AccountType => "Savings";

    public override bool CanWithdraw(decimal amount)
    {
        // Must maintain minimum balance
        return Balance - amount >= MinimumBalance;
    }
}

public class CurrentAccount : Account
{
    public decimal OverdraftLimit { get; set; }

    public override string AccountType => "Current";

    // Override allows overdraft
    public override bool CanWithdraw(decimal amount)
        => Balance + OverdraftLimit >= amount;
}

// sealed class: cannot be inherited further
public sealed class FixedDepositAccount : Account
{
    public DateTime MaturityDate { get; init; }
    public override string AccountType => "FixedDeposit";

    // sealed override: prevents further override in sub-subclasses
    public sealed override bool CanWithdraw(decimal amount)
        => DateTime.UtcNow >= MaturityDate && Balance >= amount;
}

// ─── POLYMORPHISM ─────────────────────────────────────────────────────────
List<Account> accounts = new()
{
    new SavingsAccount(),
    new CurrentAccount(),
    new FixedDepositAccount { MaturityDate = DateTime.UtcNow.AddYears(1) }
};

foreach (var acc in accounts)
{
    bool canWithdraw = acc.CanWithdraw(1000m);  // Correct method called at runtime
    Console.WriteLine($"{acc.AccountType}: {canWithdraw}");
}

// ─── CASTING ──────────────────────────────────────────────────────────────
Account account = new SavingsAccount();

// is: safe type check
if (account is SavingsAccount savings)
    Console.WriteLine($"Min balance: {SavingsAccount.MinimumBalance}");

// as: safe cast (returns null if fails)
var current = account as CurrentAccount;  // null if not a CurrentAccount

// Direct cast (throws InvalidCastException if fails)
var fd = (FixedDepositAccount)account;  // THROWS if wrong type
```

---

## 4.3 Interfaces

```csharp
// ─── INTERFACE ────────────────────────────────────────────────────────────
public interface ITransferable
{
    // Properties (no fields in interfaces)
    string AccountNumber { get; }
    decimal Balance { get; }

    // Methods (all implicitly public abstract)
    Task<bool> TransferAsync(string toAccount, decimal amount, CancellationToken ct = default);

    // Default interface method (C# 8+) – optional override
    virtual bool CanTransfer(decimal amount) => Balance >= amount;
}

// ─── EXPLICIT INTERFACE IMPLEMENTATION ────────────────────────────────────
// When a class implements two interfaces with the same method name
public interface IReadable   { string Read(); }
public interface IWritable   { string Read(); }  // Same name!

public class Document : IReadable, IWritable
{
    string IReadable.Read() => "Reading document";   // Explicit for IReadable
    string IWritable.Read() => "Writing document";   // Explicit for IWritable

    // Only accessible via interface reference, not Document reference
}

Document doc = new Document();
((IReadable)doc).Read();  // "Reading document"
((IWritable)doc).Read();  // "Writing document"

// ─── MULTIPLE INTERFACE IMPLEMENTATION ────────────────────────────────────
public class SmartAccount : Account, ITransferable, IDisposable
{
    public async Task<bool> TransferAsync(string toAccount, decimal amount, CancellationToken ct = default)
    {
        await Task.Delay(100, ct);
        return true;
    }

    public void Dispose()
    {
        // Release unmanaged resources
        GC.SuppressFinalize(this);
    }
}
```

---

## 4.4 Access Modifiers

```csharp
// ─── ALL MODIFIERS EXPLAINED ───────────────────────────────────────────────

public    // Accessible everywhere (same assembly + other assemblies)
internal  // Accessible only within the same assembly (.dll/.exe)
protected // Accessible within the class AND derived classes
private   // Accessible ONLY within the class (default for class members)

// C# 7.2+ COMPOUND MODIFIERS:
protected internal  // Accessible within same assembly OR derived classes
private protected   // Accessible within same assembly AND only derived classes

// EXAMPLE:
public class Customer
{
    public string Name;           // Accessible anywhere
    internal string NationalId;   // Accessible within same project
    protected int Age;            // Accessible by Customer + subclasses
    private string _pin;          // Accessible ONLY within Customer
    private protected string _internalCode;  // Only within same project AND derived
}
```

---

# PART 5 – GENERICS

```csharp
// ─── GENERIC CLASS ────────────────────────────────────────────────────────
public class Repository<T> where T : class
{
    private readonly List<T> _store = new();

    public void Add(T item) => _store.Add(item);
    public T? GetById(int id) => _store.ElementAtOrDefault(id);
    public IEnumerable<T> GetAll() => _store.AsReadOnly();
}

// ─── MULTIPLE TYPE PARAMETERS ─────────────────────────────────────────────
public class Result<TValue, TError>
{
    public TValue? Value { get; private set; }
    public TError? Error { get; private set; }
    public bool IsSuccess { get; private set; }

    public static Result<TValue, TError> Ok(TValue value)
        => new() { IsSuccess = true, Value = value };
    public static Result<TValue, TError> Fail(TError error)
        => new() { IsSuccess = false, Error = error };
}

// ─── GENERIC CONSTRAINTS ──────────────────────────────────────────────────
public class AccountProcessor<T>
    where T : Account,          // Must inherit Account
              ITransferable,    // Must implement ITransferable
              new()             // Must have a parameterless constructor
{
    public T CreateNew() => new T();
    public void Process(T account) { /* ... */ }
}

// Constraints:
// where T : class          → must be a reference type
// where T : struct         → must be a value type
// where T : SomeClass      → must be or derive from SomeClass
// where T : ISomeInterface → must implement ISomeInterface
// where T : new()          → must have a public parameterless constructor
// where T : notnull        → must be non-nullable (C# 8+)
// where T : unmanaged      → must be an unmanaged type (C# 7.3+)

// ─── GENERIC METHODS ──────────────────────────────────────────────────────
public T Parse<T>(string input) where T : IParsable<T>
{
    return T.Parse(input, null);  // C# 11 static interface member
}

var amount = Parse<decimal>("1500.50");
var count  = Parse<int>("42");

// ─── COVARIANCE AND CONTRAVARIANCE ────────────────────────────────────────
// Covariance (out): IEnumerable<Derived> can be used as IEnumerable<Base>
IEnumerable<SavingsAccount> savings = new List<SavingsAccount>();
IEnumerable<Account> accounts = savings;  // Works because IEnumerable<out T>

// Contravariance (in): Action<Base> can be used as Action<Derived>
Action<Account> processAccount = acc => Console.WriteLine(acc.Balance);
Action<SavingsAccount> processSavings = processAccount;  // Works because Action<in T>
```

---

# PART 6 – COLLECTIONS

```csharp
// ─── LIST<T> – most common collection ─────────────────────────────────────
var accounts = new List<string> { "ACC-001", "ACC-002" };
accounts.Add("ACC-003");
accounts.Insert(0, "ACC-000");      // Insert at index
accounts.Remove("ACC-002");         // Remove by value
accounts.RemoveAt(0);               // Remove by index
int idx = accounts.IndexOf("ACC-001");
accounts.Sort();
accounts.ForEach(Console.WriteLine);

// ─── DICTIONARY<TKey, TValue> – key-value store ───────────────────────────
var rates = new Dictionary<string, decimal>
{
    ["Savings"]      = 3.5m,
    ["Current"]      = 0m,
    ["FixedDeposit"] = 6.5m
};

rates["RecurringDeposit"] = 5.5m;   // Add or update

// Safe access
if (rates.TryGetValue("Savings", out decimal rate))
    Console.WriteLine(rate);

// Iterate
foreach (var (key, value) in rates)  // Deconstruction
    Console.WriteLine($"{key}: {value}%");

// ─── HASHSET<T> – unique elements, fast lookup ────────────────────────────
var processedTxns = new HashSet<string>();
processedTxns.Add("TXN-001");
bool isNew = processedTxns.Add("TXN-001");  // false – already exists
bool exists = processedTxns.Contains("TXN-001");  // true – O(1)!

// ─── QUEUE<T> – FIFO ──────────────────────────────────────────────────────
var notifications = new Queue<string>();
notifications.Enqueue("SMS: Your account was debited");
notifications.Enqueue("Email: Transfer completed");
string next = notifications.Dequeue();  // "SMS: ..." removed and returned
string peek = notifications.Peek();     // "Email: ..." returned, NOT removed

// ─── STACK<T> – LIFO ──────────────────────────────────────────────────────
var undoHistory = new Stack<string>();
undoHistory.Push("Action 1");
undoHistory.Push("Action 2");
string last = undoHistory.Pop();  // "Action 2" removed and returned

// ─── SORTED DICTIONARY ────────────────────────────────────────────────────
var sortedRates = new SortedDictionary<string, decimal>
{
    ["Savings"]      = 3.5m,
    ["Current"]      = 0m
};
// Always sorted by key alphabetically

// ─── IMMUTABLE COLLECTIONS ────────────────────────────────────────────────
// Thread-safe, cannot be modified after creation
using System.Collections.Immutable;

ImmutableList<string> immutableList = ImmutableList.Create("ACC-001", "ACC-002");
ImmutableList<string> newList = immutableList.Add("ACC-003");  // Returns NEW list
// immutableList is unchanged

// ─── COLLECTION EXPRESSIONS (C# 12) ──────────────────────────────────────
int[] array    = [1, 2, 3, 4, 5];
List<int> list = [1, 2, 3];
var spread     = [..array, 6, 7];  // Spread operator [1,2,3,4,5,6,7]
```

---

# PART 7 – EXCEPTION HANDLING

```csharp
// ─── TRY / CATCH / FINALLY ────────────────────────────────────────────────
public async Task<decimal> GetBalanceAsync(string accountNumber)
{
    try
    {
        var account = await _repository.GetByNumberAsync(accountNumber);
        return account.Balance;
    }
    catch (AccountNotFoundException ex)
    {
        // Specific exception – most specific first
        _logger.LogWarning(ex, "Account not found: {AccountNumber}", accountNumber);
        throw;  // Re-throw preserving original stack trace
    }
    catch (SqlException ex) when (ex.Number == 1205)  // Exception filter (C# 6+)
    {
        // Handle only SQL deadlock errors (Number 1205)
        _logger.LogError(ex, "Database deadlock on balance query");
        throw new TransientException("Database deadlock. Please retry.", ex);
    }
    catch (Exception ex)
    {
        // Catch-all – always last
        _logger.LogError(ex, "Unexpected error getting balance");
        throw;
    }
    finally
    {
        // Always runs, whether exception occurred or not
        // Use for cleanup (but prefer using statement for IDisposable)
        _logger.LogDebug("Balance query completed.");
    }
}

// ─── CUSTOM EXCEPTIONS ────────────────────────────────────────────────────
// Always inherit from Exception (not ApplicationException)
public class InsufficientFundsException : Exception
{
    public decimal AvailableBalance { get; }
    public decimal RequestedAmount { get; }

    public InsufficientFundsException(decimal available, decimal requested)
        : base($"Insufficient funds. Available: {available:C}, Requested: {requested:C}")
    {
        AvailableBalance = available;
        RequestedAmount  = requested;
    }

    // Required for proper serialization in distributed systems
    protected InsufficientFundsException(
        System.Runtime.Serialization.SerializationInfo info,
        System.Runtime.Serialization.StreamingContext context)
        : base(info, context) { }
}

// ─── USING STATEMENT – automatic disposal ─────────────────────────────────
// Classic (C# 1+)
using (var connection = new SqlConnection(connectionString))
{
    connection.Open();
    // connection.Dispose() called automatically even if exception occurs
}

// Modern (C# 8+) – disposes at end of enclosing scope
using var stream = File.OpenRead("data.json");
// stream.Dispose() called at end of method

// ─── CHECKED / UNCHECKED – arithmetic overflow ────────────────────────────
checked
{
    int max = int.MaxValue;
    int overflow = max + 1;  // Throws OverflowException in checked context
}

unchecked
{
    int max = int.MaxValue;
    int wrap = max + 1;     // Wraps to int.MinValue (no exception)
}
```

---

# PART 8 – DELEGATES, EVENTS & LAMBDAS

```csharp
// ─── DELEGATE – a type-safe function pointer ──────────────────────────────
public delegate decimal InterestCalculator(decimal principal, decimal rate, int years);

// Using the delegate
InterestCalculator simple    = (p, r, y) => p * r / 100 * y;
InterestCalculator compound  = (p, r, y) => p * (decimal)Math.Pow(1 + (double)(r/100), y) - p;

decimal income1 = simple(10000m, 5m, 3);    // 1500
decimal income2 = compound(10000m, 5m, 3);  // 1576.25

// ─── BUILT-IN DELEGATE TYPES ──────────────────────────────────────────────
// Action<T>: Takes T, returns void
Action<string> log = msg => Console.WriteLine($"[LOG] {msg}");
log("Transfer completed");

// Action with multiple params
Action<string, decimal> logTransaction = (account, amount) =>
    Console.WriteLine($"Account {account}: {amount:C}");

// Func<T, TResult>: Takes T, returns TResult
Func<decimal, decimal, decimal> add = (a, b) => a + b;
Func<string, bool> isValid = s => s.Length > 3 && s.StartsWith("ACC-");

// Predicate<T>: Takes T, returns bool (shorthand for Func<T, bool>)
Predicate<decimal> isPositive = amount => amount > 0;
bool result = isPositive(100m);  // true

// ─── EVENTS ───────────────────────────────────────────────────────────────
public class AccountEventArgs : EventArgs
{
    public decimal Amount { get; init; }
    public string Description { get; init; } = string.Empty;
}

public class BankAccount
{
    // Event declaration using EventHandler<T>
    public event EventHandler<AccountEventArgs>? TransactionOccurred;

    protected virtual void OnTransactionOccurred(decimal amount, string description)
    {
        // Only raise if someone is subscribed (null check)
        TransactionOccurred?.Invoke(this, new AccountEventArgs
        {
            Amount = amount, Description = description
        });
    }

    public void Deposit(decimal amount)
    {
        Balance += amount;
        OnTransactionOccurred(amount, "Deposit");
    }
}

// Subscribe to event
var account = new BankAccount();
account.TransactionOccurred += (sender, args) =>
    Console.WriteLine($"Transaction: {args.Amount:C} – {args.Description}");

account.Deposit(1000m);  // Prints: "Transaction: ₹1,000.00 – Deposit"

// ─── LAMBDA EXPRESSIONS ───────────────────────────────────────────────────
// Simple lambda
Func<int, int> square = x => x * x;
square(5);  // 25

// Block lambda (multiple statements)
Func<decimal, string> classify = amount =>
{
    if (amount > 100_000) return "Large";
    if (amount > 10_000)  return "Medium";
    return "Small";
};

// Closure: lambda captures outer variables
decimal threshold = 5000m;
Func<decimal, bool> isLarge = amount => amount > threshold;
threshold = 1000m;         // Changes captured variable
isLarge(2000m);            // true! (uses current value 1000, not original 5000)

// ─── MULTICAST DELEGATES ──────────────────────────────────────────────────
Action notify = () => Console.WriteLine("Sending SMS...");
notify += () => Console.WriteLine("Sending Email...");
notify += () => Console.WriteLine("Updating audit log...");
notify();  // All three execute in order
```

---

# PART 9 – LINQ

```csharp
using System.Linq;

var accounts = new List<Account>
{
    new() { AccountNumber = "ACC-001", Balance = 15000m, AccountType = "Savings" },
    new() { AccountNumber = "ACC-002", Balance = 250000m, AccountType = "Current" },
    new() { AccountNumber = "ACC-003", Balance = 500m,   AccountType = "Savings" },
    new() { AccountNumber = "ACC-004", Balance = 0m,     AccountType = "Savings" },
};

// ─── FILTERING: Where ─────────────────────────────────────────────────────
var activeAccounts = accounts.Where(a => a.Balance > 0);

// ─── PROJECTION: Select ───────────────────────────────────────────────────
var accountNumbers = accounts.Select(a => a.AccountNumber);
var summaries      = accounts.Select(a => new { a.AccountNumber, a.Balance });

// ─── ORDERING ─────────────────────────────────────────────────────────────
var sortedByBalance = accounts.OrderByDescending(a => a.Balance)
                               .ThenBy(a => a.AccountNumber);

// ─── AGGREGATION ──────────────────────────────────────────────────────────
decimal totalBalance = accounts.Sum(a => a.Balance);       // 265500
decimal average      = accounts.Average(a => a.Balance);   // 66375
decimal max          = accounts.Max(a => a.Balance);       // 250000
int     count        = accounts.Count(a => a.Balance > 0); // 3

// ─── GROUPING ─────────────────────────────────────────────────────────────
var byType = accounts
    .GroupBy(a => a.AccountType)
    .Select(g => new
    {
        Type         = g.Key,
        Count        = g.Count(),
        TotalBalance = g.Sum(a => a.Balance)
    });

// ─── JOINS ────────────────────────────────────────────────────────────────
var customers = new List<Customer> { /* ... */ };
var joined = accounts.Join(
    customers,
    account  => account.CustomerId,
    customer => customer.Id,
    (account, customer) => new { account.AccountNumber, customer.Name });

// ─── FLATTENING: SelectMany ───────────────────────────────────────────────
var allTransactions = accounts.SelectMany(a => a.Transactions);

// ─── ELEMENT OPERATORS ────────────────────────────────────────────────────
var first     = accounts.First();                // Throws if empty
var firstOrNull = accounts.FirstOrDefault();     // Returns null if empty
var single    = accounts.Single(a => a.AccountNumber == "ACC-001");   // Throws if != 1
var any       = accounts.Any(a => a.Balance > 100_000m);    // true
var all       = accounts.All(a => a.Balance >= 0);          // true
var none      = !accounts.Any(a => a.Balance < 0);          // true

// ─── SET OPERATIONS ───────────────────────────────────────────────────────
var list1 = new[] { "ACC-001", "ACC-002", "ACC-003" };
var list2 = new[] { "ACC-002", "ACC-003", "ACC-004" };
var union     = list1.Union(list2);         // All unique: 001, 002, 003, 004
var intersect = list1.Intersect(list2);     // Common: 002, 003
var except    = list1.Except(list2);        // In list1 but not list2: 001

// ─── QUERY SYNTAX (alternative to method syntax) ──────────────────────────
var highBalanceSavings =
    from a in accounts
    where a.AccountType == "Savings" && a.Balance > 5000m
    orderby a.Balance descending
    select new { a.AccountNumber, a.Balance };

// ─── DEFERRED EXECUTION ───────────────────────────────────────────────────
// LINQ queries are NOT executed when defined. They execute when enumerated.
var query = accounts.Where(a => a.Balance > 5000m);  // No execution yet!
query.ToList();  // NOW it executes!
query.Count();   // Executes AGAIN (could be different result if data changed)

// Force immediate execution:
var snapshot = accounts.Where(a => a.Balance > 5000m).ToList();  // Executes once
```

---

# PART 10 – ASYNC / AWAIT

```csharp
// ─── THE PROBLEM ASYNC SOLVES ─────────────────────────────────────────────
// Synchronous: Thread BLOCKED during IO (DB query, HTTP call, file read)
// A blocking thread is wasted – it sits doing nothing while waiting.
// ASP.NET Core can handle thousands of concurrent requests ONLY because async
// releases the thread during IO, allowing other requests to use it.

// ─── TASK RETURN TYPES ────────────────────────────────────────────────────
async Task DoWorkAsync()                     // void-like (no return value)
async Task<decimal> GetBalanceAsync()        // returns decimal
async ValueTask<bool> IsActiveAsync()        // value task – avoids allocation if result is cached

// ─── BASIC ASYNC PATTERN ──────────────────────────────────────────────────
public async Task<decimal> GetAccountBalanceAsync(string accountNumber, CancellationToken ct = default)
{
    // await releases the thread while the DB query runs.
    // The thread goes back to the thread pool to serve other requests.
    var account = await _dbContext.Accounts
        .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, ct);

    if (account is null)
        throw new AccountNotFoundException(accountNumber);

    return account.Balance;
}

// ─── ASYNC PATTERNS ───────────────────────────────────────────────────────
// 1. Sequential (when each step depends on the previous)
var customer = await GetCustomerAsync(customerId);
var accounts = await GetAccountsAsync(customer.Id);

// 2. Parallel (when steps are independent – runs simultaneously!)
var customerTask = GetCustomerAsync(customerId);
var ratesTask    = GetInterestRatesAsync();
await Task.WhenAll(customerTask, ratesTask);  // Both run concurrently!
var customer2 = customerTask.Result;          // Already completed
var rates     = ratesTask.Result;             // Already completed

// 3. First to complete
var result = await Task.WhenAny(
    GetFromPrimaryDb(id, ct),
    GetFromReplicaDb(id, ct));  // Use whichever responds first!

// ─── VALUETASK (C# 5.2+) ─────────────────────────────────────────────────
// Use when result is OFTEN available synchronously (e.g., cached):
public ValueTask<decimal> GetCachedBalanceAsync(string accountNumber)
{
    if (_cache.TryGetValue(accountNumber, out decimal balance))
        return ValueTask.FromResult(balance);  // No allocation! Synchronous.

    return new ValueTask<decimal>(FetchFromDbAsync(accountNumber));  // Async path
}

// ─── CANCELLATION TOKEN ───────────────────────────────────────────────────
public async Task<IEnumerable<Account>> GetAccountsAsync(
    int customerId,
    CancellationToken ct = default)
{
    // ct propagates cancellation through the call chain.
    // If the HTTP client disconnects, ct.IsCancellationRequested becomes true.
    // EF Core and HttpClient respect cancellation and abort the operation.
    return await _dbContext.Accounts
        .Where(a => a.CustomerId == customerId)
        .ToListAsync(ct);  // Aborts DB query if client disconnects!
}

// ─── ASYNC STREAMS (IAsyncEnumerable<T>) (C# 8+) ─────────────────────────
// Use when the producer yields results over time (large datasets, streaming)
public async IAsyncEnumerable<Transaction> StreamTransactionsAsync(
    string accountNumber,
    [EnumeratorCancellation] CancellationToken ct = default)
{
    var pageSize = 100;
    var page     = 0;

    while (true)
    {
        var batch = await _dbContext.Transactions
            .Where(t => t.Account.AccountNumber == accountNumber)
            .Skip(page++ * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        foreach (var txn in batch)
            yield return txn;  // Yield one at a time

        if (batch.Count < pageSize) break;  // No more data
    }
}

// Consuming async stream:
await foreach (var txn in StreamTransactionsAsync("ACC-001", ct))
{
    Console.WriteLine(txn.Amount);
}

// ─── COMMON ASYNC MISTAKES ────────────────────────────────────────────────
// ❌ async void (use async Task instead – async void exceptions are unhandled!)
async void BadMethod() { await Task.Delay(1000); }  // Avoid!
async Task GoodMethod() { await Task.Delay(1000); } // Correct

// ❌ .Result or .Wait() causes DEADLOCKS in ASP.NET Core!
var balance = GetBalanceAsync(id).Result;  // DEADLOCK RISK!
var balance2 = await GetBalanceAsync(id); // Correct

// ❌ Forgetting await – fire and forget (exception swallowed!)
Task.Run(() => SendEmailAsync());  // Exception lost!
// ✅ Either await it or handle the task:
_ = Task.Run(() => SendEmailAsync()).ContinueWith(
    t => _logger.LogError(t.Exception, "Email failed"),
    TaskContinuationOptions.OnlyOnFaulted);
```

---

# PART 11 – PATTERN MATCHING (C# 8-12)

```csharp
// ─── TYPE PATTERN ─────────────────────────────────────────────────────────
object obj = new SavingsAccount { Balance = 5000m };

if (obj is SavingsAccount savings && savings.Balance > 0)
    Console.WriteLine("Active savings account");

// ─── PROPERTY PATTERN ─────────────────────────────────────────────────────
Account account = GetAccount();

if (account is { Balance: > 0, IsActive: true })
    Console.WriteLine("Active account with funds");

// Nested property pattern
if (account is { Customer: { Age: >= 18 }, Balance: >= 500m })
    Console.WriteLine("Eligible customer");

// ─── SWITCH EXPRESSION WITH PATTERNS ──────────────────────────────────────
string classifyTransaction(decimal amount) => amount switch
{
    0               => "Zero",
    > 0 and < 1000  => "Small",
    >= 1000 and < 100_000 => "Medium",
    >= 100_000      => "Large",
    < 0             => throw new ArgumentException("Negative amount")
};

// ─── TUPLE PATTERN ────────────────────────────────────────────────────────
string TransactionFee(string accountType, decimal amount) =>
    (accountType, amount) switch
    {
        ("Savings", < 1000)          => "Free",
        ("Savings", >= 1000)         => "₹5 fee",
        ("Current", _)               => "No fee",
        _                            => "Standard fee"
    };

// ─── LIST PATTERN (C# 11) ─────────────────────────────────────────────────
int[] numbers = [1, 2, 3, 4, 5];

var result = numbers switch
{
    []              => "empty",
    [var single]    => $"one element: {single}",
    [1, 2, ..]      => "starts with 1, 2",       // [1, 2, 3, 4, 5] matches!
    [.., 4, 5]      => "ends with 4, 5",
    _               => "other"
};
// Returns "starts with 1, 2"

// ─── POSITIONAL PATTERN (Deconstruction) ──────────────────────────────────
public record Point(int X, int Y);

var point = new Point(3, 4);
string quadrant = point switch
{
    (> 0, > 0) => "First quadrant",
    (< 0, > 0) => "Second quadrant",
    (< 0, < 0) => "Third quadrant",
    (> 0, < 0) => "Fourth quadrant",
    _           => "On axis"
};
```

---

# PART 12 – RECORDS, STRUCTS & VALUE TYPES

```csharp
// ─── RECORD CLASS (C# 9+) – immutable reference type ──────────────────────
// Records are classes with value-based equality and immutability.
public record CustomerDto(
    int    Id,
    string CustomerNumber,
    string FullName,
    string Email,
    bool   IsActive);

// Equality is VALUE-based (compare all properties), unlike classes (reference)
var dto1 = new CustomerDto(1, "CUST-001", "Rajesh Kumar", "r@bank.com", true);
var dto2 = new CustomerDto(1, "CUST-001", "Rajesh Kumar", "r@bank.com", true);

Console.WriteLine(dto1 == dto2);   // TRUE! (value equality)
Console.WriteLine(dto1.Equals(dto2)); // TRUE

// Non-destructive mutation: with-expressions
var updatedDto = dto1 with { FullName = "Rajesh K." };  // New record, one field changed

// ─── RECORD STRUCT (C# 10+) ────────────────────────────────────────────────
// Value type version – on stack, no heap allocation for small data
public record struct Money(decimal Amount, string Currency = "INR")
{
    public Money Add(Money other)
    {
        if (Currency != other.Currency) throw new InvalidOperationException("Currency mismatch");
        return this with { Amount = Amount + other.Amount };
    }

    public override string ToString() => $"{Currency} {Amount:N2}";
}

var m1 = new Money(1000m);
var m2 = new Money(500m);
var m3 = m1.Add(m2);  // Money { Amount = 1500, Currency = "INR" }

// ─── STRUCT (C# classic) ──────────────────────────────────────────────────
// Use for small, immutable, frequently created value types.
public struct Point
{
    public readonly int X;
    public readonly int Y;

    public Point(int x, int y) { X = x; Y = y; }

    public double DistanceTo(Point other)
        => Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2));
}

// ─── READONLY STRUCT (C# 7.2+) ────────────────────────────────────────────
// All members are implicitly readonly. No state mutation possible.
public readonly struct Coordinates
{
    public double Latitude  { get; init; }
    public double Longitude { get; init; }

    public Coordinates(double lat, double lon) { Latitude = lat; Longitude = lon; }
}

// ─── REF STRUCT (C# 7.2+) ────────────────────────────────────────────────
// Can only live on the stack. Cannot be boxed. Used for Span<T>, stackalloc.
public ref struct StackBuffer
{
    public Span<byte> Buffer;
    public int Length;
}

// ─── DECONSTRUCTION ───────────────────────────────────────────────────────
var dto = new CustomerDto(1, "CUST-001", "Rajesh Kumar", "r@bank.com", true);
var (id, number, name, _, _) = dto;  // _ discards unwanted values
Console.WriteLine($"{id}: {name}");

// Custom deconstruct for classes
public class Transaction
{
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;

    public void Deconstruct(out decimal amount, out string type)
    {
        amount = Amount;
        type   = Type;
    }
}
var txn = new Transaction { Amount = 5000m, Type = "Deposit" };
var (amount, type) = txn;  // Uses Deconstruct
```

---

# PART 13 – NULLABLE REFERENCE TYPES (C# 8+)

```csharp
// Enable in .csproj:
// <Nullable>enable</Nullable>

// ─── NULLABLE ANNOTATIONS ──────────────────────────────────────────────────
string  nonNullable = "Hello";   // Cannot be null – compiler warns if you try
string? nullable    = null;      // Can be null – must null-check before use

// ─── NULL-SAFETY OPERATORS ────────────────────────────────────────────────
string? name = GetCustomerName();

// Null-conditional operator (?.)
int? length = name?.Length;     // null if name is null, otherwise name.Length

// Null-coalescing operator (??)
string display = name ?? "Unknown";  // "Unknown" if name is null

// Null-coalescing assignment (??=)
name ??= "Default";  // Assign "Default" only if name is null

// Null-forgiving operator (!) – tell compiler "I know this isn't null"
string definitelyNotNull = name!;  // Dangerous! Only use when you're certain

// ─── NULL-CHECKING PATTERNS ───────────────────────────────────────────────
if (name is not null)
    Console.WriteLine(name.Length);

if (name is { Length: > 0 })  // Null-safe property pattern
    Console.WriteLine("Non-empty name");

// Guard clause pattern (C# 11+ - list pattern or is null check)
ArgumentNullException.ThrowIfNull(name);
ArgumentException.ThrowIfNullOrEmpty(name);
ArgumentException.ThrowIfNullOrWhiteSpace(name);

// ─── REQUIRED MEMBERS (C# 11) ─────────────────────────────────────────────
public class Customer
{
    public required string FirstName { get; init; }  // MUST set in object initializer
    public required string LastName  { get; init; }
    public string? MiddleName { get; init; }         // Optional
}

var c = new Customer { FirstName = "Rajesh", LastName = "Kumar" };  // OK
var bad = new Customer();  // COMPILE ERROR: FirstName and LastName are required
```

---

# PART 14 – C# 12 / LATEST FEATURES

## 14.1 Primary Constructors (C# 12)
```csharp
// Before (C# 11):
public class CustomerService
{
    private readonly ICustomerRepository _repo;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(ICustomerRepository repo, ILogger<CustomerService> logger)
    {
        _repo   = repo;
        _logger = logger;
    }
}

// After (C# 12 Primary Constructor):
public class CustomerService(ICustomerRepository repo, ILogger<CustomerService> logger)
{
    public async Task<Customer?> GetAsync(int id)
    {
        logger.LogInformation("Getting customer {Id}", id);  // Direct use!
        return await repo.GetByIdAsync(id);
    }
}

// Also works for structs and records (they already had this):
public struct Point(int x, int y)
{
    public double Distance => Math.Sqrt(x * x + y * y);
}
```

## 14.2 Collection Expressions (C# 12)
```csharp
// Unified syntax for all collection types
int[]       array  = [1, 2, 3];
List<int>   list   = [1, 2, 3];
Span<int>   span   = [1, 2, 3];

// Spread operator (..)
var first  = [1, 2, 3];
var second = [4, 5, 6];
var all    = [..first, ..second];  // [1, 2, 3, 4, 5, 6]

// Works with empty
List<string> empty = [];
```

## 14.3 Alias Any Type (C# 12)
```csharp
using AccountId   = int;
using CustomerId  = System.Guid;
using AccountDict = System.Collections.Generic.Dictionary<string, decimal>;

AccountId id     = 42;
CustomerId cId   = Guid.NewGuid();
AccountDict dict = new() { ["savings"] = 3.5m };
```

## 14.4 Other Modern Features
```csharp
// ─── GLOBAL USING (C# 10) ─────────────────────────────────────────────────
// In GlobalUsings.cs – available in entire project
global using System.Text.Json;
global using Microsoft.Extensions.Logging;

// ─── FILE-SCOPED NAMESPACE (C# 10) ────────────────────────────────────────
// Replaces namespace block – applies to entire file
namespace BankingApi.Controllers;  // No braces needed!

public class AccountsController { /* ... */ }

// ─── INTERPOLATED STRING HANDLERS (C# 10) ─────────────────────────────────
// Serilog uses this for structured logging efficiency:
logger.LogInformation($"Balance: {balance}");
// With handler: {balance} is only evaluated if logging is enabled!

// ─── STATIC ABSTRACT MEMBERS IN INTERFACES (C# 11) ───────────────────────
public interface IParsable<TSelf> where TSelf : IParsable<TSelf>
{
    static abstract TSelf Parse(string s, IFormatProvider? provider);
    static abstract bool TryParse(string? s, IFormatProvider? provider, out TSelf result);
}

// ─── REQUIRED MEMBERS (C# 11) ─────────────────────────────────────────────
// Covered in Part 13

// ─── INLINE ARRAYS (C# 12) ────────────────────────────────────────────────
// Fixed-size buffer in a struct, no unsafe code needed
[System.Runtime.CompilerServices.InlineArray(10)]
public struct Buffer10<T> { private T _element; }
```

---

# PART 15 – COMPLETE C# KEYWORD REFERENCE

| Keyword | Category | When to Use | Pros | Cons |
|---|---|---|---|---|
| `abstract` | OOP | Base class with partial implementation | Forces derived class to implement | Cannot instantiate directly |
| `as` | Casting | Safe cast (returns null on failure) | No exception on failure | Must null-check result |
| `async` | Async | I/O-bound operations | Non-blocking | Cannot use in constructors, static main (before C# 7.1) |
| `await` | Async | Wait for async operation | Releases thread | Only in async methods |
| `base` | OOP | Access parent class member | Re-use parent logic | Can create tight coupling |
| `bool` | Type | Boolean values | Clear intent | Only true/false |
| `break` | Control | Exit loop or switch | Precise control | Overuse makes code hard to follow |
| `byte` | Type | 0-255 values (e.g., pixel data) | Memory efficient | Limited range |
| `case` | Control | Switch branch | Readable | Fall-through in switch (use break) |
| `catch` | Exception | Handle specific exceptions | Graceful error handling | Too broad catch hides bugs |
| `char` | Type | Single Unicode character | Exact character type | Can't hold emoji (use string) |
| `checked` | Arithmetic | Detect overflow | Safety | Performance overhead |
| `class` | OOP | Reference type with behavior | Heap-allocated, inheritable | Heap pressure |
| `const` | Modifier | Compile-time constants | Fastest access | No runtime initialization |
| `continue` | Control | Skip rest of loop iteration | Clean loops | Overuse = hard to read |
| `decimal` | Type | Financial calculations | 28-digit precision | Slower than double |
| `default` | Expression | Default value of type / switch fallback | Zero-initialization | Can be confusing (default(int) = 0) |
| `delegate` | Type | Function type definition | Type-safe callbacks | Verbose vs lambdas |
| `do` | Control | Loop that always runs once | Guarantees one execution | Less common, can surprise |
| `double` | Type | Scientific calculations | Fast FP math | NOT for money (precision) |
| `else` | Control | Alternative condition branch | Readable | Nesting too deep = complexity |
| `enum` | Type | Named integer constants | Readable named values | No methods (use switch) |
| `event` | OOP | Notification mechanism | Loose coupling | Memory leaks if not unsubscribed |
| `explicit` | Conversion | User-defined explicit cast | Intentional conversion | Must write conversion code |
| `extern` | Interop | Declare external method (P/Invoke) | Call native code | Unsafe, platform-specific |
| `false` | Literal | Boolean false value | — | — |
| `finally` | Exception | Always-run cleanup | Guaranteed cleanup | Runs even after exception |
| `fixed` | Unsafe | Pin object in memory | Interop with native | Unsafe context required |
| `float` | Type | 3D graphics, color data | Fast | Only 7 digits precision |
| `for` | Control | Counted iteration | Precise index control | Verbose compared to foreach |
| `foreach` | Control | Iterate IEnumerable | Clean, no off-by-one | Cannot modify collection while iterating |
| `goto` | Control | Jump to label | Useful in state machines | Creates spaghetti code – AVOID |
| `if` | Control | Conditional execution | Universal | Deep nesting = code smell |
| `implicit` | Conversion | Automatic type conversion | Convenient | Can cause unintended conversions |
| `in` | Modifier | Read-only reference parameter | Avoids copy of large struct | Cannot modify parameter |
| `int` | Type | Integer values (-2B to +2B) | Most common integer type | Overflows silently |
| `interface` | OOP | Define contract/abstraction | Enables DIP, testability | No implementation (before C# 8) |
| `internal` | Modifier | Assembly-scoped access | Hides implementation details | Hard to test across assemblies |
| `is` | Pattern | Type check / pattern match | Safe, expressive | — |
| `lock` | Threading | Thread synchronization | Prevents race conditions | Deadlock risk, performance cost |
| `long` | Type | Large integers (64-bit) | Handles large numbers | More memory than int |
| `namespace` | Organization | Organize code | Avoids naming conflicts | Can be verbose |
| `new` | Object | Create object / hide member | Object creation | Shadow parent members (hiding) |
| `not` | Pattern | Logical negation in patterns | Readable | C# 9+ only |
| `null` | Literal | Absence of value | Represents "nothing" | NullReferenceException source |
| `object` | Type | Root of all types | Universal | Boxing/unboxing performance |
| `operator` | OOP | Overload operators | Expressive custom types | Can be confusing |
| `or` | Pattern | Pattern alternation | Readable | C# 9+ only |
| `out` | Modifier | Output parameter | Return multiple values | Verbose, must declare variable |
| `override` | OOP | Redefine virtual method | Polymorphism | Breaks Liskov if not careful |
| `params` | Modifier | Variable-length arguments | Flexible APIs | Performance (array creation) |
| `private` | Modifier | Class-only access | Encapsulation | Must expose via properties |
| `protected` | Modifier | Class + derived access | Inheritance | Breaks encapsulation if overused |
| `public` | Modifier | Universal access | Easy to use | Security (expose too much) |
| `readonly` | Modifier | Runtime constant field | Safer than public field | Only set in constructor |
| `record` | Type | Immutable data object | Value equality, with-expression | Cannot be mutable after C# 9 |
| `ref` | Modifier | Pass-by-reference | Modify caller's variable | Confusing, easy to make mistakes |
| `return` | Control | Exit method with value | Universal | Forgetting to return causes error |
| `sealed` | Modifier | Prevent further inheritance | Performance, security | Reduces extensibility |
| `short` | Type | 16-bit integers | Memory efficient | Limited range |
| `sizeof` | Operator | Get size of type in bytes | Low-level programming | Unsafe context |
| `stackalloc` | Memory | Allocate on stack | Zero heap allocation | Stack overflow risk |
| `static` | Modifier | Class-level member | Shared state, utilities | Harder to test (tight coupling) |
| `string` | Type | Text data | Built-in string manipulation | Immutable (new allocation on every change) |
| `struct` | Type | Small value types | Stack allocation, no GC | Copy semantics can be confusing |
| `switch` | Control | Multi-way branching | Readable, exhaustive | Fall-through risk (classic switch) |
| `this` | Instance | Refer to current instance | Disambiguate members | — |
| `throw` | Exception | Throw exception | Signal error | Unhandled = crash |
| `true` | Literal | Boolean true | — | — |
| `try` | Exception | Protect code from exceptions | Graceful error handling | Performance overhead |
| `typeof` | Reflection | Get Type at compile time | Safe type reference | — |
| `uint` | Type | Unsigned 32-bit integer | Non-negative counts | Not CLS-compliant |
| `unchecked` | Arithmetic | Allow overflow (default) | Performance | Silent overflow = data corruption |
| `unsafe` | Context | Use pointers | Max performance | Memory safety risks |
| `using` | Disposal | Auto-dispose IDisposable | Memory safety | Adds scope/nesting |
| `var` | Type | Type inference | Less verbose | Can reduce readability |
| `virtual` | OOP | Allow override in derived | Polymorphism | Virtual dispatch is slightly slower |
| `void` | Return | Method returns nothing | Clear no-return-value | Cannot be used with await (use Task) |
| `volatile` | Threading | Field visible to all threads | Thread-safe reads | Limited use cases |
| `when` | Exception | Exception filter | Precise handling | — |
| `where` | Generic | Generic constraint | Type safety | More verbose |
| `while` | Control | Conditional loop | Universal | Risk of infinite loop |
| `with` | Record | Non-destructive mutation | Immutability + change | Records only |
| `yield` | Iterator | Produce sequence lazily | Memory efficient | Cannot use try/catch around yield |

---

# PART 16 – QUIZZES

## Quiz 1: Types and Variables

**Q1:** What is the output of this code?
```csharp
double a = 0.1 + 0.2;
Console.WriteLine(a == 0.3);
```
**Options:**
- a) True
- b) False ✅
- c) Compile error
- d) Runtime exception

**Explanation:** Floating-point arithmetic is imprecise. Use `decimal` for financial calculations.

---

**Q2:** What does `var` do?
- a) Creates a dynamic variable that can change type
- b) Creates a variable with compiler-inferred type ✅
- c) Creates a variant type like VBScript
- d) Creates a variable in local scope only

**Explanation:** `var` is strongly typed. The compiler infers the type at compile time. Once set, the type cannot change.

---

**Q3:** What is the minimum value of `int` in C#?
- a) 0
- b) -2,147,483,647
- c) -2,147,483,648 ✅
- d) -9,223,372,036,854,775,808

---

**Q4:** Which is the correct type for storing a bank account balance?
- a) double
- b) float
- c) decimal ✅
- d) long

---

## Quiz 2: OOP

**Q5:** What is the output?
```csharp
class Animal  { public virtual  string Sound() => "..."; }
class Dog     { public override string Sound() => "Woof"; }
class Cat     { public new      string Sound() => "Meow"; }  // Hiding!

Animal dog = new Dog();
Animal cat = new Cat();
Console.WriteLine(dog.Sound());  // ?
Console.WriteLine(cat.Sound());  // ?
```
- a) "Woof", "Meow"
- b) "...", "..."
- c) "Woof", "..." ✅
- d) Compile error

**Explanation:** `override` (Dog) enables runtime polymorphism → "Woof". `new` (Cat) hides the method but does NOT override → the base version "..." is called through the Animal reference.

---

**Q6:** Which modifier prevents a class from being inherited?
- a) abstract
- b) readonly
- c) static
- d) sealed ✅

---

**Q7:** In Clean Architecture, which SOLID principle does `ICustomerRepository` interface implement?
- a) SRP
- b) OCP
- c) DIP ✅
- d) LSP

---

## Quiz 3: Async

**Q8:** What is the problem with this code?
```csharp
public decimal GetBalance(int accountId)
{
    return _repository.GetByIdAsync(accountId).Result;  // ???
}
```
- a) Nothing, it's correct
- b) .Result causes a deadlock in ASP.NET Core ✅
- c) GetBalance should return Task<decimal>
- d) Both b and c ✅

---

**Q9:** What does `CancellationToken` do?
- a) Cancels a running thread
- b) Signals that an operation should stop, enabling cooperative cancellation ✅
- c) Throws an exception immediately when passed to a method
- d) Limits the execution time of a method

---

**Q10:** What is the output?
```csharp
async Task Main()
{
    var t1 = DoWorkAsync("A");
    var t2 = DoWorkAsync("B");
    await Task.WhenAll(t1, t2);
    Console.WriteLine("Done");
}

async Task DoWorkAsync(string name)
{
    Console.WriteLine($"Start {name}");
    await Task.Delay(100);
    Console.WriteLine($"End {name}");
}
```
- a) Start A, End A, Start B, End B, Done
- b) Start A, Start B, End A, End B, Done ✅ (likely)
- c) Done, Start A, Start B, End A, End B
- d) The order is non-deterministic but both start before either ends ✅

---

## Quiz 4: LINQ

**Q11:** What does this code do?
```csharp
var result = accounts.Where(a => a.Balance > 5000m);
result.ToList();
result.Count();
```
- a) Executes the filter once and caches the result
- b) Executes the filter TWICE (deferred execution) ✅
- c) Compile error
- d) ToList() and Count() share the same execution

**Explanation:** `Where` creates a lazy query. `ToList()` executes it once, `Count()` executes it again. The filter runs twice against the source collection.

---

**Q12:** What is the difference between `First()` and `FirstOrDefault()`?
- a) No difference
- b) `First()` throws `InvalidOperationException` if empty; `FirstOrDefault()` returns the type's default value ✅
- c) `FirstOrDefault()` is faster
- d) `First()` returns the first item sorted by Id

---

# PART 17 – INTERVIEW QUESTIONS

## Beginner Level

1. **What is the difference between a value type and a reference type in C#? Give examples.**
   > Value types (int, struct, enum) stored on stack, copied on assignment. Reference types (class, string, array) stored on heap, assignment copies the reference. Exception: string is immutable reference type that behaves like a value type.

2. **What is the difference between `==` and `.Equals()` for strings?**
   > For strings, both compare content (not reference) by default. However, `==` is null-safe on strings. Always use `string.Equals(a, b, StringComparison.OrdinalIgnoreCase)` for case-insensitive comparison.

3. **Explain `abstract` vs `interface`. When would you use each?**
   > `abstract class`: when classes share behavior/state + some unimplemented contracts. `interface`: when you define a pure contract with no shared state, or when multiple inheritance is needed. In modern C# (8+), interfaces can have default implementations.

4. **What does `readonly` do? How does it differ from `const`?**
   > `const` is a compile-time constant (replaced with literal at compile time). `readonly` is a runtime constant that can be set in the constructor. `readonly` can be instance-level; `const` is always static.

5. **What is boxing and unboxing? Why does it matter for performance?**
   > Boxing: converting a value type to `object` (heap allocation). Unboxing: casting `object` back to value type. Performance: boxing creates a new heap object → GC pressure. Use generics (`List<int>` not `ArrayList`) to avoid boxing.

## Intermediate Level

6. **Explain LINQ deferred execution. Give a real example where it causes a bug.**
   > ```csharp
   > var query = dbContext.Customers.Where(c => c.IsActive);
   > dbContext.Dispose();  // Context disposed!
   > var list = query.ToList();  // EXCEPTION: context is disposed
   > // Fix: call ToList() before disposing context
   > ```

7. **What is the difference between `Task`, `ValueTask`, and `IAsyncEnumerable<T>`?**
   > `Task`: standard async result, heap-allocated. `ValueTask`: avoids allocation when result is often cached/synchronous. `IAsyncEnumerable<T>`: for streaming results (lazy, one-at-a-time, like `IEnumerable<T>` but async).

8. **What are covariance and contravariance in generics?**
   > Covariance (`out T`): `IEnumerable<Derived>` usable as `IEnumerable<Base>` (safe for reads). Contravariance (`in T`): `Action<Base>` usable as `Action<Derived>` (safe for writes). Only works on interfaces and delegates.

9. **Explain the `lock` keyword. What is a deadlock and how do you prevent it?**
   > `lock(obj)` acquires a monitor, ensuring one thread executes the block at a time. Deadlock: Thread A holds Lock 1 and waits for Lock 2; Thread B holds Lock 2 and waits for Lock 1. Prevention: always acquire locks in the same order, use timeout with `Monitor.TryEnter`.

10. **What is the difference between `IEnumerable<T>` and `IQueryable<T>`?**
    > `IEnumerable<T>`: in-memory query, evaluated in C#. `IQueryable<T>`: translatable to a provider (SQL Server via EF Core), evaluated at the DB. Using `ToList()` too early on `IQueryable` pulls all data into memory before filtering.

## Senior / Architect Level

11. **Explain the memory layout difference between a `class` and a `struct` in C#.**
    > `class`: reference stored on stack, object on heap (managed GC). `struct`: entire value stored on stack (if local variable) or inline in containing object. Use struct for small, immutable, frequently created data (≤16 bytes typically) to avoid GC pressure.

12. **How does `async/await` work internally? What is the state machine?**
    > The C# compiler transforms async methods into state machines. Each `await` point is a state. The method suspends at `await`, returns the Thread to the pool, and registers a continuation callback. When the awaited task completes, the continuation resumes from the saved state. Use `ILSpy` to see the generated state machine.

13. **What is Span<T> and why does it matter for performance?**
    > `Span<T>` is a stack-allocated view over contiguous memory (array, string, stack memory). It enables slicing without allocations. Critical for high-throughput parsing, network protocols, and avoiding string allocations. Cannot be stored on the heap (use `Memory<T>` for that).

14. **Explain the difference between `record class`, `record struct`, and `class`. When would you choose each?**
    > `class`: mutable, reference equality, heap, general-purpose. `record class`: immutable (by convention), value equality, heap, ideal for DTOs, commands, events. `record struct`: immutable, value equality, stack, ideal for small immutable data like Money, Coordinates, avoiding heap allocations.

15. **What is the Dispose pattern? How does `IDisposable` differ from finalizers?**
    > `IDisposable.Dispose()`: deterministic cleanup, called explicitly via `using` statement. `~Finalizer()`: non-deterministic GC-triggered cleanup for unmanaged resources. Best practice: implement both – `Dispose()` for managed + unmanaged, finalizer only for unmanaged. Call `GC.SuppressFinalize(this)` in `Dispose()` to skip finalizer.

---

## 🎯 Quick Reference: C# Version Timeline

```text
C# 1.0  (2002): Classes, interfaces, delegates, generics not yet
C# 2.0  (2005): Generics, nullable types, anonymous methods
C# 3.0  (2007): LINQ, lambda expressions, auto-properties, var
C# 4.0  (2010): Dynamic, named/optional parameters
C# 5.0  (2012): async/await, caller info attributes
C# 6.0  (2015): Expression-bodied members, string interpolation, null-conditional
C# 7.0  (2017): Tuples, pattern matching, local functions, out variables
C# 7.2  (2017): ref struct, readonly struct, Span<T>
C# 8.0  (2019): Nullable reference types, async streams, switch expressions
C# 9.0  (2020): Records, init-only properties, pattern matching enhancements
C# 10.0 (2021): Global using, file-scoped namespaces, record struct
C# 11.0 (2022): Required members, raw string literals, list patterns, generic attributes
C# 12.0 (2023): Primary constructors, collection expressions, alias any type
C# 13.0 (2024): params collections, new lock type, partial properties (preview)
```

---

> **Phase 1.1 Complete.** You now have a complete reference for C# from fundamentals to the latest features. Use this alongside the course as you build the NeoBank banking system.
