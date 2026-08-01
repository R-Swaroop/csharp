# Phase 17: Testing — Q&A Practice

> **Focus:** Unit Testing, Integration Testing, xUnit, Moq, WebApplicationFactory, AAA pattern.

---

## Q1: Unit Testing with Moq & xUnit

**Question:** Write a unit test for a `TransferService` method using xUnit and Moq following the AAA (Arrange, Act, Assert) pattern.

**Answer:**

```csharp
public class TransferServiceTests
{
    private readonly Mock<IAccountRepository> _accountRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly TransferService _service;

    public TransferServiceTests()
    {
        _accountRepoMock = new Mock<IAccountRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _service = new TransferService(_accountRepoMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Transfer_WithInsufficientBalance_ShouldThrowBusinessRuleException()
    {
        // ARRANGE
        var fromAccount = new Account(id: 1, balance: 100);
        var toAccount = new Account(id: 2, balance: 500);

        _accountRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                        .ReturnsAsync(fromAccount);
        _accountRepoMock.Setup(x => x.GetByIdAsync(2, It.IsAny<CancellationToken>()))
                        .ReturnsAsync(toAccount);

        // ACT & ASSERT
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ExecuteTransferAsync(fromAccountId: 1, toAccountId: 2, amount: 200));

        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
```

---

## Q2: Integration Testing with WebApplicationFactory

**Question:** How do you test an API controller endpoint using `WebApplicationFactory<Program>` in xUnit?

**Answer:**

```csharp
public class CustomerApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CustomerApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCustomer_ReturnsSuccessStatusCodeAndCustomerDto()
    {
        // ACT
        var response = await _client.GetAsync("/api/customers/1");

        // ASSERT
        response.EnsureSuccessStatusCode(); // Status 200 OK
        var customer = await response.Content.ReadFromJsonAsync<CustomerDto>();

        Assert.NotNull(customer);
        Assert.Equal(1, customer.Id);
    }
}
```
