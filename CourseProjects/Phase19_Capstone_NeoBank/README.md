# Capstone Project: NeoBank Account Microservice

## Objective
To build a production-grade Web API from scratch that incorporates the major architectural patterns learned throughout this 20-phase course.

## Prerequisites
- You should have reviewed **Phase 19: Enterprise Banking System**.
- You should be familiar with Clean Architecture, CQRS, EF Core, JWT, and Serilog.

## The Assignment
You are tasked with building the **Account Service** for NeoBank. You must build this from scratch in this directory.

### Requirements Checklist:
- [ ] **Architecture:** The solution must follow Clean Architecture (`Api`, `Application`, `Domain`, `Infrastructure` projects).
- [ ] **Data Access:** Use Entity Framework Core with SQL Server. Apply a database migration to create an `Accounts` table.
- [ ] **CQRS:** Use MediatR for handling business use cases.
- [ ] **Commands:** Implement an `OpenAccountCommand` (creates account) and a `DepositFundsCommand` (adds to balance).
- [ ] **Queries:** Implement a `GetAccountBalanceQuery`.
- [ ] **Security:** Secure the `DepositFundsCommand` endpoint so that only users with the `Teller` role (via JWT token) can execute it.
- [ ] **Observability:** Integrate Serilog to write structured logs to the Console and a File.
- [ ] **Unit Tests:** Create a test project using xUnit and Moq to test the `DepositFundsCommandHandler` logic (ensure balance increases correctly).
- [ ] **Containerization:** Write a multi-stage `Dockerfile` capable of building and running the API.

## How to Proceed
This is an open-ended capstone designed to mimic a take-home technical interview. 
Use the knowledge, flashcards, and previous practice projects from Phases 1 through 18 as your reference guide.

Good luck, Architect!
