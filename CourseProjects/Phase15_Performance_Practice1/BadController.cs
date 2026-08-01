using System.Linq;
using Microsoft.AspNetCore.Mvc;

namespace PerformancePractice
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly DummyDbContext _dbContext;

        public CustomersController()
        {
            _dbContext = new DummyDbContext();
        }

        [HttpGet("with-accounts")]
        public IActionResult GetCustomersWithAccounts()
        {
            // BAD: Synchronous blocking call (wastes a thread pool thread)
            var customers = _dbContext.Customers.ToList();

            // BAD: N+1 Query Problem
            // If there are 1,000 customers, this runs 1,000 additional queries!
            foreach (var customer in customers)
            {
                customer.Accounts = _dbContext.Accounts
                                              .Where(a => a.CustomerId == customer.Id)
                                              .ToList();
            }

            return Ok(customers);
        }
    }

    // --- Dummy Models for Compilation Purposes ---
    public class DummyDbContext
    {
        public System.Collections.Generic.List<Customer> Customers { get; set; } = new();
        public System.Collections.Generic.List<Account> Accounts { get; set; } = new();
    }

    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public System.Collections.Generic.List<Account> Accounts { get; set; }
    }

    public class Account
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public decimal Balance { get; set; }
    }
}
