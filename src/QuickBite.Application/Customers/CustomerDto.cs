using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

public sealed record CustomerDto(Guid Id, string FullName, string Email, string Phone, DateTimeOffset JoinedAt)
{
    public static CustomerDto From(Customer customer) =>
        new(customer.Id, customer.FullName, customer.Email.Value, customer.Phone.Value, customer.JoinedAt);
}
