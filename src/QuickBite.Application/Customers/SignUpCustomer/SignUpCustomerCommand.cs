using FluentValidation;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers.SignUpCustomer;

public sealed record SignUpCustomerCommand(string? FullName, string? Email, string? Phone);

internal sealed class SignUpCustomerCommandValidator : AbstractValidator<SignUpCustomerCommand>
{
    public SignUpCustomerCommandValidator()
    {
        RuleFor(c => c.FullName)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Full name is required.")
            .MaximumLength(Customer.FullNameMaxLength).WithMessage($"Full name must be at most {Customer.FullNameMaxLength} characters.");

        // The format rules live on the value objects, so the validator and the domain cannot disagree.
        RuleFor(c => c.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .Must(Domain.Customers.Email.IsValid).WithMessage(Domain.Customers.Email.FormatMessage);

        RuleFor(c => c.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Phone is required.")
            .Must(PhoneNumber.IsValid).WithMessage(PhoneNumber.FormatMessage);
    }
}

internal sealed class SignUpCustomerCommandHandler(
    ICustomerRepository customers,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<SignUpCustomerCommand, CustomerDto>
{
    public async Task<CustomerDto> HandleAsync(SignUpCustomerCommand command, CancellationToken cancellationToken)
    {
        var email = Email.Create(command.Email);

        // Gives a clear message in the normal case. Two sign-ups racing each other are caught by the
        // unique index instead, and reported with the same exception.
        if (await customers.EmailExistsAsync(email, cancellationToken))
        {
            throw new DuplicateEmailException(email);
        }

        var customer = Customer.SignUp(command.FullName, email, PhoneNumber.Create(command.Phone), clock.GetUtcNow());

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
