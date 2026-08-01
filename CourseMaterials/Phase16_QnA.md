# Phase 16: Logging & Monitoring — Q&A Practice

> **Focus:** Serilog structured logging, Correlation ID, OpenTelemetry, Health Checks.

---

## Q1: Structured Logging vs Unstructured Logging

**Question:** Why is Structured Logging (Serilog) essential for microservices log aggregators like Seq, Elasticsearch, or Datadog?

**Answer:**

```csharp
// ❌ UNSTRUCTURED LOGGING (String Formatting)
_logger.LogInformation($"Processed payment of {amount} for customer {customerId}");
// Log Output: "Processed payment of 500 for customer 1042"
// Searching in Elasticsearch requires slow REGEX or full-text search!

// ✅ STRUCTURED LOGGING (Serilog)
_logger.LogInformation("Processed payment of {Amount} for customer {CustomerId}", amount, customerId);
// Log Output: JSON Payload
// {
//   "@t": "2026-08-01T15:00:00Z",
//   "@mt": "Processed payment of {Amount} for customer {CustomerId}",
//   "Amount": 500,
//   "CustomerId": 1042
// }
// Searching in Seq / Kibana: Amount > 1000 AND CustomerId = 1042 (Instant indexed search!)
```

---

## Q2: Correlation ID Middleware

**Question:** Why do we need Correlation IDs in a microservices system, and how do we propagate them?

**Answer:**

```text
CORRELATION ID PROPAGATION:
┌──────────┐   Header: X-Correlation-ID: abc-123   ┌───────────────┐
│ Client   │ ────────────────────────────────────→ │ API Gateway   │
└──────────┘                                       └───────┬───────┘
                                                           │
                                                           ▼
┌───────────────┐  Header: X-Correlation-ID: abc-123  ┌───────────────┐
│ Order Service │ ←────────────────────────────────── │ Auth Service  │
└───────┬───────┘                                     └───────────────┘
        │
        ▼
┌───────────────┐
│ Payment Svc   │
└───────────────┘

When an error occurs in Payment Service, searching "abc-123" in Seq shows the COMPLETE trace across Gateway -> Auth -> Order -> Payment!
```

---

## Q3: Health Checks Setup

**Question:** How do you configure Health Checks in ASP.NET Core for database and Redis status?

**Answer:**

```csharp
// Program.cs
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!, name: "sql_db")
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, name: "redis_cache");

var app = builder.Build();

// Expose health check endpoint
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```
