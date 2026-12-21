using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Customers;

internal sealed class CustomerRepository(QuickBiteDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    // Email is already lower case, so this is a plain equality check that uses the unique index.
    public Task<bool> EmailExistsAsync(Email email, CancellationToken cancellationToken) =>
        db.Customers.AnyAsync(c => c.Email == email, cancellationToken);

    public void Add(Customer customer) => db.Customers.Add(customer);
}
