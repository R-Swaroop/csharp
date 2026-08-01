# Mastering ASP.NET Core Web API
## PHASE 18 – Deployment: Docker, Kubernetes & CI/CD for Banking APIs

> **Principal Architect's Note:** A beautiful API that only works on your laptop is worthless. Deployment is the final mile. This phase covers containerization with Docker, orchestration with Kubernetes, and automated CI/CD pipelines—exactly how enterprise banking APIs are shipped to production.

---

## 18.1 Containerization with Docker

### Why Docker for Banking?
```text
WITHOUT DOCKER:
  "It works on my machine!" → 3-hour debug session with DevOps
  Environment differences (Windows dev → Linux prod) cause bugs
  Deployment is manual, error-prone, and non-repeatable

WITH DOCKER:
  The same container image runs in dev, QA, staging, and production
  Environment differences → zero (container isolates dependencies)
  Deployment is reproducible, automated, and versioned
```

### Dockerfile (Multi-Stage Build):
```dockerfile
# Stage 1: Build Stage
# Use the full .NET SDK to build and publish the application
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files first (better Docker layer caching)
# If only source code changes (not csproj), NuGet packages don't re-download
COPY ["BankingCA.sln", "./"]
COPY ["BankingCA.Api/BankingCA.Api.csproj", "BankingCA.Api/"]
COPY ["BankingCA.Application/BankingCA.Application.csproj", "BankingCA.Application/"]
COPY ["BankingCA.Infrastructure/BankingCA.Infrastructure.csproj", "BankingCA.Infrastructure/"]
COPY ["BankingCA.Domain/BankingCA.Domain.csproj", "BankingCA.Domain/"]

# Restore NuGet packages (cached if csproj files haven't changed)
RUN dotnet restore "BankingCA.sln"

# Copy all source code
COPY . .

# Publish in Release mode
RUN dotnet publish "BankingCA.Api/BankingCA.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# ─────────────────────────────────────────────────────────────────────────────

# Stage 2: Runtime Stage
# Use the smaller ASP.NET Core runtime image (not SDK – no compiler needed)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Security: Run as non-root user (banking compliance requirement)
RUN addgroup --system --gid 1001 appgroup \
    && adduser --system --uid 1001 --ingroup appgroup appuser
USER appuser

# Copy published output from build stage
COPY --from=build --chown=appuser:appgroup /app/publish .

# Expose port
EXPOSE 8080

# Health check (Kubernetes uses this)
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

# Set environment (override in deployment)
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "BankingCA.Api.dll"]
```

### .dockerignore:
```text
# Exclude from Docker build context (speeds up builds)
**/.git
**/.vs
**/bin
**/obj
**/*.user
**/node_modules
**/coverage-report
Dockerfile
docker-compose.yml
.dockerignore
```

### Build and Test Docker Image:
```powershell
# Build the image
docker build -t banking-api:1.0.0 -f BankingCA.Api/Dockerfile .

# Run locally
docker run -d \
    -p 5000:8080 \
    -e "ConnectionStrings__DefaultConnection=Server=host.docker.internal;..." \
    -e "JwtSettings__SecretKey=YourSecretKey" \
    --name banking-api \
    banking-api:1.0.0

# Check health
curl http://localhost:5000/health

# View logs
docker logs banking-api -f
```

---

## 18.2 Docker Compose – Complete Local Stack

```yaml
# docker-compose.yml
version: '3.9'

services:
  # ─── SQL Server ────────────────────────────────────────────────────────────
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: banking_sqlserver
    environment:
      ACCEPT_EULA: "Y"
      SA_PASSWORD: "Banking@P@ssw0rd!"
      MSSQL_PID: Developer
    ports:
      - "1433:1433"
    volumes:
      - sqlserver_data:/var/opt/mssql
    healthcheck:
      test: ["/opt/mssql-tools/bin/sqlcmd", "-S", "localhost", "-U", "sa", "-P", "Banking@P@ssw0rd!", "-Q", "SELECT 1"]
      interval: 30s
      timeout: 10s
      retries: 5
    restart: unless-stopped

  # ─── MongoDB ───────────────────────────────────────────────────────────────
  mongodb:
    image: mongo:7.0
    container_name: banking_mongodb
    environment:
      MONGO_INITDB_ROOT_USERNAME: admin
      MONGO_INITDB_ROOT_PASSWORD: MongoDB@P@ssw0rd!
      MONGO_INITDB_DATABASE: BankingAuditDb
    ports:
      - "27017:27017"
    volumes:
      - mongodb_data:/data/db
    restart: unless-stopped

  # ─── Redis ─────────────────────────────────────────────────────────────────
  redis:
    image: redis:7.2-alpine
    container_name: banking_redis
    command: redis-server --requirepass Redis@P@ssw0rd!
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data
    healthcheck:
      test: ["CMD", "redis-cli", "-a", "Redis@P@ssw0rd!", "ping"]
      interval: 10s
      retries: 3
    restart: unless-stopped

  # ─── RabbitMQ ──────────────────────────────────────────────────────────────
  rabbitmq:
    image: rabbitmq:3.13-management-alpine
    container_name: banking_rabbitmq
    environment:
      RABBITMQ_DEFAULT_USER: admin
      RABBITMQ_DEFAULT_PASS: RabbitMQ@P@ssw0rd!
    ports:
      - "5672:5672"
      - "15672:15672"   # Management UI
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq
    healthcheck:
      test: rabbitmq-diagnostics -q ping
      interval: 30s
      timeout: 10s
      retries: 5
    restart: unless-stopped

  # ─── Seq (Log Aggregation) ──────────────────────────────────────────────
  seq:
    image: datalust/seq:latest
    container_name: banking_seq
    environment:
      ACCEPT_EULA: "Y"
    ports:
      - "5341:5341"   # API
      - "8081:80"     # Web UI (http://localhost:8081)
    volumes:
      - seq_data:/data
    restart: unless-stopped

  # ─── Banking API ───────────────────────────────────────────────────────────
  banking-api:
    build:
      context: .
      dockerfile: BankingCA.Api/Dockerfile
    container_name: banking_api
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=BankingDb;User Id=sa;Password=Banking@P@ssw0rd!;TrustServerCertificate=True"
      ConnectionStrings__MongoDB: "mongodb://admin:MongoDB@P@ssw0rd!@mongodb:27017"
      ConnectionStrings__Redis: "redis:6379,password=Redis@P@ssw0rd!"
      RabbitMQ__Host: rabbitmq
      RabbitMQ__Username: admin
      RabbitMQ__Password: "RabbitMQ@P@ssw0rd!"
      Serilog__WriteTo__2__Args__serverUrl: "http://seq:5341"
      JwtSettings__SecretKey: "BankingApiSecretKey256BitsLong!VerySecure!!LocalDev"
    ports:
      - "5000:8080"
    depends_on:
      sqlserver:
        condition: service_healthy
      redis:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    restart: unless-stopped

volumes:
  sqlserver_data:
  mongodb_data:
  redis_data:
  rabbitmq_data:
  seq_data:
```

### Commands:
```powershell
# Start the entire stack
docker-compose up -d

# View all container statuses
docker-compose ps

# Stop everything
docker-compose down

# Destroy all data (start fresh)
docker-compose down -v
```

---

## 18.3 Kubernetes Deployment

### Deployment Manifest:
```yaml
# kubernetes/banking-api-deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: banking-api
  namespace: banking
  labels:
    app: banking-api
    version: "1.0.0"
spec:
  replicas: 3              # 3 instances for high availability
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxSurge: 1          # Allow 1 extra pod during update
      maxUnavailable: 0    # Never take a pod down before new one is ready
  selector:
    matchLabels:
      app: banking-api
  template:
    metadata:
      labels:
        app: banking-api
    spec:
      containers:
        - name: banking-api
          image: bankingregistry.azurecr.io/banking-api:1.0.0
          imagePullPolicy: Always
          ports:
            - containerPort: 8080
          envFrom:
            - secretRef:
                name: banking-api-secrets    # DB passwords, JWT keys
            - configMapRef:
                name: banking-api-config     # Non-secret config

          # Resource limits (prevent noisy-neighbor problems)
          resources:
            requests:
              cpu: "250m"       # 0.25 CPU cores minimum
              memory: "256Mi"   # 256 MB memory minimum
            limits:
              cpu: "1000m"      # 1 CPU core maximum
              memory: "512Mi"   # 512 MB memory maximum

          # Health probes (Kubernetes uses these to decide if pod is healthy)
          livenessProbe:
            httpGet:
              path: /health/live    # If this fails, Kubernetes restarts the pod
              port: 8080
            initialDelaySeconds: 10
            periodSeconds: 15
            failureThreshold: 3

          readinessProbe:
            httpGet:
              path: /health/ready   # If this fails, pod is removed from Service (no traffic)
              port: 8080
            initialDelaySeconds: 5
            periodSeconds: 10
            failureThreshold: 3

          startupProbe:
            httpGet:
              path: /health/live
              port: 8080
            failureThreshold: 30   # 30 x 10s = 5 minutes to start up
            periodSeconds: 10

      # Spread pods across nodes for HA
      topologySpreadConstraints:
        - maxSkew: 1
          topologyKey: kubernetes.io/hostname
          whenUnsatisfiable: DoNotSchedule
          labelSelector:
            matchLabels:
              app: banking-api
```

### Service and Ingress:
```yaml
# kubernetes/banking-api-service.yaml
apiVersion: v1
kind: Service
metadata:
  name: banking-api-service
  namespace: banking
spec:
  selector:
    app: banking-api
  ports:
    - port: 80
      targetPort: 8080
  type: ClusterIP  # Internal-only; use Ingress for external traffic

---
# kubernetes/banking-api-ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: banking-api-ingress
  namespace: banking
  annotations:
    nginx.ingress.kubernetes.io/rate-limit: "100"
    nginx.ingress.kubernetes.io/ssl-redirect: "true"
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
spec:
  tls:
    - hosts:
        - api.bankingapp.com
      secretName: banking-api-tls
  rules:
    - host: api.bankingapp.com
      http:
        paths:
          - path: /
            pathType: Prefix
            backend:
              service:
                name: banking-api-service
                port:
                  number: 80
```

### Secrets and ConfigMap:
```yaml
# kubernetes/banking-api-secrets.yaml (values would be base64-encoded in production)
apiVersion: v1
kind: Secret
metadata:
  name: banking-api-secrets
  namespace: banking
type: Opaque
data:
  # In production: use Azure Key Vault, AWS Secrets Manager, or Vault
  ConnectionStrings__DefaultConnection: <base64-encoded-connection-string>
  JwtSettings__SecretKey: <base64-encoded-secret-key>

---
# kubernetes/banking-api-config.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: banking-api-config
  namespace: banking
data:
  ASPNETCORE_ENVIRONMENT: "Production"
  JwtSettings__Issuer: "BankingApi"
  JwtSettings__Audience: "BankingClients"
  JwtSettings__AccessTokenExpiryMinutes: "15"
```

---

## 18.4 CI/CD Pipeline with GitHub Actions

```yaml
# .github/workflows/ci-cd.yml
name: Banking API CI/CD

on:
  push:
    branches: [main, develop]
  pull_request:
    branches: [main]

env:
  REGISTRY: bankingregistry.azurecr.io
  IMAGE_NAME: banking-api

jobs:
  # ─── 1. BUILD AND TEST ─────────────────────────────────────────────────────
  build-and-test:
    name: Build and Test
    runs-on: ubuntu-latest
    
    steps:
      - name: Checkout code
        uses: actions/checkout@v4

      - name: Setup .NET 8
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'

      - name: Restore dependencies
        run: dotnet restore

      - name: Build
        run: dotnet build --no-restore --configuration Release

      - name: Run unit tests
        run: |
          dotnet test BankingCA.Tests/BankingCA.Tests.csproj \
            --no-build \
            --configuration Release \
            --collect:"XPlat Code Coverage" \
            --results-directory ./coverage \
            --filter "Category!=Integration"

      - name: Run integration tests
        run: |
          dotnet test BankingCA.Tests/BankingCA.Tests.csproj \
            --no-build \
            --configuration Release \
            --filter "Category=Integration"
        # Integration tests require Docker (GitHub Actions runners have Docker)

      - name: Upload coverage report
        uses: codecov/codecov-action@v3
        with:
          files: ./coverage/**/*.xml

      - name: Coverage gate (minimum 80%)
        run: |
          dotnet tool install --global dotnet-coverage
          # Check if coverage is above 80% – fail build otherwise
          dotnet coverage merge ./coverage/**/*.xml --output merged.xml
          COVERAGE=$(dotnet coverage report ./merged.xml | grep "Line coverage" | grep -oP '\d+\.\d+')
          echo "Coverage: $COVERAGE%"
          python3 -c "
          import sys
          cov = float('$COVERAGE')
          if cov < 80:
              print(f'Coverage {cov}% is below minimum 80%')
              sys.exit(1)
          print(f'Coverage {cov}% meets minimum requirement')
          "

  # ─── 2. SECURITY SCAN ─────────────────────────────────────────────────────
  security-scan:
    name: Security Scan
    runs-on: ubuntu-latest
    needs: build-and-test
    
    steps:
      - uses: actions/checkout@v4

      - name: Run Snyk security scan
        uses: snyk/actions/dotnet@master
        env:
          SNYK_TOKEN: ${{ secrets.SNYK_TOKEN }}
        with:
          args: --severity-threshold=high  # Fail on high/critical vulnerabilities

      - name: OWASP Dependency Check
        uses: dependency-check/Dependency-Check_Action@main
        with:
          project: 'BankingCA'
          path: '.'
          format: 'HTML'
          args: >
            --failOnCVSS 7

  # ─── 3. BUILD AND PUSH DOCKER IMAGE ───────────────────────────────────────
  docker-build-push:
    name: Build and Push Docker Image
    runs-on: ubuntu-latest
    needs: [build-and-test, security-scan]
    if: github.ref == 'refs/heads/main'
    
    outputs:
      image-tag: ${{ steps.meta.outputs.version }}

    steps:
      - uses: actions/checkout@v4

      - name: Login to Azure Container Registry
        uses: docker/login-action@v3
        with:
          registry: ${{ env.REGISTRY }}
          username: ${{ secrets.ACR_USERNAME }}
          password: ${{ secrets.ACR_PASSWORD }}

      - name: Generate image metadata
        id: meta
        uses: docker/metadata-action@v5
        with:
          images: ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}
          tags: |
            type=semver,pattern={{version}}
            type=sha,prefix=sha-,format=short
            type=raw,value=latest,enable=${{ github.ref == 'refs/heads/main' }}

      - name: Build and push image
        uses: docker/build-push-action@v5
        with:
          context: .
          file: BankingCA.Api/Dockerfile
          push: true
          tags: ${{ steps.meta.outputs.tags }}
          labels: ${{ steps.meta.outputs.labels }}
          cache-from: type=gha    # Use GitHub Actions cache for Docker layers
          cache-to: type=gha,mode=max

  # ─── 4. DEPLOY TO STAGING ─────────────────────────────────────────────────
  deploy-staging:
    name: Deploy to Staging
    runs-on: ubuntu-latest
    needs: docker-build-push
    environment: staging    # Requires manual approval in GitHub

    steps:
      - uses: actions/checkout@v4

      - name: Setup kubectl
        uses: azure/setup-kubectl@v3

      - name: Set AKS context
        uses: azure/aks-set-context@v3
        with:
          resource-group: banking-rg
          cluster-name: banking-aks-staging
          creds: ${{ secrets.AZURE_CREDENTIALS }}

      - name: Update image tag in deployment
        run: |
          kubectl set image deployment/banking-api \
            banking-api=${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}:${{ needs.docker-build-push.outputs.image-tag }} \
            -n banking

      - name: Wait for rollout
        run: kubectl rollout status deployment/banking-api -n banking --timeout=5m

      - name: Smoke test staging
        run: |
          STAGING_URL="https://staging.api.bankingapp.com"
          HEALTH=$(curl -s -o /dev/null -w "%{http_code}" $STAGING_URL/health)
          echo "Health check status: $HEALTH"
          if [ "$HEALTH" != "200" ]; then
            echo "Health check failed! Rolling back..."
            kubectl rollout undo deployment/banking-api -n banking
            exit 1
          fi

  # ─── 5. DEPLOY TO PRODUCTION ──────────────────────────────────────────────
  deploy-production:
    name: Deploy to Production
    runs-on: ubuntu-latest
    needs: deploy-staging
    environment: production  # Requires 2 approvals in GitHub

    steps:
      - uses: actions/checkout@v4

      - name: Set AKS context (Production)
        uses: azure/aks-set-context@v3
        with:
          resource-group: banking-prod-rg
          cluster-name: banking-aks-prod
          creds: ${{ secrets.AZURE_CREDENTIALS_PROD }}

      - name: Deploy with canary (10% traffic first)
        run: |
          # Deploy to 1 out of 10 pods first (10% traffic)
          kubectl patch deployment banking-api -n banking \
            --type=json \
            -p='[{"op":"replace","path":"/spec/template/spec/containers/0/image","value":"${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}:${{ needs.docker-build-push.outputs.image-tag }}"}]'

          echo "Waiting 5 minutes monitoring error rate..."
          sleep 300

      - name: Check error rate during canary
        run: |
          ERROR_RATE=$(curl -s "http://prometheus:9090/api/v1/query" \
            --data-urlencode 'query=rate(http_requests_total{status=~"5.."}[5m])/rate(http_requests_total[5m])' \
            | jq '.data.result[0].value[1]' | tr -d '"')
          echo "Error rate: $ERROR_RATE"
          if (( $(echo "$ERROR_RATE > 0.01" | bc -l) )); then
            echo "Error rate too high during canary! Rolling back..."
            kubectl rollout undo deployment/banking-api -n banking
            exit 1
          fi

      - name: Full production rollout
        run: kubectl rollout status deployment/banking-api -n banking --timeout=10m
```

---

## 18.5 Production Checklist

```text
PRODUCTION READINESS CHECKLIST:

SECURITY:
✅ Run container as non-root user
✅ No secrets in Dockerfile or source code (use Kubernetes Secrets / Key Vault)
✅ HTTPS enforced everywhere
✅ Rate limiting configured
✅ CORS policy restricted to known origins

CONFIGURATION:
✅ All configuration externalized (no hardcoded values)
✅ Different connection strings per environment (dev/qa/prod)
✅ ASPNETCORE_ENVIRONMENT = Production (not Development)
✅ Swagger UI disabled in production (or password-protected)

DATABASE:
✅ Connection pool configured (min/max connections)
✅ Retry policy for transient failures
✅ Read replicas for read-heavy queries
✅ Regular backups configured and tested
✅ Migration applied via CI/CD (not manual)

OBSERVABILITY:
✅ Structured logging with correlation IDs
✅ Health check endpoints (/health/live, /health/ready)
✅ Metrics exported to Prometheus/Grafana
✅ Distributed tracing enabled
✅ Alerting configured for error rate, latency, availability

KUBERNETES:
✅ Resource requests and limits set
✅ Liveness, Readiness, and Startup probes configured
✅ Pod Disruption Budget configured
✅ Horizontal Pod Autoscaler configured
✅ Multi-zone deployment for HA
✅ Rolling update strategy (maxUnavailable=0)
```

---

## 18.6 Interview Questions (Phase 18)

**Beginner:**
1. What is Docker? What is the difference between a Docker image and a container?
2. What is a multi-stage Docker build and why is it used?
3. What is a Kubernetes Deployment and how does it differ from a Pod?

**Intermediate:**
1. Explain Kubernetes health probes: liveness, readiness, and startup. How does each affect traffic routing?
2. What is a rolling update in Kubernetes? How does `maxSurge` and `maxUnavailable` control it?
3. What is a canary deployment? How does it reduce the risk of production deployments?

**Senior/Architect:**
1. Design a zero-downtime deployment strategy for a banking API that has strict SLA requirements (99.99% uptime).
2. How would you manage database migration in a Kubernetes environment where multiple pods start simultaneously?
3. Explain the GitOps approach (using Argo CD or Flux) vs imperative kubectl deployments. What are the benefits for a banking team?

---

> Phase 18 Complete. Continue to Phase 19 – the Capstone.
