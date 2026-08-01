# Mastering ASP.NET Core Web API
## PHASE 17 – Testing: Unit, Integration & E2E Testing for Banking APIs

> **Principal Architect's Note:** Tests are not a luxury—they are the safety net that allows you to change production code without fear. A banking system without comprehensive tests is a ticking time bomb. This phase teaches the full testing pyramid: unit tests for business logic, integration tests for the database, and E2E tests for the full API, using the exact tools and patterns used by enterprise .NET teams.

---

## 17.1 The Testing Pyramid

```text
┌─────────────────────────────────────────────────────────────────────────────┐
│                           THE TESTING PYRAMID                                │
│                                                                              │
│                              ┌─────────┐                                    │
│                              │   E2E   │   Few, slow, expensive              │
│                             /│  Tests  │\  Test the whole system             │
│                            / └─────────┘ \  (Playwright, Postman)            │
│                           /               \                                  │
│                          /─────────────────\                                 │
│                         │  INTEGRATION TESTS │  Medium, test real DB         │
│                         │  (WebApplicationFactory + TestContainers)          │
│                          \───────────────────/                               │
│                            \               /                                 │
│                             \─────────────/                                  │
│                              │ UNIT TESTS │  Many, fast, cheap               │
│                              │            │  Test business logic             │
│                              └────────────┘  (xUnit + Moq)                  │
│                                                                              │
│  Goal: ~70% unit, ~20% integration, ~10% E2E                                │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 17.2 NuGet Setup

```powershell
# Test project
dotnet new xunit -n BankingCA.Tests

# NuGet packages for testing
dotnet add package Moq                         # Mocking library
dotnet add package FluentAssertions            # Readable assertions
dotnet add package Microsoft.AspNetCore.Mvc.Testing  # Integration testing
dotnet add package Testcontainers.MsSql        # Spin up real SQL Server in Docker for tests
dotnet add package Bogus                       # Generate realistic fake data
dotnet add package AutoFixture                 # Auto-generate test data
```

---

## 17.3 Unit Tests – Business Logic

Unit tests verify one unit of behavior in complete isolation. All dependencies (DB, email, etc.) are mocked.

### Testing Domain Entities:
```csharp
using BankingCA.Domain.Entities;
using BankingCA.Domain.Enums;
using BankingCA.Domain.Exceptions;
using BankingCA.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace BankingCA.Tests.Domain;

public class AccountTests
{
    // ─── Naming Convention: Method_Scenario_ExpectedResult ────────────────

    [Fact]
    public void Open_WithValidInitialDeposit_ShouldCreateAccount()
    {
        // Arrange
        var initialDeposit = new Money(1000m);

        // Act
        var account = Account.Open(
            customerId:     1,
            accountNumber:  "ACC-000001",
            type:           AccountType.Savings,
            initialDeposit: initialDeposit);

        // Assert
        account.Should().NotBeNull();
        account.AccountNumber.Should().Be("ACC-000001");
        account.Balance.Amount.Should().Be(1000m);
        account.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Open_WithBelowMinimumDeposit_ShouldThrowDomainException()
    {
        // Arrange – Savings account minimum is 500
        var insufficientDeposit = new Money(100m);

        // Act & Assert
        var act = () => Account.Open(1, "ACC-000001", AccountType.Savings, insufficientDeposit);

        act.Should().Throw<DomainException>()
           .WithMessage("*below minimum*");
    }

    [Theory]
    [InlineData(500, 200, 300)]   // Sufficient balance
    [InlineData(1000, 500, 500)]  // Exact amount
    public void Debit_WithSufficientBalance_ShouldReduceBalance(
        decimal startBalance, decimal debitAmount, decimal expectedBalance)
    {
        // Arrange
        var account = Account.Open(1, "ACC-000001", AccountType.Savings, new Money(startBalance));

        // Act
        account.Debit(new Money(debitAmount));

        // Assert
        account.Balance.Amount.Should().Be(expectedBalance);
    }

    [Fact]
    public void Debit_WhenInsufficientFunds_ShouldThrowDomainException()
    {
        // Arrange
        var account = Account.Open(1, "ACC-000001", AccountType.Savings, new Money(500m));

        // Act & Assert
        var act = () => account.Debit(new Money(400m));  // Would leave 100, below 500 minimum

        act.Should().Throw<DomainException>()
           .WithMessage("*minimum balance*");
    }

    [Fact]
    public void Debit_WhenAccountClosed_ShouldThrowDomainException()
    {
        // Arrange – create and manually close the account
        var account = Account.Open(1, "ACC-000001", AccountType.Current, new Money(5000m));
        account.Debit(new Money(5000m));  // Drain balance to 0
        account.Close();

        // Act & Assert
        var act = () => account.Debit(new Money(100m));

        act.Should().Throw<DomainException>().WithMessage("*closed*");
    }

    [Fact]
    public void Credit_ShouldRaiseDomainEvent()
    {
        // Arrange
        var account = Account.Open(1, "ACC-000001", AccountType.Savings, new Money(500m));
        account.ClearDomainEvents();  // Clear the OpenedEvent

        // Act
        account.Credit(new Money(1000m));

        // Assert – domain event was raised
        account.DomainEvents.Should().ContainSingle()
               .Which.Should().BeOfType<AccountCreditedDomainEvent>();
    }
}
```

### Testing Value Objects:
```csharp
public class MoneyTests
{
    [Fact]
    public void Money_WithNegativeAmount_ShouldThrow()
    {
        var act = () => new Money(-100m);
        act.Should().Throw<ArgumentException>().WithMessage("*negative*");
    }

    [Fact]
    public void Add_SameAmounts_ShouldReturnSum()
    {
        var m1 = new Money(1000m);
        var m2 = new Money(500m);

        var result = m1.Add(m2);

        result.Amount.Should().Be(1500m);
    }

    [Fact]
    public void Add_DifferentCurrencies_ShouldThrow()
    {
        var inr = new Money(1000m, "INR");
        var usd = new Money(100m, "USD");

        var act = () => inr.Add(usd);

        act.Should().Throw<InvalidOperationException>().WithMessage("*mix currencies*");
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_ShouldBeEqual()
    {
        var m1 = new Money(1000m, "INR");
        var m2 = new Money(1000m, "INR");

        m1.Should().Be(m2);        // Value Object equality
        (m1 == m2).Should().BeTrue();
    }
}
```

---

## 17.4 Unit Tests – Command Handlers

```csharp
using BankingCA.Application.Accounts.Commands.Deposit;
using BankingCA.Application.Common;
using BankingCA.Domain.Entities;
using BankingCA.Domain.Enums;
using BankingCA.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BankingCA.Tests.Application.Accounts;

public class DepositCommandHandlerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock;
    private readonly Mock<IIdempotencyService>   _idempotencyMock;
    private readonly Mock<ILogger<DepositCommandHandler>> _loggerMock;
    private readonly DepositCommandHandler _handler;

    public DepositCommandHandlerTests()
    {
        _dbContextMock   = new Mock<IApplicationDbContext>();
        _idempotencyMock = new Mock<IIdempotencyService>();
        _loggerMock      = new Mock<ILogger<DepositCommandHandler>>();

        _handler = new DepositCommandHandler(
            _dbContextMock.Object,
            _idempotencyMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ValidDeposit_ShouldReturnSuccess()
    {
        // Arrange
        var account = Account.Open(1, "ACC-000001", AccountType.Savings, new Money(500m));

        // Setup mock DbContext to return our test account
        var accounts = CreateMockDbSet(new[] { account });
        _dbContextMock.Setup(db => db.Accounts).Returns(accounts.Object);
        _dbContextMock.Setup(db => db.Transactions).Returns(CreateMockDbSet<Transaction>().Object);
        _dbContextMock.Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()))
                      .ReturnsAsync(1);

        _idempotencyMock.Setup(s => s.GetAsync<DepositResponse>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                        .ReturnsAsync((DepositResponse?)null);

        var command = new DepositCommand("ACC-000001", 1000m, "Test deposit", null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.AccountNumber.Should().Be("ACC-000001");
        result.Value.NewBalance.Should().Be(1500m);
        account.Balance.Amount.Should().Be(1500m);  // Verify domain object was mutated
    }

    [Fact]
    public async Task Handle_AccountNotFound_ShouldReturnFailure()
    {
        // Arrange – empty account collection
        var accounts = CreateMockDbSet(Array.Empty<Account>());
        _dbContextMock.Setup(db => db.Accounts).Returns(accounts.Object);

        var command = new DepositCommand("ACC-NONEXISTENT", 1000m, null, null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ACCOUNT_NOT_FOUND");
    }

    [Fact]
    public async Task Handle_IdempotentRequest_ShouldReturnCachedResult()
    {
        // Arrange – cache already has a result for this key
        var cachedResponse = new DepositResponse("ACC-000001", 1500m, "TXN-001", DateTime.UtcNow);
        _idempotencyMock.Setup(s => s.GetAsync<DepositResponse>("key-123", It.IsAny<CancellationToken>()))
                        .ReturnsAsync(cachedResponse);

        var command = new DepositCommand("ACC-000001", 1000m, null, "key-123");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert – returned cached result without hitting DB
        result.IsSuccess.Should().BeTrue();
        result.Value!.TransactionReference.Should().Be("TXN-001");
        _dbContextMock.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // Helper: Create a mock DbSet<T>
    private static Mock<DbSet<T>> CreateMockDbSet<T>(IEnumerable<T>? items = null)
        where T : class
    {
        var data = (items ?? Array.Empty<T>()).AsQueryable();
        var mockSet = new Mock<DbSet<T>>();
        mockSet.As<IAsyncEnumerable<T>>()
               .Setup(m => m.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
               .Returns(new TestAsyncEnumerator<T>(data.GetEnumerator()));
        mockSet.As<IQueryable<T>>().Setup(m => m.Provider)
               .Returns(new TestAsyncQueryProvider<T>(data.Provider));
        mockSet.As<IQueryable<T>>().Setup(m => m.Expression).Returns(data.Expression);
        mockSet.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(data.ElementType);
        mockSet.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(data.GetEnumerator());
        return mockSet;
    }
}
```

---

## 17.5 Integration Tests with TestContainers

Integration tests use a **real SQL Server** running in Docker, started automatically by TestContainers. This gives you confidence that your EF Core configuration, migrations, and queries actually work against a real database.

```powershell
dotnet add package Testcontainers.MsSql
```

### Custom WebApplicationFactory:
```csharp
using BankingCA.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace BankingCA.Tests.Integration;

/// <summary>
/// Shared test infrastructure: starts a SQL Server container once per test class.
/// Replaces the production DbContext with a test database.
/// </summary>
public class BankingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Strong!Password123")
        .Build();

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the production DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<BankingDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            // Replace with a TestContainers SQL Server
            services.AddDbContext<BankingDbContext>(options =>
                options.UseSqlServer(_sqlContainer.GetConnectionString()));

            // Apply migrations to the test database
            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BankingDbContext>();
            db.Database.Migrate();
        });
    }

    public new async Task DisposeAsync()
    {
        await _sqlContainer.StopAsync();
    }
}
```

### Integration Test – Customer Endpoint:
```csharp
using System.Net;
using System.Net.Http.Json;
using BankingCA.Application.Customers.Commands.CreateCustomer;
using FluentAssertions;
using Xunit;

namespace BankingCA.Tests.Integration.Customers;

[Collection("Integration")]
public class CreateCustomerIntegrationTests : IClassFixture<BankingApiFactory>
{
    private readonly HttpClient _client;
    private readonly BankingApiFactory _factory;

    public CreateCustomerIntegrationTests(BankingApiFactory factory)
    {
        _factory = factory;
        _client  = factory.CreateClient();
    }

    [Fact]
    public async Task CreateCustomer_WithValidData_ShouldReturn201Created()
    {
        // Arrange
        var command = new CreateCustomerCommand(
            FirstName:   "Rajesh",
            LastName:    "Kumar",
            Email:       $"rajesh.{Guid.NewGuid():N}@bank.com",  // Unique email per test
            PhoneNumber: "9876543210",
            NationalId:  "ABCDE1234F",
            Address:     "123, MG Road, Bengaluru",
            DateOfBirth: new DateTime(1990, 5, 15));

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/customers", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var result = await response.Content.ReadFromJsonAsync<CreateCustomerResponse>();
        result.Should().NotBeNull();
        result!.FullName.Should().Be("Rajesh Kumar");
        result.Id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CreateCustomer_WithDuplicateEmail_ShouldReturn400BadRequest()
    {
        // Arrange – create a customer first
        var email = $"duplicate.{Guid.NewGuid():N}@bank.com";
        var firstRequest = BuildRequest(email);
        await _client.PostAsJsonAsync("/api/v1/customers", firstRequest);

        // Act – create another customer with the same email
        var secondRequest = BuildRequest(email);
        var response = await _client.PostAsJsonAsync("/api/v1/customers", secondRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("DUPLICATE_EMAIL");
    }

    [Fact]
    public async Task CreateCustomer_WithInvalidEmail_ShouldReturn400WithValidationErrors()
    {
        // Arrange
        var command = BuildRequest("not-an-email");

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/customers", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var content = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        content!.Errors.Should().ContainKey("Email");
    }

    private static CreateCustomerCommand BuildRequest(string email) => new(
        FirstName:   "Test",
        LastName:    "User",
        Email:       email,
        PhoneNumber: "9876543210",
        NationalId:  "TEST123456",
        Address:     "Test Address",
        DateOfBirth: new DateTime(1990, 1, 1));
}
```

---

## 17.6 Integration Test – Account Operations:
```csharp
public class AccountOperationsIntegrationTests : IClassFixture<BankingApiFactory>
{
    private readonly HttpClient _client;

    public AccountOperationsIntegrationTests(BankingApiFactory factory)
    {
        // Create authenticated client (add JWT token)
        _client = factory.CreateClient();
        // In a real scenario, obtain a JWT and add it:
        // _client.DefaultRequestHeaders.Authorization =
        //     new AuthenticationHeaderValue("Bearer", await GetTestToken(factory));
    }

    [Fact]
    public async Task Deposit_ThenWithdraw_BalanceShouldBeCorrect()
    {
        // Arrange – open an account
        var openAccountResponse = await _client.PostAsJsonAsync("/api/v1/accounts", new
        {
            CustomerId     = 1,
            AccountType    = 1,    // Savings
            InitialDeposit = 10000m
        });

        var account = await openAccountResponse.Content.ReadFromJsonAsync<AccountDto>();

        // Act – Deposit
        var depositResponse = await _client.PostAsJsonAsync(
            $"/api/v1/accounts/{account!.AccountNumber}/deposit",
            new { Amount = 5000m, Description = "Test deposit" });

        // Act – Withdraw
        var withdrawResponse = await _client.PostAsJsonAsync(
            $"/api/v1/accounts/{account.AccountNumber}/withdraw",
            new { Amount = 2000m, Description = "Test withdrawal" });

        // Assert
        depositResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        withdrawResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var finalState = await _client.GetFromJsonAsync<AccountDto>(
            $"/api/v1/accounts/{account.AccountNumber}");

        // 10000 + 5000 - 2000 = 13000
        finalState!.Balance.Should().Be(13000m);
    }

    [Fact]
    public async Task Transfer_ShouldDebitSourceAndCreditDestination()
    {
        var fromAccount = /* ... open account with 10000 ... */;
        var toAccount   = /* ... open account with 5000  ... */;

        var transferResponse = await _client.PostAsJsonAsync(
            $"/api/v1/accounts/{fromAccount.AccountNumber}/transfer",
            new { ToAccountNumber = toAccount.AccountNumber, Amount = 3000m });

        transferResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var from = await _client.GetFromJsonAsync<AccountDto>($"/api/v1/accounts/{fromAccount.AccountNumber}");
        var to   = await _client.GetFromJsonAsync<AccountDto>($"/api/v1/accounts/{toAccount.AccountNumber}");

        from!.Balance.Should().Be(7000m);   // 10000 - 3000
        to!.Balance.Should().Be(8000m);     // 5000 + 3000
    }
}
```

---

## 17.7 Testing MediatR Pipeline Behaviors

```csharp
public class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_WhenValidationFails_ShouldThrowValidationException()
    {
        // Arrange
        var validator  = new DepositCommandValidator();
        var validators = new IValidator<DepositCommand>[] { validator };
        var behavior   = new ValidationBehavior<DepositCommand, Result<DepositResponse>>(validators);

        var invalidCommand = new DepositCommand("INVALID-ACC", -100m, null, null);
        RequestHandlerDelegate<Result<DepositResponse>> next = () => Task.FromResult(Result<DepositResponse>.Success(null!));

        // Act
        var act = async () => await behavior.Handle(invalidCommand, next, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<ValidationException>();
        exception.Which.Errors.Should().Contain(e => e.PropertyName == "Amount");
        exception.Which.Errors.Should().Contain(e => e.PropertyName == "AccountNumber");
    }

    [Fact]
    public async Task Handle_WhenValidationPasses_ShouldCallNext()
    {
        var validator  = new DepositCommandValidator();
        var validators = new IValidator<DepositCommand>[] { validator };
        var behavior   = new ValidationBehavior<DepositCommand, Result<DepositResponse>>(validators);

        var validCommand = new DepositCommand("ACC-000001", 1000m, "Valid deposit", null);
        var nextCalled   = false;
        RequestHandlerDelegate<Result<DepositResponse>> next = () =>
        {
            nextCalled = true;
            return Task.FromResult(Result<DepositResponse>.Success(null!));
        };

        await behavior.Handle(validCommand, next, CancellationToken.None);

        nextCalled.Should().BeTrue();
    }
}
```

---

## 17.8 Using Bogus for Realistic Test Data

```csharp
using Bogus;

namespace BankingCA.Tests.Common;

public static class TestDataFactory
{
    private static readonly Faker Faker = new("en_IN");  // Indian locale

    public static CreateCustomerCommand ValidCustomerCommand() =>
        new Faker<CreateCustomerCommand>()
            .CustomInstantiator(f => new CreateCustomerCommand(
                FirstName:   f.Name.FirstName(),
                LastName:    f.Name.LastName(),
                Email:       f.Internet.Email(),
                PhoneNumber: f.Phone.PhoneNumber("9#########"),
                NationalId:  f.Random.AlphaNumeric(10).ToUpper(),
                Address:     f.Address.FullAddress(),
                DateOfBirth: f.Date.Past(40, DateTime.Now.AddYears(-18))))
            .Generate();

    public static List<CreateCustomerCommand> ValidCustomerCommands(int count) =>
        Enumerable.Range(0, count)
                  .Select(_ => ValidCustomerCommand())
                  .ToList();
}

// Usage in tests:
[Fact]
public async Task CreateCustomers_BulkInsert_ShouldAllSucceed()
{
    var commands = TestDataFactory.ValidCustomerCommands(50);

    var tasks   = commands.Select(cmd => _client.PostAsJsonAsync("/api/v1/customers", cmd));
    var results = await Task.WhenAll(tasks);

    results.Should().AllSatisfy(r =>
        r.StatusCode.Should().Be(HttpStatusCode.Created));
}
```

---

## 17.9 Code Coverage and Test Running

```powershell
# Run all tests
dotnet test

# Run with code coverage
dotnet test --collect:"XPlat Code Coverage"

# Generate HTML coverage report
dotnet tool install --global dotnet-reportgenerator-globaltool
reportgenerator -reports:**/coverage.cobertura.xml -targetdir:coverage-report -reporttypes:Html

# Run specific test class
dotnet test --filter "FullyQualifiedName~AccountTests"

# Run integration tests only
dotnet test --filter "Category=Integration"
```

### CI Coverage Gate:
```yaml
# azure-pipelines.yml (or .github/workflows/ci.yml)
- name: Run Tests
  run: dotnet test --collect:"XPlat Code Coverage"

- name: Coverage Gate
  run: |
    # Fail build if coverage drops below 80%
    reportgenerator -reports:**/coverage.cobertura.xml -reporttypes:Badges
    coverage=$(cat coverage-report/badge_linecoverage.svg | grep -oP '(?<=<text)[^<]*(?=</text>)' | tail -1)
    echo "Coverage: $coverage"
    if (( $(echo "$coverage < 80" | bc -l) )); then
      echo "Coverage below 80%! Build failed."
      exit 1
    fi
```

---

## 17.10 Interview Questions (Phase 17)

**Beginner:**
1. What is the difference between a unit test and an integration test?
2. What is mocking? What library is used for mocking in .NET?
3. What does FluentAssertions add over standard xUnit assertions?

**Intermediate:**
1. What is TestContainers and why is it better than an in-memory database for integration testing?
2. How do you test MediatR command handlers in isolation?
3. What is the Arrange-Act-Assert pattern and why is it important for readable tests?

**Senior/Architect:**
1. How do you test a banking transfer that involves two accounts atomically? What are the consistency concerns in integration tests?
2. Describe a testing strategy for a banking API with 50,000 test cases. How do you keep the test suite fast?
3. How do you test authentication and authorization in integration tests without a real identity provider?

---

> Phase 17 Complete. Continue to Phase 18.
