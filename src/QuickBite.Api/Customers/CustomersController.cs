using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Customers;
using QuickBite.Application.Customers.BrowseCustomers;
using QuickBite.Application.Customers.GetCustomer;
using QuickBite.Application.Customers.SignUpCustomer;

namespace QuickBite.Api.Customers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    /// <summary>Sign up a customer (US-09). The email is stored in lower case and must be unique.</summary>
    [HttpPost]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerDto>> SignUp(
        SignUpCustomerRequest request,
        [FromServices] ICommandHandler<SignUpCustomerCommand, CustomerDto> handler,
        CancellationToken cancellationToken)
    {
        var customer = await handler.HandleAsync(
            new SignUpCustomerCommand(request.FullName, request.Email, request.Phone), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { customerId = customer.Id }, customer);
    }

    /// <summary>List customers, optionally filtered by name or email, with sorting and paging.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<CustomerDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<CustomerDto>> Browse(
        [FromQuery] BrowseCustomersRequest request,
        [FromServices] IQueryHandler<BrowseCustomersQuery, PagedResult<CustomerDto>> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(
            new BrowseCustomersQuery(request.Name, request.Email, request.SortBy, request.SortDirection, request.Page, request.PageSize),
            cancellationToken);

    /// <summary>View a customer.</summary>
    [HttpGet("{customerId:guid}")]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<CustomerDto> GetById(
        Guid customerId,
        [FromServices] IQueryHandler<GetCustomerQuery, CustomerDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new GetCustomerQuery(customerId), cancellationToken);
}
