using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Customers;
using QuickBite.Application.Customers.GetCustomer;
using QuickBite.Domain.Customers;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Customers;

internal sealed class GetCustomerQueryHandler(QuickBiteDbContext db) : IQueryHandler<GetCustomerQuery, CustomerDto>
{
    // Email and phone are value-converted, so EF Core cannot read their Value inside a SQL projection.
    // Loading the one row untracked and mapping it in memory costs the same.
    public async Task<CustomerDto> HandleAsync(GetCustomerQuery query, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == query.CustomerId, cancellationToken)
            ?? throw NotFoundException.For<Customer>(query.CustomerId);

        return CustomerDto.From(customer);
    }
}
