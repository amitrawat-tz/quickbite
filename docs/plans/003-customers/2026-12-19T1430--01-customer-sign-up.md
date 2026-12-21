# Plan 01: Customer sign-up

## Reference to Spec

**Spec:** [`docs/specs/003-customers/spec.md`](../../specs/003-customers/spec.md), v1
**Created:** 2026-12-19

## Checklist

- [x] Plan 000-platform/01 complete (Part B can start once Part A is shipped).
- [x] Confirmed in review 2026-12-19: full name has no length limit in the brief; this plan uses 100 characters.
- [x] Confirmed in review 2026-12-19: phone is exactly 10 digits with no `+91`, spaces or dashes.
- [x] Confirmed in review 2026-12-19: emails are stored lower-case (returned lower-case too).
- [x] Changed during implementation (2026-12-19):
  - One file per use case, as in plans 001 and 002: `CustomerDto.From` replaces `CustomerMappings.cs`, and the
    request record sits in `CustomersController.cs`.
  - `ICustomerRepository.GetByIdAsync` dropped: no use case loads a customer to change it (spec 003 updated).
    Plan 004 brought it back for the customer's name on a new order and removed the unused `ExistsAsync`.
  - `GetCustomerQueryHandler` loads the row untracked and maps it in memory, because EF Core cannot read
    `Email.Value` of a value-converted property inside a SQL projection.
  - `DuplicateEmailException` takes the database exception as its inner exception on the race path, so the
    cause is kept for logs.
  - The race test lives in `Common/SaveChangesTranslationTests` with three negative cases (another unique
    index, a foreign key, a concurrency error), which show only the email index is translated.
  - The `.http` sign-up uses `{{$randomInt}}` in the email so the file can be run repeatedly.
- Unblocks: plan 004 (orders need customers).
- Layers touched: `Domain/Customers`, `Application/Customers`, `Infrastructure/Customers`, `Api/Customers`,
  `Persistence/QuickBiteDbContext` (unique violation translation), `Persistence/Migrations`, `SampleDataSeeder`.

## Technical Design

### Files

```text
src/QuickBite.Domain/Customers/
  Customer.cs  Email.cs  PhoneNumber.cs  DuplicateEmailException.cs  ICustomerRepository.cs
src/QuickBite.Application/Customers/
  CustomerDto.cs
  SignUpCustomer/  SignUpCustomerCommand.cs   (command, validator, handler)
  GetCustomer/     GetCustomerQuery.cs
src/QuickBite.Infrastructure/Customers/
  CustomerConfiguration.cs  CustomerRepository.cs  GetCustomerQueryHandler.cs
src/QuickBite.Api/Customers/
  CustomersController.cs   (with SignUpCustomerRequest)
```

### Value objects

```csharp
public sealed record Email
{
    public const int MaxLength = 254;
    public string Value { get; }
    private Email(string value) => Value = value;

    public static Email Create(string? value)
    {
        var normalized = value?.Trim().ToLowerInvariant();
        if (!IsValid(normalized)) throw new DomainValidationException(nameof(Email), "Email must be a valid email address.");
        return new Email(normalized!);
    }

    public static bool IsValid(string? value) => ...;   // DR-003 rules, reused by the validator
}
```

`PhoneNumber` follows the same pattern with `^[0-9]{10}$` (a `[GeneratedRegex]`). The validators call
`Email.IsValid` and `PhoneNumber.IsValid` so the format rule exists once.

### Persistence

`CustomerConfiguration`: table `customers`; `Email` and `Phone` with `HasConversion(e => e.Value, v => Email.Create(v))`;
`HasIndex(c => c.Email).IsUnique().HasDatabaseName("ix_customers_email")`.
`EmailExistsAsync(email)` is `AnyAsync(c => c.Email == email)`; EF compares the converted string.

Unique violation translation in `QuickBiteDbContext.SaveChangesAsync`:

```csharp
catch (DbUpdateException ex) when (ex.InnerException is PostgresException
    { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_customers_email" })
{
    throw new DuplicateEmailException();
}
```

`DuplicateEmailException` has two constructors: with the email (handler pre-check, message names it) and
without (database race, generic message).

## Tasks

- [x] Domain: `Email`, `PhoneNumber`, `Customer`, `DuplicateEmailException`, `ICustomerRepository`.
- [x] Unit tests: `EmailTests`, `PhoneNumberTests`, `CustomerTests`.
- [x] Commit: "Add Customer aggregate and value objects".
- [x] Application: `CustomerDto`, mappings, sign-up command + validator + handler, `GetCustomerQuery`.
- [x] Unit tests: validator and handler.
- [x] Commit: "Add customer sign-up command".
- [x] Infrastructure: `CustomerConfiguration`, `CustomerRepository`, `DbSet<Customer> Customers`,
      `GetCustomerQueryHandler`, unique violation translation.
- [x] Migration: `dotnet ef migrations add AddCustomers ...`.
- [x] Api: `CustomersController` (sign up, get by id) and request record.
- [x] Seed: 3 customers (Priya Sharma, Rahul Verma, Ananya Iyer; `@example.com` emails).
- [x] Integration tests: `SignUpCustomerTests`, `GetCustomerTests`, `CustomerPersistenceTests`.
- [x] `.http`: US-09 including invalid fields and duplicate email in different case.
- [x] Commit: "Add customer endpoints, migration and sample customers".
- [x] Update spec 003 changelog row to `shipped`.

## Test Plan

| FR | Test(s) |
| --- | --- |
| 1 | `CustomerTests.SignUp_InvalidFullName_Throws`, `EmailTests`, `PhoneNumberTests` (theories), `SignUpCustomerCommandValidatorTests`, `SignUpCustomerTests.SignUp_InvalidField_Returns400` (theory) |
| 2 | `EmailTests.Create_TrimsAndLowerCases`, `SignUpCustomerTests.SignUp_ReturnsLowerCaseEmail` |
| 3 | `SignUpCustomerCommandHandlerTests.Handle_EmailExists_ThrowsAndSavesNothing`, `SignUpCustomerTests.SignUp_SameEmailDifferentCase_Returns409` |
| 4 | `CustomerTests.SignUp_RecordsJoinTime`, integration body asserts `joinedAt` |
| 5 | `SignUpCustomerTests.SignUp_ValidBody_Returns201WithLocation` |
| 6 | `GetCustomerTests.GetById_Existing_Returns200`, `GetById_Unknown_Returns404` |
| 7 | `CustomerPersistenceTests.SaveChanges_DuplicateEmailRace_ThrowsDuplicateEmailException` |

Coverage gate stays at 100%.
