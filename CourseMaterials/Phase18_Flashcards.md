# Phase 18: Deployment - Flashcards

These flashcards are designed to help you study the core concepts from Phase 18.

---

## Flashcard 1: Docker
**Question:** Why do enterprise teams use Docker to deploy APIs?
**Answer:** Docker eliminates the "It works on my machine" problem. It packages the application code, the .NET runtime, and all dependencies into a single isolated container image. This guarantees that it runs exactly the same way in Development, QA, and Production, regardless of the underlying host OS.

---

## Flashcard 2: Docker Multi-Stage Builds
**Question:** Why use a multi-stage `Dockerfile` (one stage using the SDK, and the final stage using the Runtime)?
**Answer:** The .NET SDK image is very large because it contains the compiler and build tools. A multi-stage build compiles the code using the SDK image, but then copies only the final compiled binaries into a much smaller, more secure ASP.NET Runtime image for production.

---

## Flashcard 3: Kubernetes (K8s)
**Question:** What is Kubernetes and why is it used?
**Answer:** Kubernetes is a container orchestration platform. If you have 1 container, Docker is fine. If you have 500 containers across 20 servers, you need Kubernetes. It automatically scales containers up/down based on traffic, restarts crashed containers, and routes network traffic between microservices.

---

## Flashcard 4: CI/CD Pipeline
**Question:** What is the difference between Continuous Integration (CI) and Continuous Deployment (CD)?
**Answer:** CI is the automated process of building the code, running the unit tests, and verifying quality every time a developer commits code. CD is the automated process of taking that built artifact (e.g., a Docker image) and deploying it to the staging or production environment.

---

## Flashcard 5: GitHub Actions / Azure DevOps
**Question:** What does a typical CI/CD pipeline for a .NET API look like?
**Answer:**
1. Code committed to `main`.
2. Pipeline triggers.
3. `dotnet build` and `dotnet test`.
4. If tests pass, `docker build`.
5. `docker push` to a container registry (like ACR or Docker Hub).
6. Update Kubernetes deployment manifests to pull the new image version.
