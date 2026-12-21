using FluentValidation.TestHelper;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using QuickBite.Application.Common.Persistence;
using QuickBite.Application.Customers.SignUpCustomer;
using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Customers;

public class SignUpCustomerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 30, 0, TimeSpan.Zero);

    private readonly SignUpCustomerCommandValidator _validator = new();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SignUpCustomerCommand Command(
        string? fullName = "Priya Sharma", string? email = "priya@example.com", string? phone = "9876543210") =>
        new(fullName, email, phone);

    private SignUpCustomerCommandHandler Handler() => new(_customers, _unitOfWork, new FakeTimeProvider(Now));

    [Fact]
    public void Validator_ValidCommand_Passes()
    {
        _validator.TestValidate(Command(fullName: new string('p', 100))).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null, "Full name is required.")]
    [InlineData("  ", "Full name is required.")]
    public void Validator_MissingFullName_Fails(string? fullName, string message)
    {
        _validator.TestValidate(Command(fullName: fullName)).ShouldHaveValidationErrorFor(c => c.FullName).WithErrorMessage(message);
    }

    [Fact]
    public void Validator_FullNameOver100Characters_Fails()
    {
        _validator.TestValidate(Command(fullName: new string('p', 101)))
            .ShouldHaveValidationErrorFor(c => c.FullName).WithErrorMessage("Full name must be at most 100 characters.");
    }

    [Theory]
    [InlineData(null, "Email is required.")]
    [InlineData("", "Email is required.")]
    [InlineData("priya.example.com", "Email must be a valid email address.")]
    public void Validator_InvalidEmail_Fails(string? email, string message)
    {
        _validator.TestValidate(Command(email: email)).ShouldHaveValidationErrorFor(c => c.Email).WithErrorMessage(message);
    }

    [Theory]
    [InlineData(null, "Phone is required.")]
    [InlineData(" ", "Phone is required.")]
    [InlineData("+919876543210", "Phone must be exactly 10 digits.")]
    public void Validator_InvalidPhone_Fails(string? phone, string message)
    {
        _validator.TestValidate(Command(phone: phone)).ShouldHaveValidationErrorFor(c => c.Phone).WithErrorMessage(message);
    }

    [Fact]
    public async Task Handler_NewEmail_AddsCustomerAndSaves()
    {
        var dto = await Handler().HandleAsync(Command(email: " Priya@Example.com "), Ct);

        dto.FullName.ShouldBe("Priya Sharma");
        dto.Email.ShouldBe("priya@example.com");
        dto.Phone.ShouldBe("9876543210");
        dto.JoinedAt.ShouldBe(Now);
        _customers.Received(1).Add(Arg.Is<Customer>(c => c.Id == dto.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Handler_EmailExists_ThrowsAndSavesNothing()
    {
        _customers.EmailExistsAsync(Email.Create("priya@example.com"), Ct).Returns(true);

        var ex = await Should.ThrowAsync<DuplicateEmailException>(() => Handler().HandleAsync(Command(email: "PRIYA@example.com"), Ct));

        ex.Message.ShouldBe("A customer with email 'priya@example.com' already exists.");
        _customers.DidNotReceive().Add(Arg.Any<Customer>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
