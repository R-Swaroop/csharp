using Phase3.FirstApi.DTOs;
using Phase3.FirstApi.Models;

namespace Phase3.FirstApi.Services;

/// <summary>
/// In-memory implementation of ICustomerService.
/// In later phases this will delegate to a repository backed by SQL Server / EF Core.
/// </summary>
public class CustomerService : ICustomerService
{
    // Static list simulates a database for this phase only.
    private static readonly List<Customer> _customers = new()
    {
        new Customer
        {
            Id = 1, FirstName = "Rajesh", LastName = "Kumar",
            Email = "rajesh.kumar@example.com", PhoneNumber = "9876543210",
            DateOfBirth = new DateTime(1985, 5, 20)
        },
        new Customer
        {
            Id = 2, FirstName = "Priya", LastName = "Sharma",
            Email = "priya.sharma@example.com", PhoneNumber = "9823456789",
            DateOfBirth = new DateTime(1990, 8, 15)
        }
    };

    private static int _nextId = 3;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(ILogger<CustomerService> logger)
    {
        _logger = logger;
    }

    public Task<IEnumerable<CustomerDto>> GetAllCustomersAsync()
    {
        _logger.LogInformation("Fetching all customers. Count: {Count}", _customers.Count);
        return Task.FromResult(_customers.Select(MapToDto));
    }

    public Task<CustomerDto?> GetCustomerByIdAsync(int id)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);
        if (customer is null)
            _logger.LogWarning("Customer {CustomerId} not found", id);

        return Task.FromResult(customer is null ? null : MapToDto(customer));
    }

    public Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Id      = _nextId++,
            FirstName  = dto.FirstName,
            LastName   = dto.LastName,
            Email      = dto.Email,
            PhoneNumber = dto.PhoneNumber,
            DateOfBirth = dto.DateOfBirth,
            CreatedAt  = DateTime.UtcNow
        };

        _customers.Add(customer);
        _logger.LogInformation("Customer created. Id: {CustomerId}", customer.Id);
        return Task.FromResult(MapToDto(customer));
    }

    public Task<CustomerDto?> UpdateCustomerAsync(int id, UpdateCustomerDto dto)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);
        if (customer is null) return Task.FromResult<CustomerDto?>(null);

        if (dto.Email is not null)       customer.Email       = dto.Email;
        if (dto.PhoneNumber is not null) customer.PhoneNumber = dto.PhoneNumber;

        _logger.LogInformation("Customer {CustomerId} updated", id);
        return Task.FromResult<CustomerDto?>(MapToDto(customer));
    }

    public Task<bool> DeleteCustomerAsync(int id)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);
        if (customer is null) return Task.FromResult(false);

        _customers.Remove(customer);
        _logger.LogInformation("Customer {CustomerId} deleted", id);
        return Task.FromResult(true);
    }

    // Private helper – maps domain entity to DTO.
    // In later phases, AutoMapper replaces this.
    private static CustomerDto MapToDto(Customer c) => new()
    {
        Id          = c.Id,
        FullName    = c.FullName,
        Email       = c.Email,
        PhoneNumber = c.PhoneNumber
    };
}
