# Mastering ASP.NET Core Web API
## PHASE 2 – Setting Up the Development Environment

> **Principal Architect's Note:** Your development environment is your workshop. A senior developer configures it correctly once and it powers their productivity for years. We will install every tool, explain WHY it is needed, and configure each to enterprise standards.

---

## 2.1 Overview of the Developer Toolchain

Before writing a single line of code, let us understand what each tool does and why we need it:

```text
┌─────────────────────────────────────────────────────────────────────────┐
│                    ENTERPRISE .NET DEVELOPER TOOLCHAIN                  │
├─────────────────┬───────────────────────────────────────────────────────┤
│ TOOL            │ PURPOSE                                               │
├─────────────────┼───────────────────────────────────────────────────────┤
│ .NET 9 SDK      │ Compiler, runtime, CLI tools (dotnet command)         │
│ Visual Studio   │ Full IDE - debugging, IntelliSense, profiling         │
│ VS Code         │ Lightweight editor - scripts, Docker, quick edits     │
│ SQL Server      │ Enterprise relational database engine                 │
│ SSMS            │ GUI tool to manage SQL Server databases               │
│ MongoDB         │ NoSQL document database                               │
│ MongoDB Compass │ GUI tool to manage MongoDB databases                  │
│ Postman         │ API testing and documentation tool                    │
│ Git             │ Source code version control system                    │
│ Docker Desktop  │ Containerization - run apps in isolated containers    │
└─────────────────┴───────────────────────────────────────────────────────┘
```

---

## 2.2 Installing .NET 9 SDK

### Why .NET SDK?
The SDK (Software Development Kit) contains everything you need to build .NET apps: the compiler (Roslyn), the runtime (CoreCLR), the CLI (`dotnet`), and NuGet package management.

### Installation Steps:
1. Go to https://dotnet.microsoft.com/download
2. Download **.NET 9 SDK** (the SDK, not the Runtime)
3. Run the installer
4. Verify installation by opening PowerShell:

```powershell
# Verify .NET SDK Installation
dotnet --version
# Expected output: 9.x.x

dotnet --list-sdks
# Shows all installed SDKs

dotnet --list-runtimes
# Shows all installed runtimes
```

### Understanding the .NET CLI:
```text
dotnet new webapi -n MyBankingApi     # Create new Web API project
dotnet build                           # Compile the project
dotnet run                             # Build and run the project
dotnet test                            # Run unit tests
dotnet publish                         # Publish for deployment
dotnet add package Serilog             # Add a NuGet package
dotnet restore                         # Restore NuGet packages
```

---

## 2.3 Installing Visual Studio 2022

### Why Visual Studio?
Visual Studio 2022 is the most productive IDE for .NET development. It provides:
- **IntelliSense** – AI-powered code completion
- **Debugger** – step through code, inspect variables
- **Profiler** – identify performance bottlenecks
- **Test Explorer** – run and manage unit tests
- **NuGet Package Manager** – manage dependencies visually

### Installation Steps:
1. Go to https://visualstudio.microsoft.com/
2. Download **Visual Studio 2022 Community** (Free) or Professional/Enterprise
3. During installation, select the following **Workloads**:
   - ✅ ASP.NET and web development
   - ✅ .NET desktop development
   - ✅ Data storage and processing

### Recommended Extensions:
- **Roslynator** – Code analysis and refactoring
- **CodeMaid** – Code cleanup
- **GitHub Copilot** – AI pair programming
- **Fine Code Coverage** – Test coverage visualization

---

## 2.4 Installing Visual Studio Code

### Why VS Code?
VS Code is a lightweight editor perfect for:
- Editing Docker files, Kubernetes YAML, shell scripts
- Working on Linux/Mac where Visual Studio is not available
- Quickly viewing and editing files without loading a full IDE

### Installation:
1. Go to https://code.visualstudio.com/
2. Download and install for Windows
3. Install essential extensions:

```text
Essential VS Code Extensions for .NET Development:
┌────────────────────────────────────┬────────────────────────────────────┐
│ Extension                          │ Purpose                            │
├────────────────────────────────────┼────────────────────────────────────┤
│ C# Dev Kit                         │ C# language support                │
│ .NET Install Tool                  │ .NET SDK management                │
│ REST Client                        │ Send HTTP requests in .http files  │
│ Docker                             │ Docker file support                │
│ GitLens                            │ Advanced Git integration           │
│ Thunder Client                     │ Lightweight Postman alternative    │
│ EditorConfig                       │ Consistent code styles             │
└────────────────────────────────────┴────────────────────────────────────┘
```

---

## 2.5 Installing SQL Server 2022

### Why SQL Server?
SQL Server is the enterprise-grade relational database used in most .NET banking and ERP applications. It provides:
- ACID transactions (critical for financial data)
- Row-level security
- Advanced indexing and query optimization
- Built-in encryption (TDE)
- High Availability (Always On)

### Installation Options:
**Option A (Development Machine – Recommended):**
1. Download **SQL Server 2022 Developer Edition** (free for development): https://www.microsoft.com/sql-server/sql-server-downloads
2. Choose **Custom** installation
3. Select these features: Database Engine Services, SQL Server Replication, Full-Text Search
4. Set Authentication to **Mixed Mode** (SQL Server + Windows) – important for connection strings in apps
5. Set a strong SA password (e.g., `P@ssw0rd!Secure123`)

**Option B (Docker – Highly Recommended for Clean Setup):**
```powershell
# Run SQL Server 2022 in Docker (no local install needed!)
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=P@ssw0rd!Secure123" `
   -p 1433:1433 --name sqlserver2022 `
   -d mcr.microsoft.com/mssql/server:2022-latest
```

---

## 2.6 Installing SQL Server Management Studio (SSMS)

### Why SSMS?
SSMS is the premier GUI tool for SQL Server. Use it to:
- Write and execute T-SQL queries
- Design database schemas
- View and manage tables, stored procedures, views
- Monitor performance (Activity Monitor, Query Profiler)
- Create backups and restore databases

### Installation:
1. Download from: https://learn.microsoft.com/sql/ssms/download-sql-server-management-studio-ssms
2. Run the installer (no complex configuration needed)
3. Launch SSMS → Connect to `localhost` using SA credentials

---

## 2.7 Installing MongoDB

### Why MongoDB?
MongoDB is the leading NoSQL document database. In banking systems, we use MongoDB for:
- Audit logs (high volume, flexible schema)
- Notification templates
- Session/token storage
- Event store for event-sourced systems

### Installation Options:
**Option A (Installer):**
1. Download MongoDB Community Server from: https://www.mongodb.com/try/download/community
2. Install with default settings
3. Check "Install MongoDB as a Service"

**Option B (Docker – Recommended):**
```powershell
# Run MongoDB in Docker
docker run -d -p 27017:27017 `
  --name mongodb `
  -e MONGO_INITDB_ROOT_USERNAME=admin `
  -e MONGO_INITDB_ROOT_PASSWORD=P@ssw0rd123 `
  mongo:7.0
```

---

## 2.8 Installing MongoDB Compass

### Why MongoDB Compass?
MongoDB Compass is the official GUI for MongoDB – similar to SSMS for SQL Server. Use it to:
- Browse collections and documents visually
- Run aggregation pipelines
- Analyze schema and indexes
- Export and import data

### Installation:
1. Download from: https://www.mongodb.com/try/download/compass
2. Install and launch
3. Connect with: `mongodb://admin:P@ssw0rd123@localhost:27017`

---

## 2.9 Installing Postman

### Why Postman?
Postman is an API platform for building, testing and documenting APIs. It allows you to:
- Send HTTP requests (GET, POST, PUT, DELETE) without writing a frontend
- Organize requests into collections (like a project folder)
- Write automated API tests using JavaScript
- Share API documentation with your team
- Set up environments (Dev, QA, Production) with different base URLs

### Installation:
1. Download from: https://www.postman.com/downloads/
2. Create a free account (for sync features)
3. Key Postman Concepts:
   - **Collection** – Folder of related API requests
   - **Environment** – Set of variables (`{{base_url}}`, `{{token}}`)
   - **Request** – An individual HTTP call
   - **Test** – JavaScript code run after a request to validate the response

**Enterprise Tip:** We will create a Postman Collection for every project in this course. Export it as a JSON file and commit it to your Git repository so the whole team can use it.

---

## 2.10 Installing Git

### Why Git?
Git is the world's most widely used version control system. In enterprise companies:
- Every single line of code is tracked in Git
- Code is stored in GitHub, Azure DevOps, or GitLab
- Work is organized in branches, merged via Pull Requests
- CI/CD pipelines trigger from Git pushes

### Installation:
1. Download from: https://git-scm.com/download/win
2. Install with defaults (Git Bash + Git Credential Manager are useful)
3. Configure your identity after install:

```bash
git config --global user.name "Your Name"
git config --global user.email "you@company.com"
git config --global init.defaultBranch main
```

### Essential Git Commands:
```bash
git init                    # Initialize new repository
git clone <url>             # Clone remote repository
git add .                   # Stage all changes
git commit -m "message"     # Commit staged changes
git push origin main        # Push to remote
git pull                    # Pull latest changes
git checkout -b feature/xyz # Create new feature branch
git merge feature/xyz       # Merge branch into current
git log --oneline           # View commit history
git status                  # View changed files
```

### Enterprise Git Workflow (GitFlow):
```text
┌──────────────────────────────────────────────────────┐
│                   GITFLOW STRATEGY                    │
│                                                       │
│  main          ──────●──────────────────●──── (PROD) │
│                      │                  │            │
│  release/1.0         ●──────────────────●            │
│                      │                  │            │
│  develop       ──────●─────●────●───────●────        │
│                            │    │                    │
│  feature/auth              ●────┘                   │
│  feature/accounts     ●────┘                        │
└──────────────────────────────────────────────────────┘
```

---

## 2.11 Installing Docker Desktop

### Why Docker?
Docker solves the "it works on my machine" problem. It packages your application with all its dependencies into a **container** that runs identically everywhere: developer laptop, QA server, and production Kubernetes cluster.

### Installation:
1. Download Docker Desktop from: https://www.docker.com/products/docker-desktop/
2. Install (requires Windows with WSL2 or Hyper-V enabled)
3. Launch Docker Desktop and wait for it to show "Engine running"
4. Verify:
```powershell
docker --version
docker-compose --version
docker run hello-world
```

### Key Docker Concepts:
```text
┌──────────────────────────────────────────────────────────┐
│                    DOCKER CONCEPTS                        │
├─────────────────┬────────────────────────────────────────┤
│ Concept         │ Analogy / Meaning                       │
├─────────────────┼────────────────────────────────────────┤
│ Image           │ Blueprint (recipe for a container)      │
│ Container       │ Running instance of an image            │
│ Dockerfile      │ Script that builds an image             │
│ docker-compose  │ Defines multi-container apps            │
│ Volume          │ Persistent storage for containers       │
│ Network         │ Communication channel between containers│
│ Registry        │ Repository of images (Docker Hub)       │
└─────────────────┴────────────────────────────────────────┘
```

---

## 2.12 Running the Full Development Stack with Docker Compose

**Enterprise Tip:** Instead of installing SQL Server and MongoDB locally, run the entire development stack in Docker. This is exactly how enterprise teams work.

Create a file called `docker-compose.dev.yml` in your projects root:

```yaml
version: '3.9'

services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: banking_sqlserver
    environment:
      SA_PASSWORD: "P@ssw0rd!Secure123"
      ACCEPT_EULA: "Y"
    ports:
      - "1433:1433"
    volumes:
      - sqlserver_data:/var/opt/mssql
    restart: unless-stopped

  mongodb:
    image: mongo:7.0
    container_name: banking_mongodb
    environment:
      MONGO_INITDB_ROOT_USERNAME: admin
      MONGO_INITDB_ROOT_PASSWORD: P@ssw0rd123
    ports:
      - "27017:27017"
    volumes:
      - mongodb_data:/data/db
    restart: unless-stopped

  redis:
    image: redis:7.2-alpine
    container_name: banking_redis
    ports:
      - "6379:6379"
    restart: unless-stopped

volumes:
  sqlserver_data:
  mongodb_data:
```

**To start the entire stack:**
```powershell
docker-compose -f docker-compose.dev.yml up -d
# -d means detached (runs in background)
```

**To stop the stack:**
```powershell
docker-compose -f docker-compose.dev.yml down
```

---

## 2.13 Environment Verification Checklist

Run the following to confirm everything is installed correctly:

```powershell
# Check all tools are installed
Write-Host "=== .NET SDK ===" -ForegroundColor Green
dotnet --version

Write-Host "=== Git ===" -ForegroundColor Green
git --version

Write-Host "=== Docker ===" -ForegroundColor Green
docker --version

Write-Host "=== Running Containers ===" -ForegroundColor Green
docker ps
```

---

## 2.14 Interview Questions (Phase 2)

**Beginner:**
1. What is the difference between .NET SDK and .NET Runtime?
2. Why do we use Postman instead of a web browser to test APIs?
3. What is a Docker container?

**Intermediate:**
1. What is the difference between a Docker Image and a Docker Container?
2. Why is Git essential in enterprise development?
3. What is the purpose of `docker-compose`?

**Senior/Architect:**
1. How would you set up a consistent development environment across a team of 20 developers?
2. What is the GitFlow branching strategy and when would you use it vs. GitHub Flow (trunk-based development)?
3. How would you configure a Docker-based local development stack for a microservices application with 5 services?

---

## 2.15 Practical Exercise

**Exercise:** Set up the full development stack.
1. Install all tools listed in this phase.
2. Start the `docker-compose.dev.yml` stack.
3. Connect to SQL Server from SSMS using `localhost,1433` with `sa` / `P@ssw0rd!Secure123`.
4. Connect to MongoDB from MongoDB Compass using the connection string.
5. Open Postman and make a GET request to `https://jsonplaceholder.typicode.com/users` to verify Postman works.

---

> Phase 2 Complete. Continue to Phase 3.
