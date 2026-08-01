# Phase 14 Practice Assignment: Authentication & Authorization

## Objective
To practice securing an ASP.NET Core Web API using JWT Authentication and Role-based Authorization.

## Prerequisites
- You should have reviewed **Phase 14: Authentication & Authorization**.

## Instructions

### Step 1: Set Up the Project
1. Create a new Web API project in this folder using `dotnet new webapi -n AuthPractice -f net8.0`.
2. Add the JWT Bearer package: `dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer`.

### Step 2: Configure JWT Authentication
In `Program.cs`, add the authentication services. Use a hardcoded dummy secret key for this practice (e.g., "MySuperSecretKeyThatIsAtLeast32BytesLong!").
```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("MySuperSecretKeyThatIsAtLeast32BytesLong!")),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });
builder.Services.AddAuthorization();
```
*Don't forget to add `app.UseAuthentication();` before `app.UseAuthorization();` in the middleware pipeline.*

### Step 3: Create a Secured Controller
1. Create a `Controllers/SecureDataController.cs`.
2. Add the `[Authorize]` attribute to the entire controller.
3. Create an endpoint `GET /api/securedata/public` with the `[AllowAnonymous]` attribute. Return some public string.
4. Create an endpoint `GET /api/securedata/manager-only`. Add `[Authorize(Roles = "Manager")]` to this endpoint. Return a string like "Hello Manager".

### Step 4: Create a Token Generation Endpoint
(In a real app, this would verify a username/password in the DB first).
1. Create a `Controllers/AuthController.cs`.
2. Create a `POST /api/auth/login` endpoint (Allow Anonymous).
3. Inside this endpoint, generate a JWT using `JwtSecurityTokenHandler`. Hardcode a claim that gives the user the role of "Manager". Return the token as a string.

## Verification
- Run the API.
- Try to access `/api/securedata/manager-only` directly. You should get a `401 Unauthorized`.
- Call `/api/auth/login` to get your JWT.
- Use a tool like Postman, curl, or Swagger (if you configured SecurityDefinitions) to pass the token in the `Authorization: Bearer <token>` header to the manager endpoint. You should get a `200 OK`.
