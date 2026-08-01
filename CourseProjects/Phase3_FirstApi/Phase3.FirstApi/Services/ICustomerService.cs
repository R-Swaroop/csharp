using Phase3.FirstApi.DTOs;

namespace Phase3.FirstApi.Services;

/// <summary>
/// Contract for customer operations. The controller depends on this interface,
/// not the concrete implementation – enabling testability and loose coupling.
/// </summary>
public interface ICustomerService
{
    Task<IEnumerable<CustomerDto>> GetAllCustomersAsync();
    Task<CustomerDto?> GetCustomerByIdAsync(int id);
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto);
    Task<CustomerDto?> UpdateCustomerAsync(int id, UpdateCustomerDto dto);
    Task<bool> DeleteCustomerAsync(int id);
}
