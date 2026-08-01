# Phase 19: Enterprise Capstone System — Q&A Practice

> **Focus:** Architecture Synthesis, Architectural Trade-offs, Production Readiness, System Resilience.

---

## Q1: Architectural Decision Record (ADR)

**Question:** What is an ADR and how do enterprise teams document architectural choices?

**Answer:**

```text
ADR TEMPLATE:
┌────────────────────────────────────────────────────────┐
│ ADR 005: Use MediatR and CQRS for Banking Application │
├────────────────────────────────────────────────────────┤
│ Status: Approved                                       │
│ Date: 2026-08-01                                       │
│                                                        │
│ Context:                                               │
│ The application needs clean separation between write   │
│ business logic and complex read views.                 │
│                                                        │
│ Decision:                                              │
│ We will implement CQRS using MediatR pipeline.         │
│                                                        │
│ Consequences:                                          │
│ Positive: Highly testable, clear separation of concerns│
│ Negative: Slight learning curve, additional classes.   │
└────────────────────────────────────────────────────────┘
```

---

## Q2: Resilience Patterns (Polly)

**Question:** How do you implement Circuit Breaker and Retry policies using Polly in ASP.NET Core for downstream HTTP calls?

**Answer:**

```csharp
// Program.cs
builder.Services.AddHttpClient("PaymentGateway", client =>
{
    client.BaseAddress = new Uri("https://payment.partner.com/");
})
.AddTransientHttpErrorPolicy(policyBuilder =>
    policyBuilder.WaitAndRetryAsync(3, retryAttempt =>
        TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)))) // Exponential Backoff: 2s, 4s, 8s
.AddTransientHttpErrorPolicy(policyBuilder =>
    policyBuilder.CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(30))); // Break circuit for 30s after 5 failures
```

```text
CIRCUIT BREAKER STATES:
┌────────────────────────────────────────────────────────┐
│ CLOSED (Normal Operations — All calls allowed)          │
│   │                                                    │
│   │ 5 Consecutive Failures                             │
│   ▼                                                    │
│ OPEN (Circuit Broken — Fast Fail without calling downstream)
│   │                                                    │
│   │ 30 Seconds Elapsed                                 │
│   ▼                                                    │
│ HALF-OPEN (Test call allowed)                          │
│   ├── Success ──→ CLOSED                               │
│   └── Failure ──→ OPEN                                 │
└────────────────────────────────────────────────────────┘
```
