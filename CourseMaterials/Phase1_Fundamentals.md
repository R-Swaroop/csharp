# Mastering ASP.NET Core Web API
## PHASE 1 – ASP.NET Core Fundamentals

Welcome to Phase 1. In this phase, we lay the critical theoretical and practical foundation required to understand how APIs work over the internet before we start writing any code. An Enterprise Software Architect must understand the core protocols and principles that power modern distributed systems.

---

### 1. What is ASP.NET Core?

**Theory & Internal Working:**
ASP.NET Core is a cross-platform, high-performance, open-source framework for building modern, cloud-enabled, Internet-connected apps. Unlike the legacy .NET Framework which was tied to Windows and IIS, ASP.NET Core was rewritten from the ground up to be lightweight, modular, and highly performant. It runs on Windows, macOS, and Linux.

**Why the concept exists:**
In enterprise environments, applications must be scalable and capable of running in various environments (like Linux containers in Kubernetes). ASP.NET Core exists to provide a unified story for building web UI and web APIs with maximum performance and dependency injection built-in natively.

---

### 2. What is Web API?

**Theory:**
An Application Programming Interface (API) allows two software programs to communicate. A *Web API* specifically refers to an API over the web which can be accessed using the HTTP protocol. 

**Why the concept exists:**
Modern architectures separate the frontend (Angular, React, Mobile Apps) from the backend database and business logic. Web APIs serve as the secure "gateway" or "contract" that the frontend uses to access backend resources without knowing how they are implemented.

---

### 3. REST API & REST Principles

**Theory:**
REST (Representational State Transfer) is an architectural style introduced by Roy Fielding. A REST API is an API that conforms to the design principles of REST.

**REST Principles (The constraints):**
1. **Client-Server Architecture:** Separation of concerns. The client handles UI/UX; the server handles data storage and processing.
2. **Statelessness:** Every request from the client to server must contain all the information needed to understand and process the request. The server should not store any state about the client session on the server-side.
3. **Cacheability:** Responses must define themselves as cacheable or non-cacheable to prevent clients from reusing stale data.
4. **Layered System:** A client cannot ordinarily tell whether it is connected directly to the end server or an intermediary (like a load balancer or API gateway) along the way.
5. **Uniform Interface:** The fundamental requirement. It includes:
   - Resource identification in requests (using URIs).
   - Resource manipulation through representations (JSON/XML).
   - Self-descriptive messages (using standard HTTP methods).
   - HATEOAS (Hypermedia As The Engine Of Application State) - providing links to related actions.

**Enterprise Context:** True REST (Level 3 of Richardson Maturity Model - HATEOAS) is rarely implemented fully in enterprise banking; most companies implement pragmatic REST (Level 2) using standard HTTP methods and URIs.

---

### 4. HTTP and HTTPS

**HTTP (HyperText Transfer Protocol):**
The foundational protocol of the World Wide Web. It is a stateless, text-based protocol that dictates how messages are formatted and transmitted.

**HTTPS (HTTP Secure):**
HTTP over TLS/SSL. In HTTPS, the communication protocol is encrypted. 

**Security Considerations:**
In enterprise applications (especially banking), HTTPS is mandatory. Never transmit sensitive data (passwords, JWT tokens, PII) over plain HTTP, as it is susceptible to Man-In-The-Middle (MITM) attacks.

---

### 5. Terminology: Client, Server, Request, Response

- **Client:** The entity initiating the communication (e.g., a Web Browser, a Mobile Banking App, or Postman).
- **Server:** The machine or application listening for requests, processing them, and returning a result (e.g., Kestrel server hosting the ASP.NET Core API).
- **Request:** The message sent by the Client. Contains a Method, URI, Headers, and sometimes a Body.
- **Response:** The message sent by the Server back to the Client. Contains a Status Code, Headers, and typically a Body.

---

### 6. JSON vs. XML

APIs need a format to serialize data over the network.

- **XML (eXtensible Markup Language):** Older, tag-based format. Verbose. Still used in legacy SOAP banking interfaces.
- **JSON (JavaScript Object Notation):** Modern, lightweight, key-value pair format. Standard for REST APIs.

**Example JSON Response:**
```json
{
  "accountId": "123456789",
  "balance": 1500.50,
  "currency": "USD",
  "isActive": true
}
```

---

### 7. URI, URL, Endpoint

- **URI (Uniform Resource Identifier):** A string of characters that identifies a name or a resource.
- **URL (Uniform Resource Locator):** A type of URI that not only identifies the resource but also explains *how to locate it* (e.g., includes `https://`).
- **Endpoint:** The specific URL where an API can be accessed by a client application. For example, `https://api.bank.com/v1/customers/123`.

---

### 8. Headers, Cookies, Sessions

- **Headers:** Key-value pairs sent in both requests and responses. Used for passing metadata (Authentication tokens, Content-Type, Accept formats).
- **Cookies:** Small pieces of data sent by the server and stored on the user's browser. Used for tracking and session management in monolithic web apps.
- **Sessions:** Server-side storage of client state. 
- **Enterprise Best Practice:** In REST APIs, do NOT use Sessions or Session Cookies. REST APIs must be stateless. Use stateless tokens (like JWT) passed in the `Authorization` header instead.

---

### 9. HTTP Methods

HTTP defines a set of request methods to indicate the desired action to be performed for a given resource.

- **GET:** Retrieve a resource. (e.g., Get customer details).
- **POST:** Create a new resource. (e.g., Open a new bank account).
- **PUT:** Replace a resource entirely. (e.g., Update all fields of a customer profile).
- **PATCH:** Partially update a resource. (e.g., Update just the customer's phone number).
- **DELETE:** Remove a resource. (e.g., Close an account).
- **OPTIONS:** Returns the HTTP methods supported by the server for the specified URL (used primarily for CORS - Cross-Origin Resource Sharing preflight requests).
- **HEAD:** Identical to GET, but without the response body. Useful for checking if a resource exists or checking headers (like file size) before downloading.

---

### 10. Idempotency and Safe Methods

**Safe Methods:**
Methods that do not modify resources on the server. They are read-only.
- Safe: GET, HEAD, OPTIONS.

**Idempotency:**
An operation is idempotent if executing it multiple times yields the same state on the server as executing it exactly once. 
- **Idempotent:** GET, PUT, DELETE, HEAD, OPTIONS. (Deleting the same user 10 times still results in the user being deleted).
- **Not Idempotent:** POST (Sending a POST request 10 times creates 10 different resources), PATCH (depending on implementation, but generally considered non-idempotent).

**Enterprise Consideration:** In banking transactions, making POST idempotent is crucial (e.g., deducting money). We achieve this using Idempotency Keys (a unique GUID sent in the header by the client).

---

### 11. HTTP Status Codes

Responses must indicate their result using standard codes:
- **1xx (Informational):** Request received, continuing process.
- **2xx (Successful):** 
  - `200 OK` (Standard success)
  - `201 Created` (Resource created successfully via POST)
  - `204 No Content` (Success, but no body to return - common for DELETE/PUT)
- **3xx (Redirection):** Further action needs to be taken.
- **4xx (Client Error):** The client sent a bad request.
  - `400 Bad Request` (Validation error)
  - `401 Unauthorized` (Missing or invalid token)
  - `403 Forbidden` (Token is valid, but lacks permissions)
  - `404 Not Found` (Resource does not exist)
  - `409 Conflict` (E.g., attempting to create a user with an email that already exists)
- **5xx (Server Error):** The server failed.
  - `500 Internal Server Error` (Unhandled exception)
  - `502 Bad Gateway`, `503 Service Unavailable`

---

### 12. Caching & Content Negotiation

**Caching:** 
Storing copies of files or data in a cache (e.g., client browser, CDN, reverse proxy) so that future requests can be served faster.
- Achieved via `Cache-Control` headers (e.g., `Cache-Control: public, max-age=3600`).

**Content Negotiation:**
The mechanism that makes it possible to serve different formats of a resource at the same URI based on client preference.
- The client sends an `Accept` header: `Accept: application/json` or `Accept: application/xml`.
- ASP.NET Core respects this and formats the response accordingly.

---

### 13. API Versioning

APIs evolve. Breaking changes (like renaming a field) will break existing clients (e.g., mobile apps that haven't updated). Therefore, APIs must be versioned.

**Common Versioning Strategies:**
1. **URI Versioning (Most Common):** `api.bank.com/v1/accounts`
2. **Query String Versioning:** `api.bank.com/accounts?api-version=1.0`
3. **Header Versioning:** Client sends a custom header `X-Version: 1.0`
4. **Media Type (Accept Header) Versioning:** `Accept: application/json;v=1.0`

---

### 14. Request Lifecycle: Browser to Server and Back

When a user opens a Mobile Banking App and views their balance, here is the lifecycle:

```text
[ Mobile App ] --> (1. HTTP GET /api/v1/accounts/123) --> [ Internet ]
                                                                |
                                                                v
[ API Gateway / Load Balancer ] <--------------------------------
                                                                |
                                                                v
[ ASP.NET Core Web API (Kestrel Server) ]
  |-- Middleware 1 (Exception Handling)
  |-- Middleware 2 (Routing)
  |-- Middleware 3 (Authentication - validates JWT)
  |-- Middleware 4 (Authorization - checks roles)
  |-- Controller (AccountsController)
       |-- Service (AccountService - Business Logic)
            |-- Repository (AccountRepository - DB access)
                 |-- SQL Server (Queries Data)
            <-- (Data Returns to Repository)
       <-- (Data Returns to Service)
  <-- (Controller maps to DTO)
[ ASP.NET Core API serializes to JSON ]
                                                                |
                                                                v
[ API Gateway ] <------------------------------------------------
                                                                |
[ Mobile App parses JSON and displays balance ] <---------------+
```

---

### Interview Questions (Phase 1)

**Beginner:**
1. What is the difference between POST and PUT?
2. What HTTP status code should you return when a requested record is not in the database?
3. What does REST stand for?

**Intermediate:**
1. Explain the difference between Idempotent and Safe HTTP methods. Provide examples.
2. How do you implement content negotiation in a Web API?
3. Why shouldn't we use Session state in REST APIs?

**Senior/Architect:**
1. How would you design an API to handle a money transfer that must be completely idempotent? (Answer involves using idempotency keys distributed via cache/database to prevent double processing).
2. Which API versioning strategy do you prefer for enterprise applications and why?
3. Explain the constraints of a true REST architecture and describe Richardson Maturity Model Level 3 (HATEOAS). Do you use it? Why or why not?

---

> **Ready for Phase 2?** Let me know when you have reviewed this, and we will move to Setting Up the Development Environment.
