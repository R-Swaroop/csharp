# Phase 18 Practice Assignment: Docker Multi-Stage Builds

## Objective
To write a multi-stage `Dockerfile` to containerize an ASP.NET Core Web API.

## Prerequisites
- You should have reviewed **Phase 18: Deployment**.

## Instructions

### Step 1: Project Setup
Run the following command to create a basic web API project:
```powershell
dotnet new webapi -n DockerPractice -f net8.0
```

### Step 2: Write the Dockerfile
Create a file named `Dockerfile` (no extension) in the `Phase18_Docker_Practice1` folder (at the same level as the `DockerPractice` folder).

Write a multi-stage Dockerfile based on what you learned in Phase 18. It should have two stages:
1. **Build Stage:**
   - Base image: `mcr.microsoft.com/dotnet/sdk:8.0 AS build`
   - Copy the `.csproj` file and run `dotnet restore`.
   - Copy the rest of the code and run `dotnet publish -c Release -o /app/publish`.
2. **Runtime Stage:**
   - Base image: `mcr.microsoft.com/dotnet/aspnet:8.0 AS final`
   - Set the working directory to `/app`.
   - Copy the published output from the `build` stage into the `/app` folder.
   - Set the `ENTRYPOINT` to `["dotnet", "DockerPractice.dll"]`.

### Step 3: Write the .dockerignore
Create a `.dockerignore` file next to your `Dockerfile`. Add rules to ignore the `bin/`, `obj/`, and `.git/` directories.

## Verification
- If you have Docker Desktop installed, run the following command to build your image:
  `docker build -t docker-practice:1.0 .`
- Once built, run the container:
  `docker run -p 8080:8080 docker-practice:1.0`
- Open a browser to `http://localhost:8080/weatherforecast` to verify the container is running successfully!
