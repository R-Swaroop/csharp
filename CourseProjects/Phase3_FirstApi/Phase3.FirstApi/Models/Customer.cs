namespace Phase3.FirstApi.Models;

/// <summary>
/// Domain entity representing a bank customer.
/// NEVER expose this directly from API controllers – always map to a DTO.
/// </summary>
public class Customer
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed property – never stored in the database.
    public string FullName => $"{FirstName} {LastName}";
}
