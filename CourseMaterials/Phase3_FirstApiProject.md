# Mastering ASP.NET Core Web API
## PHASE 3 – Creating the First API Project

> **Principal Architect's Note:** Many developers just click "New Project" and start coding without understanding what the template generates. A senior architect understands every generated file, every registered service, and the exact sequence of events from `Program.cs` to the first HTTP request being handled. This phase covers all of that.

---

## 3.1 Creating the Project

### Step 1: Create the Project via CLI

Open PowerShell and run:

```powershell
# Navigate to your course projects directory
cd d:\swaroop\netcoreapi\CourseProjects

# Create the solution
dotnet new sln -n Phase3.FirstApi

# Create the Web API project
dotnet new webapi -n Phase3.FirstApi --framework net9.0

# Add the project to the solution
dotnet sln Phase3.FirstApi.sln add Phase3.FirstApi/Phase3.FirstApi.csproj

# Open in Visual Studio Code
code .
```

### Step 2: OR create via Visual Studio 2022:
1. Open Visual Studio 2022
2. Click **Create a new project**
3. Search for **ASP.NET Core Web API**
4. Click Next
5. Project name: `Phase3.FirstApi`
6. Location: `d:\swaroop\netcoreapi\CourseProjects`
7. Click Next
8. Framework: `.NET 9.0`
9. Authentication: **None**
10. ✅ Configure for HTTPS
11. ✅ Enable OpenAPI Support (Swagger)
12. ✅ Use controllers (not minimal APIs)
13. Click **Create**

---

## 3.2 Project Structure – Every File Explained

```text
Phase3.FirstApi/
├── Properties/
│   └── launchSettings.json        ← Development launch profiles
├── Controllers/
│   └── WeatherForecastController.cs  ← Sample controller
├── appsettings.json               ← Application configuration
├── appsettings.Development.json   ← Development-specific overrides
├── Phase3.FirstApi.csproj         ← Project definition file
├── Program.cs                     ← Application entry point
└── WeatherForecast.cs             ← Sample model
```

---

## 3.3 File: `Phase3.FirstApi.csproj` – Explained Line by Line

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <!-- Sdk="Microsoft.NET.Sdk.Web" tells MSBuild this is a web project.
       It automatically imports the ASP.NET Core framework references. -->

  <PropertyGroup>
    <!-- TargetFramework: Specifies this targets .NET 9 -->
    <TargetFramework>net9.0</TargetFramework>
    
    <!-- Nullable: Enables nullable reference types (C# 8+ feature).
         Enterprise standard: Always enable this to prevent NullReferenceExceptions -->
    <Nullable>enable</Nullable>
    
    <!-- ImplicitUsings: Automatically adds common using statements
         so you don't need to type 'using System;' etc. everywhere -->
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <!-- Microsoft.AspNetCore.OpenApi: Adds OpenAPI (Swagger) support -->
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="9.0.0" />
  </ItemGroup>

</Project>
```

---

## 3.4 File: `Program.cs` – The Application Entry Point

This is the single most important file in an ASP.NET Core 9 application. The entire startup configuration lives here.

```csharp
// ============================================================
// Program.cs – ASP.NET Core 9 Minimal Hosting Model
// This replaced the old Startup.cs from .NET 5 and earlier
// ============================================================

// --- STEP 1: Create the WebApplicationBuilder
// WebApplicationBuilder is a factory that configures the app's services
// and builds the WebApplication (the actual HTTP server).
var builder = WebApplication.CreateBuilder(args);

// --- STEP 2: Register Services (Dependency Injection Container)
// Everything added here becomes available via constructor injection.

// AddControllers() registers:
//   - Controller discovery and routing
//   - Model binding (mapping JSON body to C# objects)
//   - Model validation (DataAnnotations)
//   - Action result formatters (JSON serialization)
builder.Services.AddControllers();

// AddOpenApi() registers the OpenAPI/Swagger services.
// This generates the /openapi/v1.json document and Swagger UI.
builder.Services.AddOpenApi();

// --- STEP 3: Build the WebApplication
// This finalizes the DI container and creates the HTTP server pipeline.
var app = builder.Build();

// --- STEP 4: Configure the Middleware Pipeline
// The ORDER of middleware registration is CRITICAL.
// Each middleware runs in the order it is added here.

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // MapOpenApi() adds the Swagger UI endpoint.
    // We only want this in Development, not Production (security risk).
    app.MapOpenApi();
}

// UseHttpsRedirection() redirects HTTP requests to HTTPS.
// Place early in pipeline so other middleware always sees HTTPS.
app.UseHttpsRedirection();

// UseAuthorization() adds the authorization middleware.
// This checks if the authenticated user has permission to access the endpoint.
// NOTE: UseAuthentication() must come BEFORE UseAuthorization() if you add it.
app.UseAuthorization();

// MapControllers() registers all controller endpoints with the routing system.
// This maps URL patterns (like GET /api/products) to controller action methods.
app.MapControllers();

// --- STEP 5: Run the Application
// This starts the Kestrel web server and begins listening for HTTP requests.
// This line blocks until the app is shut down (Ctrl+C or SIGTERM in Docker).
app.Run();
```

---

## 3.5 File: `appsettings.json` – Application Configuration

```json
{
  // Logging section controls the minimum log level for different categories.
  "Logging": {
    "LogLevel": {
      // "Default": Minimum log level for all categories not specifically configured.
      // Information = Info, Warning, Error, Critical will be logged.
      "Default": "Information",

      // Microsoft.AspNetCore logs are set to Warning to reduce noise.
      // You don't want to see every HTTP request detail from the framework itself.
      "Microsoft.AspNetCore": "Warning"
    }
  },

  // AllowedHosts: Restricts which host headers are allowed.
  // "*" means any host (fine for development).
  // In production, set this to your domain: "api.mybank.com"
  "AllowedHosts": "*"
}
```

### Adding Custom Configuration:
In real applications, we add our own configuration sections:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",

  // Custom connection strings
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=BankingDb;User Id=sa;Password=P@ssw0rd!;TrustServerCertificate=True;",
    "MongoDb": "mongodb://admin:P@ssw0rd123@localhost:27017"
  },

  // Custom application settings
  "JwtSettings": {
    "SecretKey": "ThisIsAVerySecretKey256BitsLong!!ForBankingApp",
    "Issuer": "BankingApi",
    "Audience": "BankingClients",
    "ExpiryMinutes": 60
  }
}
```

---

## 3.6 File: `appsettings.Development.json` – Environment Overrides

ASP.NET Core supports multiple appsettings files. The environment-specific file **overrides** the base file.

```json
{
  // In development, we want more verbose logging to help debug
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

**How Configuration Merging Works:**
```text
appsettings.json  +  appsettings.Development.json  =  Final Config
(base values)        (overrides for Dev)
```

---

## 3.7 File: `Properties/launchSettings.json` – Launch Profiles

This file only exists on the developer's machine. It is NOT deployed to production.

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",

  // iisSettings: Settings for running under IIS Express (Visual Studio default)
  "iisSettings": {
    "windowsAuthentication": false,
    "anonymousAuthentication": true,
    "iisExpress": {
      "applicationUrl": "http://localhost:61234",
      "sslPort": 44389
    }
  },

  // profiles: Named launch configurations
  "profiles": {
    // "http" profile: Runs Kestrel on HTTP only
    "http": {
      "commandName": "Project",           // Run as a .NET project (Kestrel)
      "dotnetRunMessages": true,          // Show dotnet run output
      "launchBrowser": true,              // Open browser on start
      "launchUrl": "openapi/v1.json",     // URL to open (Swagger)
      "applicationUrl": "http://localhost:5000",  // Kestrel listening URL
      "environmentVariables": {
        // ASPNETCORE_ENVIRONMENT tells ASP.NET Core which env to use.
        // This determines which appsettings file is loaded.
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },

    // "https" profile: Runs Kestrel on HTTP + HTTPS
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "openapi/v1.json",
      "applicationUrl": "https://localhost:7000;http://localhost:5000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

---

## 3.8 File: `WeatherForecastController.cs` – Understanding Controllers

```csharp
using Microsoft.AspNetCore.Mvc;

namespace Phase3.FirstApi.Controllers;

// [ApiController] attribute enables API-specific behaviors:
//   1. Automatic HTTP 400 response for model validation errors
//   2. Binding source parameter inference (body, route, query)
//   3. Problem details for error responses (RFC 7807)
[ApiController]

// [Route] defines the URL pattern for this controller.
// "[controller]" is replaced by the controller class name minus "Controller"
// So this becomes "weatherforecast"
// Best practice: prefix with "api/" and version: "api/v1/weatherforecast"
[Route("[controller]")]
public class WeatherForecastController : ControllerBase
// ControllerBase is the base class for API controllers (no View support).
// Use Controller (not ControllerBase) if you need MVC Views.
{
    // private readonly: dependency is injected once, never reassigned.
    // This is the built-in .NET logging interface (abstraction over Serilog, etc.)
    private readonly ILogger<WeatherForecastController> _logger;

    // The sample list of weather summaries (not from a database – just hardcoded)
    private static readonly string[] Summaries = new[]
    {
        "Freezing", "Bracing", "Chilly", "Cool", "Mild",
        "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    };

    // Constructor Injection: ASP.NET Core's DI container automatically injects
    // ILogger<WeatherForecastController> when this controller is instantiated.
    public WeatherForecastController(ILogger<WeatherForecastController> logger)
    {
        _logger = logger;
    }

    // [HttpGet] marks this method to respond to GET requests.
    // The full URL is: GET /weatherforecast
    [HttpGet(Name = "GetWeatherForecast")]
    public IEnumerable<WeatherForecast> Get()
    {
        // Log a message at Information level.
        // In production, this goes to whatever logger is configured (Console, File, Seq, etc.)
        _logger.LogInformation("WeatherForecast GET request received at {Time}", DateTime.UtcNow);

        // Enumerable.Range generates a sequence: 1, 2, 3, 4, 5
        // .Select transforms each number into a WeatherForecast object
        return Enumerable.Range(1, 5).Select(index => new WeatherForecast
        {
            Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            TemperatureC = Random.Shared.Next(-20, 55),
            Summary = Summaries[Random.Shared.Next(Summaries.Length)]
        })
        .ToArray();
    }
}
```

---

## 3.9 Internal Startup Sequence

When you run `dotnet run`, the following happens in order:

```text
┌────────────────────────────────────────────────────────────────────────┐
│                   ASP.NET CORE 9 STARTUP SEQUENCE                      │
│                                                                         │
│  1. Program.cs starts (application entry point)                         │
│                                                                         │
│  2. WebApplication.CreateBuilder(args) is called:                       │
│     a) Loads environment (Development/Production) from env vars         │
│     b) Sets up the Configuration system:                                │
│        - appsettings.json                                               │
│        - appsettings.{Environment}.json                                 │
│        - Environment Variables                                          │
│        - Command-line arguments                                         │
│     c) Sets up the Logging system                                       │
│     d) Initializes the DI Container (IServiceCollection)                │
│                                                                         │
│  3. Services are registered: builder.Services.Add...()                  │
│     The DI container is populated with all service registrations        │
│                                                                         │
│  4. builder.Build() is called:                                          │
│     a) DI container is finalized (no more service registrations)        │
│     b) WebApplication instance is created                               │
│     c) Kestrel HTTP server is configured                                │
│                                                                         │
│  5. Middleware pipeline is configured: app.Use...()                     │
│     Each middleware is added to a linked list/delegate chain            │
│                                                                         │
│  6. app.Run() is called:                                                │
│     a) Kestrel starts listening on configured ports                     │
│     b) Application is ready to accept HTTP requests                     │
│                                                                         │
│  7. For each incoming request:                                          │
│     → Kestrel receives raw bytes                                        │
│     → Parses HTTP request                                               │
│     → Passes HttpContext through the middleware pipeline                │
│     → Routes to the matching controller action                          │
│     → Action method runs                                                │
│     → Response is serialized to JSON                                    │
│     → Sent back through middleware pipeline (in reverse)                │
│     → Kestrel sends bytes back to client                                │
└────────────────────────────────────────────────────────────────────────┘
```

---

## 3.10 Dependency Injection – The Core Mechanism

### Why Does DI Exist?
Without dependency injection, classes create their own dependencies:

```csharp
// BAD: Tightly coupled, impossible to unit test
public class OrderService
{
    private SqlOrderRepository _repo = new SqlOrderRepository(); // Hardcoded!

    public void PlaceOrder(Order order)
    {
        _repo.Save(order); // Can't swap for a mock in tests
    }
}
```

With DI, dependencies are provided externally:

```csharp
// GOOD: Loosely coupled, testable, swappable
public class OrderService
{
    private readonly IOrderRepository _repo;

    public OrderService(IOrderRepository repo)  // Injected, not created here
    {
        _repo = repo;
    }

    public void PlaceOrder(Order order)
    {
        _repo.Save(order);
    }
}
```

### DI Service Lifetimes – Critical Concept:

```text
┌────────────────┬──────────────────────────────────────────────────────────┐
│ Lifetime       │ Behavior                                                  │
├────────────────┼──────────────────────────────────────────────────────────┤
│ Singleton      │ Created once, shared by all requests for app lifetime.    │
│                │ Use for: Configuration, Caching, HttpClient factories     │
│                │ ⚠ NOT safe to inject Scoped/Transient into Singleton      │
├────────────────┼──────────────────────────────────────────────────────────┤
│ Scoped         │ Created once per HTTP request. Shared within that request.│
│                │ Use for: DbContext, Unit of Work, current user context    │
│                │ ✅ The most common lifetime for business services         │
├────────────────┼──────────────────────────────────────────────────────────┤
│ Transient      │ New instance created every time it is requested.          │
│                │ Use for: Lightweight, stateless utilities                 │
│                │ ⚠ Avoid for expensive resources (DbContext, HttpClient)   │
└────────────────┴──────────────────────────────────────────────────────────┘
```

### Registering Services:
```csharp
// In Program.cs
builder.Services.AddSingleton<IEmailConfiguration, EmailConfiguration>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
```

---

## 3.11 Building a Better "Hello Banking" API

Let us replace the weather sample with a more realistic example. Create these files:

### Models/Customer.cs
```csharp
namespace Phase3.FirstApi.Models;

public class Customer
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed property - not stored in DB
    public string FullName => $"{FirstName} {LastName}";
}
```

### DTOs/CustomerDto.cs
```csharp
namespace Phase3.FirstApi.DTOs;

// DTO (Data Transfer Object): What we expose via API.
// NEVER expose your domain entities directly - it's a security and coupling risk.
public class CustomerDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}

// Separate DTO for creating a customer (no Id - server assigns it)
public class CreateCustomerDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
}
```

### Services/ICustomerService.cs
```csharp
using Phase3.FirstApi.DTOs;

namespace Phase3.FirstApi.Services;

// Interface: Defines the contract. The controller only knows this interface,
// not the concrete implementation. This enables testing and future swaps.
public interface ICustomerService
{
    Task<IEnumerable<CustomerDto>> GetAllCustomersAsync();
    Task<CustomerDto?> GetCustomerByIdAsync(int id);
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto);
    Task<bool> DeleteCustomerAsync(int id);
}
```

### Services/CustomerService.cs
```csharp
using Phase3.FirstApi.DTOs;
using Phase3.FirstApi.Models;

namespace Phase3.FirstApi.Services;

// This is the in-memory implementation. In later phases, this will
// use a real repository backed by SQL Server via EF Core.
public class CustomerService : ICustomerService
{
    // In-memory store (simulating a database)
    // static so it persists across multiple requests in this phase.
    private static readonly List<Customer> _customers = new()
    {
        new Customer { Id = 1, FirstName = "Rajesh", LastName = "Kumar",
            Email = "rajesh@example.com", PhoneNumber = "9876543210",
            DateOfBirth = new DateTime(1985, 5, 20) },
        new Customer { Id = 2, FirstName = "Priya", LastName = "Sharma",
            Email = "priya@example.com", PhoneNumber = "9823456789",
            DateOfBirth = new DateTime(1990, 8, 15) }
    };

    private static int _nextId = 3;

    private readonly ILogger<CustomerService> _logger;

    public CustomerService(ILogger<CustomerService> logger)
    {
        _logger = logger;
    }

    public Task<IEnumerable<CustomerDto>> GetAllCustomersAsync()
    {
        _logger.LogInformation("Retrieving all customers. Total: {Count}", _customers.Count);

        // Map domain model → DTO.
        // In later phases, we use AutoMapper for this.
        var dtos = _customers.Select(c => MapToDto(c));
        return Task.FromResult(dtos);
    }

    public Task<CustomerDto?> GetCustomerByIdAsync(int id)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);

        if (customer is null)
        {
            _logger.LogWarning("Customer with Id {CustomerId} not found", id);
            return Task.FromResult<CustomerDto?>(null);
        }

        return Task.FromResult<CustomerDto?>(MapToDto(customer));
    }

    public Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Id = _nextId++,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            PhoneNumber = dto.PhoneNumber,
            DateOfBirth = dto.DateOfBirth,
            CreatedAt = DateTime.UtcNow
        };

        _customers.Add(customer);
        _logger.LogInformation("Customer created successfully. Id: {CustomerId}", customer.Id);

        return Task.FromResult(MapToDto(customer));
    }

    public Task<bool> DeleteCustomerAsync(int id)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);

        if (customer is null)
            return Task.FromResult(false);

        _customers.Remove(customer);
        _logger.LogInformation("Customer with Id {CustomerId} deleted", id);
        return Task.FromResult(true);
    }

    // Private mapping method. In production, use AutoMapper.
    private static CustomerDto MapToDto(Customer c) => new CustomerDto
    {
        Id = c.Id,
        FullName = c.FullName,
        Email = c.Email,
        PhoneNumber = c.PhoneNumber
    };
}
```

### Controllers/CustomersController.cs
```csharp
using Microsoft.AspNetCore.Mvc;
using Phase3.FirstApi.DTOs;
using Phase3.FirstApi.Services;

namespace Phase3.FirstApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]   // → api/v1/customers
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomersController> _logger;

    // Constructor injection: DI container provides the service.
    public CustomersController(ICustomerService customerService,
                               ILogger<CustomersController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    // GET api/v1/customers
    // Returns all customers.
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCustomers()
    {
        var customers = await _customerService.GetAllCustomersAsync();
        return Ok(customers);   // 200 OK with JSON body
    }

    // GET api/v1/customers/1
    // Returns single customer by Id.
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCustomerById([FromRoute] int id)
    {
        // [FromRoute] explicitly states this value comes from the URL route.
        var customer = await _customerService.GetCustomerByIdAsync(id);

        if (customer is null)
            return NotFound(new { Message = $"Customer with Id {id} was not found." });

        return Ok(customer);
    }

    // POST api/v1/customers
    // Creates a new customer.
    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerDto dto)
    {
        // [FromBody] means parse the JSON request body into CreateCustomerDto.
        // Model validation runs automatically because of [ApiController].
        // If the model is invalid, a 400 response is returned before reaching here.

        var created = await _customerService.CreateCustomerAsync(dto);

        // CreatedAtAction returns 201 Created with a Location header pointing
        // to the GET endpoint for the newly created resource.
        // This is the correct REST pattern for POST.
        return CreatedAtAction(
            nameof(GetCustomerById),            // Action name
            new { id = created.Id },            // Route values
            created);                           // Response body
    }

    // DELETE api/v1/customers/1
    // Deletes a customer.
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCustomer([FromRoute] int id)
    {
        var deleted = await _customerService.DeleteCustomerAsync(id);

        if (!deleted)
            return NotFound(new { Message = $"Customer with Id {id} was not found." });

        return NoContent();   // 204 No Content - standard response for successful DELETE
    }
}
```

### Updated Program.cs
```csharp
using Phase3.FirstApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Register application services
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register our custom service with Scoped lifetime.
// Scoped = one instance per HTTP request.
builder.Services.AddScoped<ICustomerService, CustomerService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Adds the Swagger UI at /swagger
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Banking API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

---

## 3.12 Request/Response Flow for `GET api/v1/customers/1`

```text
Client (Browser/Postman)
        │
        │  GET https://localhost:7000/api/v1/customers/1
        │  Headers: Accept: application/json
        ▼
Kestrel (HTTP Server)
        │  Receives raw TCP bytes, parses HTTP request
        ▼
Exception Handling Middleware (if added)
        ▼
HTTPS Redirection Middleware
        ▼
Routing Middleware
        │  Matches "api/v1/customers/1" → CustomersController.GetCustomerById
        ▼
Authorization Middleware (checks policies/roles)
        ▼
Controller Instantiation
        │  DI Container creates CustomersController
        │  Injects ICustomerService (CustomerService) and ILogger
        ▼
Model Binding
        │  Extracts "1" from route → int id = 1
        ▼
Action Method: GetCustomerById(1)
        │
        ▼
CustomerService.GetCustomerByIdAsync(1)
        │  Finds Customer with Id=1 in list
        │  Maps to CustomerDto
        ▼
Returns CustomerDto to controller
        │
        ▼
Controller: return Ok(customer);
        │  ActionResult<CustomerDto> created
        ▼
Response Formatting
        │  Serializes CustomerDto → JSON string
        ▼
HTTP Response: 200 OK
        │  Body: { "id": 1, "fullName": "Rajesh Kumar", ... }
        ▼
Kestrel sends HTTP response bytes
        │
        ▼
Client receives 200 OK with JSON body
```

---

## 3.13 Running and Testing the API

```powershell
# Run the application
cd d:\swaroop\netcoreapi\CourseProjects\Phase3.FirstApi
dotnet run

# The API is now running at:
# https://localhost:7000/swagger (Swagger UI)
# http://localhost:5000
```

**Test with .http file (VS Code REST Client extension):**

Create `requests.http` in the project root:
```http
### Get all customers
GET https://localhost:7000/api/v1/customers
Accept: application/json

### Get customer by Id
GET https://localhost:7000/api/v1/customers/1
Accept: application/json

### Create a new customer
POST https://localhost:7000/api/v1/customers
Content-Type: application/json

{
  "firstName": "Amit",
  "lastName": "Patel",
  "email": "amit.patel@example.com",
  "phoneNumber": "9988776655",
  "dateOfBirth": "1992-03-10"
}

### Delete customer
DELETE https://localhost:7000/api/v1/customers/1
```

---

## 3.14 Performance Considerations

- Use `async/await` for all I/O operations (database calls, HTTP calls). Synchronous I/O blocks the thread pool thread – catastrophic for high-traffic APIs.
- Use `IActionResult` return types and `async Task<IActionResult>` method signatures.
- **Never** use `.Result` or `.Wait()` on async operations inside a controller – this causes thread pool starvation.

---

## 3.15 Security Considerations

- Never expose domain entities directly – always use DTOs. Entities may contain sensitive fields (passwords, PINs) that could be serialized.
- Return `404 Not Found` instead of `403 Forbidden` when hiding the existence of records from unauthorized users (security through obscurity for sensitive resources).
- Always use `[ApiController]` – it prevents you from forgetting input validation.

---

## 3.16 Common Mistakes

| Mistake | Problem | Fix |
|---|---|---|
| Returning entity from controller | Exposes internal fields, tight coupling | Always return DTOs |
| Using `.Result` on Tasks | Thread pool starvation | Use `await` |
| Not using interfaces for services | Cannot unit test | Program to interfaces |
| Putting business logic in controllers | Fat controllers, untestable | Move to Service layer |
| Registering DbContext as Singleton | EF Core is NOT thread-safe | Register as Scoped |

---

## 3.17 Interview Questions (Phase 3)

**Beginner:**
1. What does `[ApiController]` attribute do?
2. What is the difference between `Ok()`, `NotFound()`, and `Created()` action results?
3. What is `Program.cs` responsible for in ASP.NET Core?

**Intermediate:**
1. What is the difference between `[FromBody]`, `[FromRoute]`, `[FromQuery]`, and `[FromHeader]`?
2. Explain the DI service lifetimes: Singleton, Scoped, Transient. When would you use each?
3. Why should we use DTOs instead of returning domain entities from controllers?

**Senior/Architect:**
1. Explain the ASP.NET Core request pipeline and the role of middleware. What happens if middleware does not call `next()`?
2. How would you structure a large controller-based API to avoid "fat controllers"? Walk me through the Controller → Service → Repository pattern.
3. What are the security implications of exposing EF Core entities directly from API controllers?

---

## 3.18 Practical Exercise

1. Add a `PUT api/v1/customers/{id}` endpoint to update a customer's phone number.
2. Add a `UpdateCustomerDto` with only phone number and email fields.
3. Add the `UpdateCustomerAsync(int id, UpdateCustomerDto dto)` method to the service.
4. Test all 5 endpoints using the `.http` file or Postman.

---

> Phase 3 Complete. Continue to Phase 4.
