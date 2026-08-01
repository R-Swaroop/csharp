# Phase 18: Deployment & Docker — Q&A Practice

> **Focus:** Dockerfile multi-stage builds, docker-compose, CI/CD pipelines, Kubernetes basics.

---

## Q1: Multi-stage Dockerfile for ASP.NET Core API

**Question:** Write an optimized multi-stage `Dockerfile` for a .NET 9 Web API. Why are multi-stage builds important?

**Answer:**

```dockerfile
# Stage 1: Build & Publish (Using Heavy SDK)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["Banking.Api/Banking.Api.csproj", "Banking.Api/"]
COPY ["Banking.Application/Banking.Application.csproj", "Banking.Application/"]
COPY ["Banking.Domain/Banking.Domain.csproj", "Banking.Domain/"]
COPY ["Banking.Infrastructure/Banking.Infrastructure.csproj", "Banking.Infrastructure/"]

RUN dotnet restore "Banking.Api/Banking.Api.csproj"

COPY . .
WORKDIR "/src/Banking.Api"
RUN dotnet publish "Banking.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime (Using Lightweight ASP.NET Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Banking.Api.dll"]
```

**Why Multi-stage Builds Matter:**
• SDK image is ~800MB (contains compilers, MSBuild, tools).
• Runtime image is ~200MB (contains only runtime needed to execute DLLs).
• Production image only includes Stage 2 output -> Smaller size, faster deployment, smaller attack surface!

---

## Q2: Docker Compose for Local Stack

**Question:** Create a `docker-compose.yml` file to spin up the API, SQL Server, and Redis locally.

**Answer:**

```yaml
version: '3.8'

services:
  banking-api:
    build:
      context: .
      dockerfile: Dockerfile
    ports:
      - "5000:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__DefaultConnection=Server=sqlserver;Database=BankingDb;User Id=sa;Password=Your_password123;TrustServerCertificate=True;
      - ConnectionStrings__Redis=redis:6379
    depends_on:
      - sqlserver
      - redis

  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - MSSQL_SA_PASSWORD=Your_password123
    ports:
      - "1433:1433"

  redis:
    image: redis:alpine
    ports:
      - "6379:6379"
```
