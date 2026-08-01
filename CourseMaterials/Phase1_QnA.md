# Phase 1: ASP.NET Core Fundamentals — Q&A Practice

> **Format:** Each question includes code/scenario → Answer with explanation and diagram where applicable.
> **Focus:** .NET Core API concepts only.

---

## Q1: REST Constraint Identification

**Question:** Your team built an API where the server stores user session data in memory between requests. Which REST constraint does this violate, and what's the real-world consequence?

**Answer:**
This violates the **Statelessness** constraint.

```text
❌ STATEFUL API (Your team's approach):
┌──────────┐      Request 1 → Login         ┌──────────────┐
│  Client   │ ──────────────────────────────→ │  Server A    │
│           │      "Session stored in         │  session={   │
│           │       Server A memory"          │   user: john │
│           │                                 │  }           │
│           │      Request 2 → Get Account    └──────────────┘
│           │ ──────────────────────────────→ ┌──────────────┐
│           │      LOAD BALANCED TO           │  Server B    │
│           │      DIFFERENT SERVER!          │  session={}  │
│           │                                 │  ❌ WHO ARE  │
│           │      Response: 401 Unauthorized  │  YOU??       │
└──────────┘                                  └──────────────┘

✅ STATELESS API (Correct approach):
┌──────────┐     Every request carries JWT    ┌──────────────┐
│  Client   │ ──────────────────────────────→ │  ANY Server  │
│           │     Authorization: Bearer xxx   │  Validates   │
│           │                                 │  token ✅     │
└──────────┘                                  └──────────────┘
```

**Consequence:** In production with load balancers (multiple servers), session-based APIs break because Request 2 might hit a different server that has no session. JWT tokens solve this — every request is self-contained.

---

## Q2: HTTP Method Selection

**Question:** What's wrong with this API design?

```csharp
[HttpGet("api/accounts/delete/{id}")]
public IActionResult DeleteAccount(int id)
{
    _service.DeleteAccount(id);
    return Ok("Deleted");
}
```

**Answer:**
Using `GET` for a delete operation violates REST principles:

1. **`GET` must be a safe method** — it should never modify server state
2. **Web crawlers and pre-fetch** — browsers, CDNs, and search engines may pre-fetch GET URLs, accidentally deleting data!
3. **Caching** — GET responses can be cached by proxies, meaning the delete might never reach the server

```csharp
// ✅ Correct approach
[HttpDelete("api/accounts/{id}")]
public IActionResult DeleteAccount(int id)
{
    _service.DeleteAccount(id);
    return NoContent(); // 204 — deleted, no content to return
}
```

```text
HTTP METHOD → PURPOSE MAPPING:
┌────────────┬──────────────────────────┬────────────┬────────────┐
│ Method     │ Purpose                  │ Safe?      │ Idempotent?│
├────────────┼──────────────────────────┼────────────┼────────────┤
│ GET        │ Read a resource          │ ✅ Yes     │ ✅ Yes     │
│ POST       │ Create a resource        │ ❌ No      │ ❌ No      │
│ PUT        │ Replace entire resource  │ ❌ No      │ ✅ Yes     │
│ PATCH      │ Partial update           │ ❌ No      │ ❌ No      │
│ DELETE     │ Remove a resource        │ ❌ No      │ ✅ Yes     │
│ HEAD       │ Same as GET, no body     │ ✅ Yes     │ ✅ Yes     │
│ OPTIONS    │ Check allowed methods    │ ✅ Yes     │ ✅ Yes     │
└────────────┴──────────────────────────┴────────────┴────────────┘
```

---

## Q3: Idempotency Trap

**Question:** A banking API processes fund transfers. The client sends this request, but the network times out before receiving a response. The client retries the same request. What happens?

```http
POST /api/transfers
{
    "fromAccount": "ACC001",
    "toAccount": "ACC002",
    "amount": 5000
}
```

**Answer:**
The transfer might execute **twice** — deducting ₹10,000 instead of ₹5,000! `POST` is **not idempotent**.

**Fix — Use an Idempotency Key:**
```csharp
[HttpPost("api/transfers")]
public async Task<IActionResult> Transfer(
    [FromBody] TransferRequest request,
    [FromHeader(Name = "Idempotency-Key")] string idempotencyKey)
{
    // Check if this key was already processed
    var existing = await _cache.GetAsync(idempotencyKey);
    if (existing != null)
        return Ok(existing); // Return cached result, don't re-process

    var result = await _transferService.ExecuteTransfer(request);

    // Store result with this key (expire after 24 hours)
    await _cache.SetAsync(idempotencyKey, result, TimeSpan.FromHours(24));

    return CreatedAtAction(nameof(GetTransfer), new { id = result.Id }, result);
}
```

```text
CLIENT RETRY WITH IDEMPOTENCY KEY:
┌──────────┐     POST + Key: "abc-123"    ┌──────────────┐
│  Client   │ ───────────────────────────→ │   Server     │
│           │     ❌ TIMEOUT               │ Executes ✅   │
│           │                              │ Stores result │
│           │     RETRY same Key: "abc-123"│ with key      │
│           │ ───────────────────────────→ │              │
│           │ ←─── Returns cached result   │ Key exists!  │
│           │      (NO double execution)   │ Return cache │
└──────────┘                               └──────────────┘
```

---

## Q4: Status Code Scenario

**Question:** Match each scenario to the correct HTTP status code:

| Scenario | Status Code? |
|----------|-------------|
| User tries to access another user's account | ? |
| JWT token expired | ? |
| Request body missing required "amount" field | ? |
| Successfully created a new account | ? |
| Server's database connection failed | ? |
| Account with given ID doesn't exist | ? |
| GET /api/accounts returns empty list | ? |

**Answer:**

| Scenario | Code | Reason |
|----------|------|--------|
| Access another user's account | **403 Forbidden** | Authenticated but not authorized |
| JWT token expired | **401 Unauthorized** | Authentication failed |
| Missing required field | **400 Bad Request** | Client sent invalid data |
| Created new account | **201 Created** | Resource successfully created |
| Database connection failed | **503 Service Unavailable** | Server-side infrastructure issue |
| Account ID doesn't exist | **404 Not Found** | Resource not found |
| Empty list returned | **200 OK** | ✅ Empty list is a valid result, NOT 404! |

```text
STATUS CODE DECISION TREE:
                    Is request valid?
                    ┌────┴────┐
                   YES        NO → 400 Bad Request
                    │
              Is user authenticated?
              ┌─────┴─────┐
             YES           NO → 401 Unauthorized
              │
          Is user authorized?
          ┌───┴───┐
         YES       NO → 403 Forbidden
          │
      Does resource exist?
      ┌───┴───┐
     YES       NO → 404 Not Found
      │
    Action type?
    ┌──┴──┬────────┐
   GET   POST    DELETE
   200   201      204
```

---

## Q5: Content Negotiation

**Question:** What does this code do, and why would you need it in an enterprise API?

```csharp
builder.Services.AddControllers(options =>
{
    options.ReturnHttpNotAcceptable = true;
})
.AddXmlDataContractSerializerFormatters();
```

**Answer:**

1. `ReturnHttpNotAcceptable = true` — If the client sends `Accept: application/xml` but the API only supports JSON, it will return **406 Not Acceptable** instead of silently defaulting to JSON
2. `AddXmlDataContractSerializerFormatters()` — Adds XML support alongside JSON

```text
CONTENT NEGOTIATION FLOW:
┌──────────┐   Accept: application/xml     ┌──────────────────┐
│  Client   │ ──────────────────────────→  │   ASP.NET Core    │
│ (Legacy   │                              │                   │
│  banking  │   Without XML formatter:     │ Options check:    │
│  system)  │   → 406 Not Acceptable ❌    │ ReturnHttp406?    │
│           │                              │                   │
│           │   With XML formatter:        │ Can I produce XML?│
│           │   ← Returns XML response ✅  │ Yes → Return XML  │
└──────────┘                               └──────────────────┘
```

**Enterprise use:** Legacy banking systems (SWIFT, payment gateways) often require XML. Your API must support both formats.

---

## Q6: HTTPS and TLS

**Question:** A junior developer says: "We don't need HTTPS in our internal microservices since they're behind a firewall." Is this correct?

**Answer:**
**No!** This is a dangerous misconception.

```text
WHY HTTPS EVERYWHERE:
┌──────────────────────────────────────────────────────────┐
│ "But we're behind a firewall!"                           │
│                                                          │
│ Attack Vector 1: COMPROMISED INTERNAL SERVER             │
│ ┌──────┐  HTTP (plain text)  ┌──────┐                    │
│ │Svc A │ ──────────────────→ │Svc B │                    │
│ └──────┘                     └──────┘                    │
│         ↑ Attacker sniffs:                               │
│         │ "Authorization: Bearer eyJhbG..."              │
│         │ "{ accountNumber: 12345, pin: 9999 }"          │
│                                                          │
│ Attack Vector 2: MAN-IN-THE-MIDDLE (MITM)                │
│ ┌──────┐  HTTP  ┌──────────┐  HTTP  ┌──────┐            │
│ │Svc A │ ─────→ │ ATTACKER │ ─────→ │Svc B │            │
│ └──────┘        │ modifies │        └──────┘            │
│                 │ request! │                             │
│                 └──────────┘                             │
│                                                          │
│ ✅ SOLUTION: mTLS (Mutual TLS) between all services     │
│ Zero Trust Architecture — never trust, always verify     │
└──────────────────────────────────────────────────────────┘
```

Modern banking follows **Zero Trust** — encrypt everything, even internal traffic.

---

## Q7: API Versioning Strategies

**Question:** Your banking API v1 returns `balance` as a string. V2 needs to return it as a decimal. How would you version this API without breaking existing mobile app clients?

**Answer:**
Three common strategies:

```csharp
// Strategy 1: URI Versioning (MOST COMMON in banking)
[ApiController]
[Route("api/v1/accounts")]
public class AccountsV1Controller : ControllerBase
{
    [HttpGet("{id}")]
    public IActionResult Get(int id)
    {
        return Ok(new { Balance = "₹50,000.00" }); // String
    }
}

[ApiController]
[Route("api/v2/accounts")]
public class AccountsV2Controller : ControllerBase
{
    [HttpGet("{id}")]
    public IActionResult Get(int id)
    {
        return Ok(new { Balance = 50000.00m }); // Decimal
    }
}

// Strategy 2: Header Versioning
// Client sends: Api-Version: 2
[HttpGet("api/accounts/{id}")]
public IActionResult Get(int id, [FromHeader(Name = "Api-Version")] int version = 1)

// Strategy 3: Query String Versioning
// GET /api/accounts/1?api-version=2
```

```text
VERSIONING STRATEGY COMPARISON:
┌────────────────┬───────────────┬───────────────┬──────────────────┐
│ Strategy       │ Discoverability│ Cache-Friendly│ Banking Standard │
├────────────────┼───────────────┼───────────────┼──────────────────┤
│ URI (/v1/...)  │ ✅ Excellent  │ ✅ Yes        │ ✅ Most Used     │
│ Header         │ ❌ Hidden     │ ⚠️ Needs Vary │ ⚠️ Some use      │
│ Query String   │ ✅ Visible    │ ✅ Yes        │ ❌ Not standard  │
└────────────────┴───────────────┴───────────────┴──────────────────┘
```

---

## Q8: PUT vs PATCH

**Question:** What's wrong with this approach?

```csharp
// Client wants to update ONLY the email
PUT /api/customers/1
{
    "email": "new@email.com"
}

// Server receives:
public class Customer
{
    public string Name { get; set; }     // becomes NULL!
    public string Email { get; set; }    // "new@email.com"
    public string Phone { get; set; }    // becomes NULL!
}
```

**Answer:**
`PUT` **replaces the entire resource**. Since the client only sent `email`, the `Name` and `Phone` fields become null — data loss!

```csharp
// ✅ Use PATCH for partial updates
[HttpPatch("api/customers/{id}")]
public IActionResult PatchCustomer(int id, [FromBody] JsonPatchDocument<CustomerDto> patchDoc)
{
    var customer = _repository.GetById(id);
    if (customer == null) return NotFound();

    var customerDto = _mapper.Map<CustomerDto>(customer);
    patchDoc.ApplyTo(customerDto, ModelState);

    if (!ModelState.IsValid) return BadRequest(ModelState);

    _mapper.Map(customerDto, customer);
    _repository.Save();

    return NoContent();
}

// Client sends:
// PATCH /api/customers/1
// [{ "op": "replace", "path": "/email", "value": "new@email.com" }]
```

```text
PUT vs PATCH:
┌─────────────────────────────────────────────────────┐
│ PUT  = "Here's the COMPLETE new version"            │
│        All fields required, replaces everything     │
│        Missing fields → set to null/default         │
│                                                     │
│ PATCH = "Here are ONLY the fields that changed"     │
│         Partial update, other fields untouched      │
│         Uses JSON Patch (RFC 6902) format           │
└─────────────────────────────────────────────────────┘
```

---

## Q9: HATEOAS

**Question:** What is HATEOAS, and why do most banking APIs NOT implement it fully?

**Answer:**
HATEOAS (Hypermedia As The Engine Of Application State) is Level 3 of the Richardson Maturity Model. The API response includes **links to related actions**.

```json
// HATEOAS Response Example:
{
    "accountId": "ACC001",
    "balance": 50000,
    "links": [
        { "rel": "self", "href": "/api/accounts/ACC001", "method": "GET" },
        { "rel": "deposit", "href": "/api/accounts/ACC001/deposit", "method": "POST" },
        { "rel": "withdraw", "href": "/api/accounts/ACC001/withdraw", "method": "POST" },
        { "rel": "transactions", "href": "/api/accounts/ACC001/transactions", "method": "GET" },
        { "rel": "close", "href": "/api/accounts/ACC001/close", "method": "DELETE" }
    ]
}
```

```text
RICHARDSON MATURITY MODEL:
┌─────────────────────────────────────────────────────┐
│ Level 3: HATEOAS (Hypermedia Controls)     ← Ideal │
│ Level 2: HTTP Methods + Status Codes       ← Most  │
│ Level 1: Resources (URIs)                    APIs   │
│ Level 0: Single endpoint, POST everything  ← SOAP  │
└─────────────────────────────────────────────────────┘
```

**Why banking APIs skip HATEOAS:** Added complexity, larger payload sizes, mobile apps hardcode URLs anyway, and REST clients (React/Angular) don't auto-discover links. Most enterprise teams settle at **Level 2**.

---

## Q10: What's the Difference?

**Question:** What's the difference between these two return statements in an API controller?

```csharp
[HttpGet("{id}")]
public IActionResult GetAccount(int id)
{
    var account = _service.GetById(id);
    if (account == null) return NotFound();

    // Option A:
    return Ok(account);

    // Option B:
    return new OkObjectResult(account);
}
```

**Answer:**
They are **functionally identical**. `Ok(account)` is a helper method on `ControllerBase` that internally creates `new OkObjectResult(account)`.

```text
CONTROLLER RETURN TYPE HIERARCHY:
┌─────────────────────────────────────────────────────┐
│                  IActionResult                       │
│                       │                              │
│              ObjectResult (base)                     │
│         ┌──────┬──────┼──────────┐                   │
│         │      │      │          │                   │
│     OkObject  Created BadRequest NotFound            │
│     Result    AtAction ObjectResult Result           │
│     (200)     Result   (400)     (404)               │
│               (201)                                  │
│                                                      │
│ Helper Methods (shortcuts on ControllerBase):        │
│   Ok()        = new OkObjectResult()                 │
│   NotFound()  = new NotFoundResult()                 │
│   BadRequest()= new BadRequestObjectResult()         │
│   CreatedAtAction() = new CreatedAtActionResult()    │
│   NoContent() = new NoContentResult()                │
└─────────────────────────────────────────────────────┘
```

**Pro tip:** Use `ActionResult<T>` for strongly-typed returns in modern APIs:
```csharp
[HttpGet("{id}")]
public ActionResult<AccountDto> GetAccount(int id)
{
    var account = _service.GetById(id);
    if (account == null) return NotFound();
    return account; // Implicit Ok() — cleaner
}
```

---

## Q11: URI Design

**Question:** Which of these URI designs follow REST best practices?

```text
A) GET /api/getCustomerById?id=5
B) GET /api/customers/5
C) GET /api/customers/5/accounts
D) POST /api/customers/createCustomer
E) DELETE /api/customers/5
F) GET /api/customers/5/accounts/ACC001/transactions?from=2024-01-01&to=2024-12-31
```

**Answer:**

| URI | Correct? | Why |
|-----|----------|-----|
| A | ❌ | Verb in URI — "getCustomerById" is an action, not a resource |
| B | ✅ | Noun-based, resource-oriented |
| C | ✅ | Nested resource — customer's accounts |
| D | ❌ | Verb "createCustomer" — POST already means "create" |
| E | ✅ | DELETE method + resource URI |
| F | ✅ | Nested + query params for filtering |

```text
URI DESIGN RULES:
┌─────────────────────────────────────────────────────┐
│ ✅ Use NOUNS (resources):  /api/customers            │
│ ❌ No VERBS in URIs:       /api/getCustomer          │
│ ✅ Use PLURAL nouns:       /api/accounts (not account)│
│ ✅ Nest for relationships: /api/customers/5/accounts │
│ ✅ Use query params:       ?page=1&pageSize=10       │
│ ✅ Use kebab-case:         /api/bank-accounts        │
│ ❌ No trailing slashes:    /api/customers/  ← wrong  │
└─────────────────────────────────────────────────────┘
```

---

## Q12: What Status Code?

**Question:** Your API has a rate limiter. A client has exceeded the allowed 100 requests per minute. What HTTP status code should you return?

**Answer:**
**429 Too Many Requests**

```csharp
// In ASP.NET Core 7+:
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
    });
});

app.UseRateLimiter();
```

The response should include a `Retry-After` header telling the client when to retry:
```http
HTTP/1.1 429 Too Many Requests
Retry-After: 30
Content-Type: application/json

{
    "error": "Rate limit exceeded. Try again in 30 seconds."
}
```

---

## Q13: Correlation Between HTTP Methods and SQL

**Question:** Map each HTTP method to its SQL equivalent:

**Answer:**

```text
HTTP → SQL MAPPING:
┌──────────────┬──────────────┬──────────────────────────────┐
│ HTTP Method  │ SQL Command  │ Example                      │
├──────────────┼──────────────┼──────────────────────────────┤
│ GET          │ SELECT       │ SELECT * FROM Customers      │
│ POST         │ INSERT       │ INSERT INTO Customers (...)  │
│ PUT          │ UPDATE       │ UPDATE Customers SET ... (all│
│              │ (full row)   │   columns)                   │
│ PATCH        │ UPDATE       │ UPDATE Customers SET Email = │
│              │ (partial)    │   ... WHERE Id = 1           │
│ DELETE       │ DELETE       │ DELETE FROM Customers WHERE  │
│              │              │   Id = 1                     │
└──────────────┴──────────────┴──────────────────────────────┘
```

---

## Q14: Same-Origin Policy and CORS

**Question:** Your React frontend at `http://localhost:3000` tries to call your API at `https://localhost:5001`. The browser blocks the request. Why, and how do you fix it?

**Answer:**
The browser enforces **Same-Origin Policy**. Different port = different origin = blocked.

```csharp
// Fix in Program.cs:
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000")  // Specific origin
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();  // If using cookies/auth
    });
});

app.UseCors("AllowFrontend"); // MUST be before UseAuthorization
```

```text
CORS FLOW:
┌──────────────┐  OPTIONS (preflight)  ┌──────────────┐
│ React App    │ ────────────────────→  │  .NET API    │
│ localhost:3000│                       │ localhost:5001│
│              │ ← Access-Control-     │              │
│              │   Allow-Origin: 3000  │ CORS policy  │
│              │                       │ checks origin│
│              │  Actual GET request   │              │
│              │ ────────────────────→  │ ✅ Allowed   │
└──────────────┘                       └──────────────┘

⚠️ WARNING: NEVER use AllowAnyOrigin() in production!
   It allows ANY website to call your banking API.
```

---

## Q15: Request Pipeline Order

**Question:** What's wrong with this middleware ordering?

```csharp
var app = builder.Build();

app.UseAuthorization();     // 1st
app.UseAuthentication();    // 2nd ← WRONG ORDER!
app.UseHttpsRedirection();  // 3rd
app.MapControllers();       // 4th
```

**Answer:**
Authorization runs **before** authentication — so it tries to check permissions before the user's identity is even established! Every request will fail authorization.

```csharp
// ✅ Correct order:
var app = builder.Build();

app.UseHttpsRedirection();  // 1. Force HTTPS
app.UseAuthentication();    // 2. WHO are you? (validate JWT)
app.UseAuthorization();     // 3. CAN you do this? (check roles)
app.MapControllers();       // 4. Route to controller
```

```text
CORRECT MIDDLEWARE ORDER (memorize this!):
┌─────────────────────────────────────────┐
│ 1. UseExceptionHandler()   ← Catch all │
│ 2. UseHttpsRedirection()  ← Force SSL  │
│ 3. UseStaticFiles()       ← If needed  │
│ 4. UseRouting()           ← Match route │
│ 5. UseCors()              ← CORS policy │
│ 6. UseAuthentication()    ← WHO?        │
│ 7. UseAuthorization()     ← CAN?        │
│ 8. UseRateLimiter()       ← Throttle    │
│ 9. MapControllers()       ← Execute     │
└─────────────────────────────────────────┘
```
