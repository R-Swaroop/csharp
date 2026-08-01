# Phase 3: First API Project — Q&A Practice

> **Focus:** Program.cs, project structure, middleware, routing, model binding, configuration.

---

## Q1: Program.cs — Build Order

**Question:** What's wrong with this Program.cs?

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

builder.Services.AddControllers(); // ❌ After Build!
app.MapControllers();
app.Run();
```

**Answer:**
`builder.Services.AddControllers()` is called **after** `builder.Build()`. Services must be registered BEFORE building.

```csharp
// ✅ Correct order:
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();  // Register services BEFORE build
var app = builder.Build();
app.MapControllers();               // Configure pipeline AFTER build
app.Run();
```

```text
PROGRAM.CS LIFECYCLE:
┌─────────────────────────────────────────────────────┐
│ Phase 1: BUILDER (builder.Services.Add...)          │
│   → Register DI services                           │
│   → Configure options, logging, configuration      │
│   → AddControllers, AddDbContext, AddScoped, etc.   │
│                                                     │
│ Phase 2: BUILD (builder.Build())                    │
│   → Creates the DI container (locked, no more adds)│
│   → Returns WebApplication                         │
│                                                     │
│ Phase 3: PIPELINE (app.Use..., app.Map...)          │
│   → Configure middleware pipeline                  │
│   → UseAuthentication, UseAuthorization             │
│   → MapControllers                                  │
│                                                     │
│ Phase 4: RUN (app.Run())                            │
│   → Start Kestrel, begin listening for requests    │
└─────────────────────────────────────────────────────┘
```

---

## Q2: Routing — Attribute vs Convention

**Question:** What URL will hit this action?

```csharp
[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        return Ok($"Customer {id}");
    }

    [HttpGet("search")]
    public IActionResult Search([FromQuery] string name)
    {
        return Ok($"Searching: {name}");
    }
}
```

**Answer:**

| URL | Action | Why |
|-----|--------|-----|
| `GET /api/customers/5` | GetById(5) | `[controller]` = "Customers" minus "Controller" suffix. `{id:int}` matches integer |
| `GET /api/customers/search?name=John` | Search("John") | Literal "search" segment + query param |
| `GET /api/customers/abc` | ❌ 404 | `{id:int}` constraint rejects non-integer |

```text
ROUTE TEMPLATE SYNTAX:
┌─────────────────────────────────────────────────────┐
│ [controller]      → Class name minus "Controller"   │
│ {id}              → Required route parameter        │
│ {id?}             → Optional route parameter        │
│ {id:int}          → Constrained to integer          │
│ {id:guid}         → Constrained to GUID             │
│ {name:minlength(3)} → Min 3 characters              │
│ {page=1}          → Default value = 1               │
│                                                     │
│ [FromRoute]       → From URL path                   │
│ [FromQuery]       → From ?key=value                 │
│ [FromBody]        → From request body (JSON)        │
│ [FromHeader]      → From HTTP header                │
│ [FromForm]        → From form data                  │
└─────────────────────────────────────────────────────┘
```

---

## Q3: Model Binding — Where Does Data Come From?

**Question:** Identify the source of each parameter:

```csharp
[HttpPost("api/accounts/{accountId}/transfer")]
public IActionResult Transfer(
    int accountId,                                        // Source?
    [FromBody] TransferRequest request,                   // Source?
    [FromQuery] bool dryRun,                              // Source?
    [FromHeader(Name = "X-Correlation-Id")] string corrId // Source?
)
```

**Answer:**

```text
HTTP REQUEST DECOMPOSITION:
┌─────────────────────────────────────────────────────┐
│ POST /api/accounts/12345/transfer?dryRun=true       │
│                       ↑                    ↑        │
│                  accountId=12345       dryRun=true   │
│                  [FromRoute]          [FromQuery]    │
│                                                     │
│ Headers:                                            │
│   X-Correlation-Id: abc-123-def                     │
│                     ↑                               │
│                corrId="abc-123-def"                  │
│                [FromHeader]                          │
│                                                     │
│ Body (JSON):                                        │
│   {                                                 │
│     "toAccount": "ACC002",                          │
│     "amount": 5000                                  │
│   }                                                 │
│   ↑                                                 │
│   request = TransferRequest { ToAccount, Amount }   │
│   [FromBody]                                        │
└─────────────────────────────────────────────────────┘
```

**Important:** `[ApiController]` attribute automatically infers:
- Complex types → `[FromBody]`
- Simple types in route → `[FromRoute]`
- Simple types not in route → `[FromQuery]`

---

## Q4: Configuration — appsettings.json

**Question:** Given these two files, what value does `ConnectionString` have in Development?

```json
// appsettings.json
{
    "DatabaseSettings": {
        "ConnectionString": "Server=prod-db;Database=BankDB;",
        "MaxRetries": 3
    }
}

// appsettings.Development.json
{
    "DatabaseSettings": {
        "ConnectionString": "Server=localhost;Database=BankDB_Dev;"
    }
}
```

**Answer:**
In Development: `"Server=localhost;Database=BankDB_Dev;"`

```text
CONFIGURATION LAYERING:
┌─────────────────────────────────────────────────────┐
│ Load Order (later overrides earlier):               │
│                                                     │
│ 1. appsettings.json (base)                          │
│    ConnectionString = "Server=prod-db..."           │
│    MaxRetries = 3                                   │
│                                                     │
│ 2. appsettings.Development.json (override)          │
│    ConnectionString = "Server=localhost..."  ← WINS │
│    (MaxRetries not specified → keeps 3)             │
│                                                     │
│ 3. Environment Variables (override again)           │
│ 4. Command-line arguments (highest priority)        │
│ 5. User Secrets (Development only)                  │
│                                                     │
│ Final result in Development:                        │
│   ConnectionString = "Server=localhost..."           │
│   MaxRetries = 3                                    │
└─────────────────────────────────────────────────────┘
```

**Best practice — bind to strongly-typed class:**
```csharp
public class DatabaseSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public int MaxRetries { get; set; }
}

// Program.cs
builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("DatabaseSettings"));

// In a service:
public class MyService
{
    private readonly DatabaseSettings _settings;
    public MyService(IOptions<DatabaseSettings> options)
    {
        _settings = options.Value;
    }
}
```

---

## Q5: launchSettings.json

**Question:** Does `launchSettings.json` get deployed to production? What happens if you delete it?

**Answer:**
**No** — it's for local development only. It's not even included in the `dotnet publish` output.

```text
launchSettings.json PURPOSE:
┌─────────────────────────────────────────────────────┐
│ DEVELOPMENT ONLY — never deployed!                  │
│                                                     │
│ {                                                   │
│   "profiles": {                                     │
│     "http": {                                       │
│       "commandName": "Project",                     │
│       "dotnetRunMessages": true,                    │
│       "launchBrowser": true,                        │
│       "applicationUrl": "http://localhost:5000",    │
│       "environmentVariables": {                     │
│         "ASPNETCORE_ENVIRONMENT": "Development"     │
│       }                                             │
│     }                                               │
│   }                                                 │
│ }                                                   │
│                                                     │
│ If deleted:                                         │
│   → App still runs with defaults                    │
│   → Uses port 5000/5001                             │
│   → Environment defaults to "Production"            │
│   → No auto-launch of browser                       │
│                                                     │
│ In Production:                                      │
│   → Set via environment variables or CLI args       │
│   → ASPNETCORE_URLS="http://*:8080"                 │
│   → ASPNETCORE_ENVIRONMENT="Production"             │
└─────────────────────────────────────────────────────┘
```

---

## Q6: The .csproj File

**Question:** What do these settings mean?

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Swashbuckle.AspNetCore" Version="7.0.0" />
  </ItemGroup>
</Project>
```

**Answer:**

```text
.CSPROJ FILE BREAKDOWN:
┌──────────────────────────────────────────────────────┐
│ Sdk="Microsoft.NET.Sdk.Web"                          │
│   → Web SDK: includes Kestrel, ASP.NET Core libs    │
│   → vs Microsoft.NET.Sdk (console/library)          │
│                                                      │
│ <TargetFramework>net9.0</TargetFramework>            │
│   → Compile for .NET 9 runtime                      │
│                                                      │
│ <Nullable>enable</Nullable>                          │
│   → Enables nullable reference type warnings        │
│   → string = non-null, string? = nullable            │
│                                                      │
│ <ImplicitUsings>enable</ImplicitUsings>              │
│   → Auto-imports: System, System.Linq,               │
│     System.Collections.Generic, System.Threading,    │
│     Microsoft.AspNetCore.Http, etc.                  │
│                                                      │
│ <PackageReference> = NuGet packages (like npm)       │
│   Swashbuckle = Swagger/OpenAPI documentation        │
└──────────────────────────────────────────────────────┘
```

---

## Q7: Model Validation

**Question:** What happens when this request is sent?

```csharp
public class CreateCustomerRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Range(18, 120)]
    public int Age { get; set; }
}

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    [HttpPost]
    public IActionResult Create([FromBody] CreateCustomerRequest request)
    {
        // Will this code execute?
        return Created($"api/customers/1", request);
    }
}
```

```json
POST /api/customers
{
    "name": "A",
    "email": "not-an-email",
    "age": 15
}
```

**Answer:**
The action method **never executes**! `[ApiController]` automatically returns 400 Bad Request:

```json
{
    "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
    "title": "One or more validation errors occurred.",
    "status": 400,
    "errors": {
        "Name": ["The field Name must be a string with a minimum length of 2 and maximum length of 100."],
        "Email": ["The Email field is not a valid e-mail address."],
        "Age": ["The field Age must be between 18 and 120."]
    }
}
```

```text
[ApiController] AUTO-BEHAVIORS:
┌──────────────────────────────────────────────────────┐
│ 1. Automatic 400 for invalid ModelState              │
│    (No need to check ModelState.IsValid manually)    │
│                                                      │
│ 2. Automatic [FromBody] for complex types            │
│                                                      │
│ 3. Automatic [FromRoute]/[FromQuery] for simple types│
│                                                      │
│ 4. Problem Details format for error responses        │
│                                                      │
│ WITHOUT [ApiController]:                             │
│   → Must manually check ModelState.IsValid           │
│   → Must manually add [FromBody], [FromQuery]        │
│   → Returns generic 500 on invalid input             │
└──────────────────────────────────────────────────────┘
```

---

## Q8: Swagger / OpenAPI

**Question:** What is Swagger and why is it added by default in new .NET Core API projects?

**Answer:**

```csharp
// Program.cs — Added by default in project template
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Only in Development:
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();       // Generates /swagger/v1/swagger.json
    app.UseSwaggerUI();     // Generates interactive UI
}
```

```text
SWAGGER/OPENAPI PURPOSE:
┌──────────────────────────────────────────────────────┐
│                                                      │
│ /swagger/v1/swagger.json                             │
│   → Machine-readable API specification               │
│   → Lists all endpoints, parameters, responses      │
│   → Used by frontend teams to auto-generate clients │
│                                                      │
│ /swagger/index.html                                  │
│   → Interactive web UI to test API endpoints         │
│   → No Postman needed for basic testing             │
│   → Self-documenting API                            │
│                                                      │
│ ⚠️ NEVER enable Swagger in Production!              │
│    → Exposes your entire API surface to attackers    │
│    → Use: if (app.Environment.IsDevelopment())       │
└──────────────────────────────────────────────────────┘
```

---

## Q9: Minimal APIs vs Controllers

**Question:** What's the difference?

```csharp
// Minimal API (new in .NET 6+)
app.MapGet("/api/hello", () => "Hello World");
app.MapPost("/api/customers", (Customer c) => Results.Created($"/api/customers/{c.Id}", c));

// Controller-based API (traditional)
[ApiController]
[Route("api/[controller]")]
public class HelloController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok("Hello World");
}
```

**Answer:**

```text
MINIMAL API vs CONTROLLERS:
┌────────────────────┬────────────────────────────────┐
│ Minimal API        │ Controllers                    │
├────────────────────┼────────────────────────────────┤
│ Simple, fast setup │ Structured, organized          │
│ No classes needed  │ Requires controller class      │
│ Good for small APIs│ Enterprise standard            │
│ Less ceremony      │ Full filter pipeline           │
│ .NET 6+            │ Since ASP.NET Core 1.0         │
│ No model binding   │ Full model binding + validation│
│ attributes         │                                │
├────────────────────┴────────────────────────────────┤
│ RECOMMENDATION: Use Controllers for enterprise      │
│ banking APIs. Use Minimal APIs for microservices,    │
│ prototypes, and simple endpoints.                   │
└─────────────────────────────────────────────────────┘
```

---

## Q10: Environment Detection

**Question:** How does ASP.NET Core know which environment it's running in?

```csharp
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}
```

**Answer:**

```text
ENVIRONMENT DETECTION:
┌──────────────────────────────────────────────────────┐
│ ASP.NET Core reads ASPNETCORE_ENVIRONMENT variable   │
│                                                      │
│ 1. launchSettings.json (local dev):                  │
│    "ASPNETCORE_ENVIRONMENT": "Development"           │
│                                                      │
│ 2. System environment variable:                      │
│    set ASPNETCORE_ENVIRONMENT=Production             │
│                                                      │
│ 3. Docker:                                           │
│    ENV ASPNETCORE_ENVIRONMENT=Staging                 │
│                                                      │
│ Built-in environments:                               │
│   Development → Swagger, detailed errors, hot reload │
│   Staging     → Pre-production testing               │
│   Production  → Minimal logging, generic errors      │
│                                                      │
│ Custom: app.Environment.IsEnvironment("QA")          │
│                                                      │
│ ⚠️ Default (if not set) = Production                │
│    This is a SAFETY feature — restrictive by default │
└──────────────────────────────────────────────────────┘
```

---

## Q11: User Secrets

**Question:** Your JWT secret key is in `appsettings.json`. Why is this dangerous, and what's the fix?

```json
{
    "Jwt": {
        "SecretKey": "mySuperSecretKey123!@#"
    }
}
```

**Answer:**
`appsettings.json` is **committed to Git** — anyone with repo access sees your secret key!

```text
SECRET MANAGEMENT:
┌──────────────────────────────────────────────────────┐
│ ❌ appsettings.json → Committed to Git = EXPOSED    │
│                                                      │
│ ✅ Development: User Secrets                         │
│    dotnet user-secrets init                          │
│    dotnet user-secrets set "Jwt:SecretKey" "my-key"  │
│    → Stored in: %APPDATA%/Microsoft/UserSecrets/     │
│    → NOT in project folder, NOT in Git               │
│                                                      │
│ ✅ Production: Environment Variables                  │
│    set Jwt__SecretKey=my-production-key               │
│    (double underscore __ = section separator)         │
│                                                      │
│ ✅ Enterprise: Azure Key Vault / AWS Secrets Manager  │
│    builder.Configuration.AddAzureKeyVault(...)        │
│                                                      │
│ PRIORITY ORDER (highest wins):                       │
│ 1. Command-line args                                 │
│ 2. Environment variables                             │
│ 3. User Secrets (Development only)                   │
│ 4. appsettings.{Environment}.json                    │
│ 5. appsettings.json                                  │
└──────────────────────────────────────────────────────┘
```

---

## Q12: Dependency Injection in Controllers

**Question:** What's the difference between these three injection methods?

```csharp
// Method 1: Constructor Injection
public class AccountsController : ControllerBase
{
    private readonly IAccountService _service;
    public AccountsController(IAccountService service)
    {
        _service = service;
    }
}

// Method 2: Method Injection
[HttpGet("{id}")]
public IActionResult Get(int id, [FromServices] IAccountService service)
{
    return Ok(service.GetById(id));
}

// Method 3: Direct resolution (anti-pattern)
[HttpGet("{id}")]
public IActionResult Get(int id)
{
    var service = HttpContext.RequestServices.GetRequiredService<IAccountService>();
    return Ok(service.GetById(id));
}
```

**Answer:**

```text
DI INJECTION METHODS:
┌──────────────────┬──────────────────────────────────┐
│ Method           │ When to Use                      │
├──────────────────┼──────────────────────────────────┤
│ Constructor      │ ✅ DEFAULT — most methods need   │
│ Injection        │ the service. Clear dependencies. │
│                  │ Testable with mocking.           │
│                  │                                  │
│ [FromServices]   │ ⚠️ RARE — only one action needs │
│ Method Injection │ the service. Avoids resolving    │
│                  │ unused services.                 │
│                  │                                  │
│ Service Locator  │ ❌ ANTI-PATTERN — hides          │
│ (GetService)     │ dependencies. Hard to test.      │
│                  │ Only use in edge cases like      │
│                  │ middleware or factories.          │
└──────────────────┴──────────────────────────────────┘
```

---

## Q13: ActionResult Return Types

**Question:** What's the difference?

```csharp
// Option A
[HttpGet("{id}")]
public IActionResult GetA(int id) { ... }

// Option B
[HttpGet("{id}")]
public ActionResult<CustomerDto> GetB(int id) { ... }

// Option C
[HttpGet]
public async Task<ActionResult<List<CustomerDto>>> GetAll() { ... }
```

**Answer:**

```text
RETURN TYPE COMPARISON:
┌──────────────────────────────────────────────────────┐
│ IActionResult                                        │
│   → Can return ANY status code                       │
│   → No type info for Swagger/OpenAPI                │
│   → Old style, still works                          │
│                                                      │
│ ActionResult<T>                                      │
│   → Can return T or any status code                 │
│   → ✅ Swagger knows the response type              │
│   → Implicit conversion: return customer; (auto Ok) │
│                                                      │
│ Task<ActionResult<T>>                                │
│   → Same as above, but async                        │
│   → ✅ RECOMMENDED for all API endpoints            │
└──────────────────────────────────────────────────────┘

// With ActionResult<T>, Swagger auto-documents:
// Response 200: CustomerDto
// Response 404: ProblemDetails
```

---

## Q14: What Does [ApiController] Actually Do?

**Question:** Remove `[ApiController]` from a controller. What breaks?

**Answer:**

```text
WITHOUT [ApiController]:
┌──────────────────────────────────────────────────────┐
│ ❌ No automatic 400 for invalid model state          │
│    → You must manually check:                        │
│    if (!ModelState.IsValid) return BadRequest();      │
│                                                      │
│ ❌ No automatic [FromBody] inference                  │
│    → Complex types won't bind from JSON body         │
│    → Must explicitly add [FromBody]                  │
│                                                      │
│ ❌ No ProblemDetails format                           │
│    → Error responses are plain text                  │
│                                                      │
│ ❌ No automatic [FromRoute]/[FromQuery] inference     │
│    → Must explicitly specify binding source          │
└──────────────────────────────────────────────────────┘

ALWAYS use [ApiController] on API controllers.
It's a convenience attribute that enforces API best practices.
```

---

## Q15: Returning Proper Responses

**Question:** Fix this controller to return proper HTTP responses:

```csharp
[HttpPost]
public IActionResult Create(CustomerDto dto)
{
    var customer = _service.Create(dto);
    return Ok(customer); // ❌ Wrong status code for creation!
}

[HttpDelete("{id}")]
public IActionResult Delete(int id)
{
    _service.Delete(id);
    return Ok("Deleted"); // ❌ Wrong!
}
```

**Answer:**
```csharp
[HttpPost]
public IActionResult Create(CustomerDto dto)
{
    var customer = _service.Create(dto);
    // ✅ 201 Created + Location header pointing to the new resource
    return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
}

[HttpDelete("{id}")]
public IActionResult Delete(int id)
{
    var exists = _service.GetById(id);
    if (exists == null) return NotFound();

    _service.Delete(id);
    return NoContent(); // ✅ 204 — action succeeded, no content to return
}
```

```text
CORRECT STATUS CODES PER ACTION:
┌──────────┬──────────────────────────────────────────┐
│ Action   │ Status Code                              │
├──────────┼──────────────────────────────────────────┤
│ GET      │ 200 OK (with data)                       │
│ GET      │ 404 Not Found (resource doesn't exist)   │
│ POST     │ 201 Created (with Location header)       │
│ PUT      │ 204 No Content (updated, no body)        │
│ PATCH    │ 204 No Content (updated, no body)        │
│ DELETE   │ 204 No Content (deleted, no body)        │
│ Any      │ 400 Bad Request (validation failed)      │
│ Any      │ 401 Unauthorized (not authenticated)     │
│ Any      │ 403 Forbidden (not authorized)           │
│ Any      │ 500 Internal Server Error (server crash) │
└──────────┴──────────────────────────────────────────┘
```
