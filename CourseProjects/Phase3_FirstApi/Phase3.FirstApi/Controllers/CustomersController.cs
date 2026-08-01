using Microsoft.AspNetCore.Mvc;
using Phase3.FirstApi.DTOs;
using Phase3.FirstApi.Services;

namespace Phase3.FirstApi.Controllers;

/// <summary>
/// Handles all CRUD operations for bank customers.
/// Route: api/v1/customers
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(ICustomerService customerService,
                               ILogger<CustomersController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves all customers.
    /// </summary>
    /// <returns>List of customers.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCustomers()
    {
        var customers = await _customerService.GetAllCustomersAsync();
        return Ok(customers);
    }

    /// <summary>
    /// Retrieves a single customer by their unique identifier.
    /// </summary>
    /// <param name="id">The customer's unique ID.</param>
    [HttpGet("{id:int}", Name = "GetCustomerById")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCustomerById([FromRoute] int id)
    {
        var customer = await _customerService.GetCustomerByIdAsync(id);

        if (customer is null)
            return NotFound(new { Message = $"Customer with Id {id} was not found." });

        return Ok(customer);
    }

    /// <summary>
    /// Creates a new customer account.
    /// </summary>
    /// <param name="dto">Customer creation data.</param>
    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerDto dto)
    {
        var created = await _customerService.CreateCustomerAsync(dto);

        // Returns 201 Created with a Location header pointing to the new resource.
        return CreatedAtAction(nameof(GetCustomerById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Partially updates a customer (email and/or phone number).
    /// </summary>
    /// <param name="id">Customer ID.</param>
    /// <param name="dto">Fields to update.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCustomer([FromRoute] int id, [FromBody] UpdateCustomerDto dto)
    {
        var updated = await _customerService.UpdateCustomerAsync(id, dto);

        if (updated is null)
            return NotFound(new { Message = $"Customer with Id {id} was not found." });

        return Ok(updated);
    }

    /// <summary>
    /// Deletes a customer by ID.
    /// </summary>
    /// <param name="id">Customer ID to delete.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCustomer([FromRoute] int id)
    {
        var deleted = await _customerService.DeleteCustomerAsync(id);

        if (!deleted)
            return NotFound(new { Message = $"Customer with Id {id} was not found." });

        return NoContent();
    }
}
