# Mastering ASP.NET Core Web API
## PHASE 16 – Logging & Monitoring: Observability for Production Banking Systems

> **Principal Architect's Note:** In production banking, you cannot attach a debugger. Logging and monitoring are your eyes and ears. A well-observable system can diagnose a payment failure in 2 minutes. A poorly observable system becomes a 6-hour firefight. This phase covers structured logging, distributed tracing, and real-time alerting as implemented in enterprise banking platforms.

---

## 16.1 The Three Pillars of Observability

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                    THE THREE PILLARS OF OBSERVABILITY                         │
│                                                                               │
│  ┌──────────────┐  ┌──────────────────────┐  ┌──────────────────────────┐   │
│  │    LOGS      │  │       METRICS        │  │        TRACES            │   │
│  │              │  │                      │  │                          │   │
│  │ "What        │  │ "How many?"          │  │ "How did this request    │   │
│  │  happened?"  │  │ "How fast?"          │  │  flow through the        │   │
│  │              │  │ "How many errors?"   │  │  system?"                │   │
│  │ Serilog      │  │                      │  │                          │   │
│  │ → Seq        │  │ Prometheus           │  │ OpenTelemetry            │   │
│  │ → Elasticsearch│ │ → Grafana          │  │ → Jaeger / Zipkin        │   │
│  └──────────────┘  └──────────────────────┘  └──────────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

## 16.2 Structured Logging with Serilog

### Why Structured Logging?
```csharp
// ❌ Unstructured: Hard to search in Elasticsearch or Seq
_logger.LogInformation("Customer 101 deposited 5000 to account ACC-000001");

// ✅ Structured: Each property is indexed and searchable
_logger.LogInformation(
    "Deposit processed. CustomerId={CustomerId}, Account={AccountNumber}, Amount={Amount}",
    customerId, accountNumber, amount);
// → In Seq/Elasticsearch, you can query: Account = "ACC-000001" AND Amount > 1000
```

### Installing Serilog:
```powershell
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package Serilog.Sinks.File
dotnet add package Serilog.Sinks.Seq
dotnet add package Serilog.Enrichers.Environment
dotnet add package Serilog.Enrichers.Thread
dotnet add package Serilog.Enrichers.Process
```

### Serilog Configuration (appsettings.json):
```json
{
  "Serilog": {
    "Using": ["Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Sinks.Seq"],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} - {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "Logs/banking-api-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "outputTemplate": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "Seq",
        "Args": {
          "serverUrl": "http://localhost:5341",
          "apiKey": ""
        }
      }
    ],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId", "WithProcessId"]
  }
}
```

### Program.cs – Serilog Setup:
```csharp
using Serilog;

// IMPORTANT: Serilog must be configured BEFORE builder.Build()
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Application", "BankingApi")
    .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
    .CreateLogger();

builder.Host.UseSerilog();

// Log unhandled startup exceptions
try
{
    var app = builder.Build();
    // ... configure middleware ...
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application startup failed.");
}
finally
{
    Log.CloseAndFlush();  // Ensure all logs are written before exit
}
```

---

## 16.3 Correlation IDs – Tracing a Request Across Services

Every request gets a unique correlation ID. This ID is propagated to all downstream services, logs, and DB operations so you can trace a single user request across the entire system.

```csharp
// BankingCA.Api/Middleware/CorrelationIdMiddleware.cs
using Serilog.Context;

namespace BankingCA.Api.Middleware;

public class CorrelationIdMiddleware
{
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        // Use existing correlation ID from client, or generate a new one
        var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault()
                            ?? Guid.NewGuid().ToString();

        // Add to response headers so client can correlate
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeader] = correlationId;
            return Task.CompletedTask;
        });

        // Push to Serilog's LogContext – enriches ALL subsequent log entries in this request
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }
}

// Register in Program.cs:
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} → {StatusCode} in {Elapsed:0.0000}ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost",  httpContext.Request.Host.Value);
        diagnosticContext.Set("UserAgent",    httpContext.Request.Headers["User-Agent"].ToString());
        diagnosticContext.Set("UserId",       httpContext.User.FindFirst("sub")?.Value);
    };
});
```

---

## 16.4 Global Exception Middleware

```csharp
// BankingCA.Api/Middleware/GlobalExceptionMiddleware.cs
using BankingCA.Domain.Exceptions;
using FluentValidation;
using Serilog;
using System.Text.Json;

namespace BankingCA.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly ILogger Logger = Log.ForContext<GlobalExceptionMiddleware>();

    public GlobalExceptionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            // FluentValidation failed → 400 Bad Request
            Logger.Warning("Validation failed: {Errors}",
                string.Join(", ", ex.Errors.Select(e => e.ErrorMessage)));

            context.Response.StatusCode  = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";

            var response = new
            {
                Type   = "ValidationError",
                Title  = "One or more validation errors occurred.",
                Errors = ex.Errors.GroupBy(e => e.PropertyName).ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray())
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (DomainException ex)
        {
            // Business rule violation → 422 Unprocessable Entity
            Logger.Warning("Domain rule violation: {Message}", ex.Message);

            context.Response.StatusCode  = StatusCodes.Status422UnprocessableEntity;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                Type    = "DomainError",
                Message = ex.Message
            }));
        }
        catch (KeyNotFoundException ex)
        {
            // Resource not found → 404
            Logger.Warning("Resource not found: {Message}", ex.Message);

            context.Response.StatusCode  = StatusCodes.Status404NotFound;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                Type    = "NotFound",
                Message = ex.Message
            }));
        }
        catch (UnauthorizedAccessException ex)
        {
            Logger.Warning("Unauthorized access: {Message}", ex.Message);

            context.Response.StatusCode  = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                Type    = "Forbidden",
                Message = "You do not have permission to perform this operation."
            }));
        }
        catch (Exception ex)
        {
            // Unexpected error → 500 Internal Server Error
            // Log full exception with stack trace
            Logger.Error(ex, "Unhandled exception occurred.");

            context.Response.StatusCode  = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            // NEVER expose internal details to client in production!
            var errorId = Guid.NewGuid().ToString();
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                Type    = "InternalServerError",
                Message = "An unexpected error occurred. Please contact support.",
                ErrorId = errorId  // Give the user a reference ID for support ticket
            }));
        }
    }
}
```

---

## 16.5 Logging Best Practices in Code

```csharp
public class TransferCommandHandler
    : IRequestHandler<TransferCommand, Result>
{
    private readonly ILogger<TransferCommandHandler> _logger;

    // ─── LOG LEVELS ────────────────────────────────────────────────────────
    // VERBOSE:  Extremely detailed, disabled in production
    // DEBUG:    Diagnostic info, disabled in production
    // INFORMATION: Normal business flow events
    // WARNING:  Unusual but expected situations
    // ERROR:    Failures that need investigation
    // FATAL:    System cannot continue

    public async Task<Result> Handle(TransferCommand request, CancellationToken ct)
    {
        // ✅ Information: Normal business flow – key entities and amounts
        _logger.LogInformation(
            "Transfer initiated. From={FromAccount}, To={ToAccount}, Amount={Amount:C}, By={UserId}",
            request.FromAccountNumber, request.ToAccountNumber, request.Amount, request.UserId);

        var fromAccount = await _accountRepository.GetByNumberAsync(request.FromAccountNumber, ct);

        if (fromAccount is null)
        {
            // ✅ Warning: Expected business failure – log key identifiers
            _logger.LogWarning(
                "Transfer failed - source account not found. AccountNumber={AccountNumber}",
                request.FromAccountNumber);
            return Result.Failure("Source account not found.");
        }

        if (fromAccount.Balance.Amount < request.Amount)
        {
            // ✅ Warning: Business rule violation – include relevant financial data
            _logger.LogWarning(
                "Transfer failed - insufficient funds. Account={AccountNumber}, Balance={Balance:C}, Requested={Amount:C}",
                fromAccount.AccountNumber, fromAccount.Balance.Amount, request.Amount);
            return Result.Failure("Insufficient funds.");
        }

        try
        {
            // ... perform transfer ...

            // ✅ Information: Successful completion with key reference
            _logger.LogInformation(
                "Transfer completed successfully. Reference={TransactionReference}, Amount={Amount:C}",
                txnRef, request.Amount);

            return Result.Success();
        }
        catch (Exception ex)
        {
            // ✅ Error: Unexpected failure – full context for diagnosis
            _logger.LogError(ex,
                "Transfer failed unexpectedly. From={From}, To={To}, Amount={Amount}",
                request.FromAccountNumber, request.ToAccountNumber, request.Amount);
            throw;
        }
    }
}

// ─── LOG SCOPES – Add context to a group of log statements ────────────────
using (_logger.BeginScope(new Dictionary<string, object>
{
    ["TransactionReference"] = txnRef,
    ["CustomerId"]           = customerId
}))
{
    // All logs within this scope automatically include TransactionReference and CustomerId
    _logger.LogInformation("Checking fraud rules...");
    _logger.LogInformation("Fraud check passed.");
    _logger.LogInformation("Sending SMS notification...");
}

// ─── LOG TEMPLATES – Always use templates, never string interpolation ──────
// ❌ BAD: String interpolation – cannot be parsed as structured data
_logger.LogInformation($"Customer {customerId} created");

// ✅ GOOD: Template – CustomerId is a searchable property in Seq/Elasticsearch
_logger.LogInformation("Customer created. CustomerId={CustomerId}", customerId);
```

---

## 16.6 Health Checks – Detailed Implementation

```csharp
// Custom health check: verifies DB can execute a query, not just connect
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly BankingDbContext _context;

    public DatabaseHealthCheck(BankingDbContext context) => _context = context;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // Simple probe query – fails if DB or EF Core has issues
            await _context.Customers
                .AsNoTracking()
                .AnyAsync(cancellationToken);

            return HealthCheckResult.Healthy("SQL Server is responding.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SQL Server is not responding.", ex,
                data: new Dictionary<string, object>
                {
                    { "server", _context.Database.GetDbConnection().DataSource ?? "unknown" },
                    { "timestamp", DateTime.UtcNow }
                });
        }
    }
}

// Custom health check: verifies RabbitMQ connection
public class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IBus _bus;

    public RabbitMqHealthCheck(IBus bus) => _bus = bus;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // MassTransit bus exposes its connection state
            return Task.FromResult(_bus.CheckHealth().Status == BusHealthStatus.Healthy
                ? HealthCheckResult.Healthy("RabbitMQ is connected.")
                : HealthCheckResult.Degraded("RabbitMQ is degraded."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ is not reachable.", ex));
        }
    }
}

// Registration:
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "critical", "db" })
    .AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: new[] { "messaging" })
    .AddRedis(redisConnectionString, name: "redis", tags: new[] { "cache" });
```

---

## 16.7 Application Performance Monitoring (APM) with OpenTelemetry

```powershell
dotnet add package OpenTelemetry.Sdk
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Instrumentation.HttpClient
dotnet add package OpenTelemetry.Instrumentation.SqlClient
dotnet add package OpenTelemetry.Exporter.Jaeger
```

```csharp
// Distributed tracing with OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing
            .SetResourceBuilder(ResourceBuilder.CreateDefault()
                .AddService("BankingApi", serviceVersion: "1.0.0")
                .AddAttributes(new Dictionary<string, object>
                {
                    ["environment"] = builder.Environment.EnvironmentName
                }))
            .AddAspNetCoreInstrumentation(options =>
            {
                options.RecordException = true;
                // Don't trace health check endpoints
                options.Filter = req => !req.Request.Path.StartsWithSegments("/health");
            })
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation(options => options.SetDbStatementForText = true)
            .AddSource("BankingApi.*")  // Capture custom activity sources
            .AddJaegerExporter(options =>
            {
                options.AgentHost = "localhost";
                options.AgentPort = 6831;
            });
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddRuntimeInstrumentation()
            .AddPrometheusExporter();
    });

// Expose Prometheus metrics endpoint:
app.MapPrometheusScrapingEndpoint("/metrics");
```

### Custom Activity (Span) for business operations:
```csharp
using System.Diagnostics;

public class TransferCommandHandler : IRequestHandler<TransferCommand, Result>
{
    private static readonly ActivitySource ActivitySource = new("BankingApi.Transfers");

    public async Task<Result> Handle(TransferCommand request, CancellationToken ct)
    {
        // Create a custom span for this business operation
        using var activity = ActivitySource.StartActivity("Transfer", ActivityKind.Internal);

        activity?.SetTag("transfer.from_account", request.FromAccountNumber);
        activity?.SetTag("transfer.to_account", request.ToAccountNumber);
        activity?.SetTag("transfer.amount", request.Amount);

        try
        {
            // ... perform transfer ...

            activity?.SetTag("transfer.reference", txnRef);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return Result.Success();
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.RecordException(ex);
            throw;
        }
    }
}
```

---

## 16.8 Alerting and Dashboards

### Sample Prometheus Alert Rules (alert.rules.yml):
```yaml
groups:
  - name: banking-api-alerts
    rules:
      # Alert if error rate exceeds 1% over 5 minutes
      - alert: HighErrorRate
        expr: |
          rate(http_server_requests_seconds_count{status=~"5.."}[5m])
          /
          rate(http_server_requests_seconds_count[5m]) > 0.01
        for: 2m
        labels:
          severity: critical
          team: platform
        annotations:
          summary: "Banking API error rate > 1%"
          description: "Error rate is {{ $value | humanizePercentage }} over the last 5 minutes."

      # Alert if p95 latency exceeds 500ms
      - alert: HighLatency
        expr: |
          histogram_quantile(0.95, rate(http_server_requests_seconds_bucket[5m])) > 0.5
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "Banking API p95 latency > 500ms"
          description: "p95 latency is {{ $value | humanizeDuration }}"

      # Alert on database connection pool exhaustion
      - alert: DatabaseConnectionPoolLow
        expr: sqlserver_connection_pool_available < 10
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "SQL Server connection pool nearly exhausted"
```

### Key Banking Metrics to Monitor:
```text
BANKING API METRICS DASHBOARD:

┌─────────────────────────────────────────────────────────────────┐
│  SLO: 99.9% uptime │ p95 < 300ms │ Error rate < 0.1%           │
├────────────────────┬────────────────────────────────────────────┤
│ REQUEST RATE       │ 1,234 req/s                                 │
│ ERROR RATE         │ 0.02%  ████████░░░░░░░ (target: < 0.1%)   │
│ P50 LATENCY        │ 45ms                                       │
│ P95 LATENCY        │ 189ms  ████████░░░░░ (target: < 300ms)    │
│ P99 LATENCY        │ 412ms                                      │
├────────────────────┼────────────────────────────────────────────┤
│ TRANSFERS/MIN      │ 3,421                                       │
│ FAILED TRANSFERS   │ 2 (0.06%)                                  │
│ LARGE TXN FLAGS    │ 7 (fraud review queue)                     │
├────────────────────┼────────────────────────────────────────────┤
│ DB POOL (SQL)      │ 45/100 connections used                    │
│ REDIS HIT RATE     │ 94.2%                                      │
│ RABBITMQ QUEUE     │ 23 messages pending                        │
│ DLQ MESSAGES       │ 0 ✅ (alert if > 0)                        │
└────────────────────┴────────────────────────────────────────────┘
```

---

## 16.9 Audit Logging for Compliance

Banking regulations (RBI, GDPR, PCI-DSS) require comprehensive audit trails.

```csharp
// BankingCA.Application/Behaviors/AuditBehavior.cs
// Pipeline behavior that automatically logs all commands to MongoDB audit log

public class AuditBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IAuditLogRepository _auditLog;
    private readonly ICurrentUserService _currentUser;

    public AuditBehavior(IAuditLogRepository auditLog, ICurrentUserService currentUser)
    {
        _auditLog    = auditLog;
        _currentUser = currentUser;
    }

    public async Task<TResponse> Handle(TRequest request,
                                         RequestHandlerDelegate<TResponse> next,
                                         CancellationToken cancellationToken)
    {
        // Only audit commands, not queries
        if (!typeof(TRequest).Name.EndsWith("Command"))
            return await next();

        var response = await next();

        // Log after successful execution
        await _auditLog.InsertAsync(new AuditLog
        {
            EntityType  = typeof(TRequest).Name.Replace("Command", ""),
            EntityId    = ExtractEntityId(request),
            Action      = typeof(TRequest).Name,
            PerformedBy = _currentUser.UserId ?? "system",
            IpAddress   = _currentUser.IpAddress,
            NewValues   = System.Text.Json.JsonSerializer.Serialize(request),
            Timestamp   = DateTime.UtcNow
        }, cancellationToken);

        return response;
    }

    private static string ExtractEntityId(TRequest request)
    {
        // Try to get Id from common properties using reflection
        var idProperty = typeof(TRequest).GetProperty("Id")
                      ?? typeof(TRequest).GetProperty("AccountNumber")
                      ?? typeof(TRequest).GetProperty("CustomerId");

        return idProperty?.GetValue(request)?.ToString() ?? "N/A";
    }
}
```

---

## 16.10 Interview Questions (Phase 16)

**Beginner:**
1. What is structured logging and why is it better than plain text logging?
2. What are the log levels and when should each be used?
3. What is a health check endpoint and why is it important in production?

**Intermediate:**
1. What is a Correlation ID and how does it help diagnose issues in distributed systems?
2. What is the difference between logs, metrics, and traces (the three pillars of observability)?
3. How do you prevent sensitive information (like customer PAN or password) from appearing in logs?

**Senior/Architect:**
1. How would you implement centralized log aggregation for 10 microservices? (ELK Stack vs Seq vs Datadog)
2. Design a real-time alerting system for detecting anomalous banking transactions. What metrics would you monitor?
3. Explain the Outbox Pattern for audit logging. How do you ensure no audit log is ever missed, even if MongoDB is temporarily down?

---

> Phase 16 Complete. Continue to Phase 17.
