# 003 Customers

## Overview

Customers sign up with their full name, email address and phone number so they can place orders. One email
address can belong to only one customer, regardless of letter case. Covers user story US-09 (Sprint 1,
Part B). A customer's order history (US-12) is part of spec 004.

## Changelog

| Version | Date       | Status  | Summary                               | Plan                                                                                                       |
| ------- | ---------- | ------- | ------------------------------------- | ---------------------------------------------------------------------------------------------------------- |
| v2      | 2026-12-21 | shipped | List customers with name and email filters, sorting and paging | — |
| v1      | 2026-12-19 | shipped | Customer sign-up (US-09)              | [2026-12-19T1430--01-customer-sign-up](../../plans/003-customers/2026-12-19T1430--01-customer-sign-up.md) |

## Business Scope

- **Problem.** Orders must belong to a known customer, and the platform must be able to tell customers
  apart by email.
- **Stakeholders.** Customer.
- **Success looks like.** A customer signs up once with valid details and can then place orders;
  signing up twice with the same email in any casing is refused with a clear conflict.

## Out of Scope

- Passwords, login, email verification (authentication is out of scope).
- Editing or deleting a customer.
- Addresses and multiple phone numbers.

## Functional Requirements

1. A customer can sign up with a full name (required, at most 100 characters), an email address (required,
   valid format, at most 254 characters) and a phone number (required, exactly 10 digits). (US-09 AC1)
2. The system shall store the email trimmed and in lower case.
3. The system shall reject a sign-up whose email is already registered, in any mix of upper and lower case,
   with `409 Conflict`. (US-09 AC2)
4. The system shall record the date and time the customer joined. (US-09 AC3)
5. The system shall respond to a successful sign-up with `201 Created`, the customer and a `Location` header
   pointing to the customer.
6. Anyone can fetch a customer by id; the system shall return `404` for an unknown id.
7. The system shall enforce email uniqueness in the database as well, so two simultaneous sign-ups with
   the same email cannot both succeed.
8. Anyone can list customers one page at a time, optionally filtered by part of the full name (any letter
   case) and by a whole email address (any letter case), sorted by `name` (default) or `joinedAt`, `asc`
   (default) or `desc`. An unknown sort field or direction, or a malformed email filter, is a `400`. (v2)

## Design Goals

### Ranked goals

1. **DG-001 One customer per email, guaranteed.** Uniqueness holds even under concurrent requests.
2. **DG-002 Self-validating values.** An `Email` or `PhoneNumber` object cannot exist in an invalid state.
3. **DG-003 Friendly errors.** Format problems come back as `400` with field messages, before any database
   work.

### Trade-offs accepted

- DG-001: the handler checks for an existing email first (clear message, the common case) and the unique
  index catches the rare race. Two mechanisms for one rule.
- DG-002: value objects need EF Core value converters.
- DG-003: format rules exist in both the validator and the value objects.

### Non-goals

- Validating that an email address actually receives mail.
- International phone formats.

### Decision heuristics

- Phone numbers are digits only: no `+91`, spaces or dashes. Clients strip formatting before sending.
- An email that differs only in case is the same email.

## Constraints

- Email unique regardless of case; phone exactly 10 digits (assignment validation table).
- Duplicate email is `409` (assignment error table).

## Decision Records

**DR-001 Normalise email to lower case in the `Email` value object.** Uniqueness then becomes a plain
unique index on `email`. Rejected: PostgreSQL `citext` column (adds an extension and hides the rule in the
database); a unique index on `lower(email)` with the original casing stored (works, but every lookup must
remember to lower-case).

**DR-002 Translate the unique-index violation into `DuplicateEmailException`.** `QuickBiteDbContext` catches
PostgreSQL error `23505` on `ix_customers_email` and throws the same exception the handler's pre-check throws,
so clients always see the same `409`.

**DR-003 Pragmatic email format check.** One `@`, non-empty local part, a domain containing a dot, no
whitespace, at most 254 characters. Rejected: a full RFC 5322 regex (unreadable, and still no guarantee the
mailbox exists).

**DR-004 A GET endpoint for one customer.** Not in a story, but it gives the `201` a real `Location` and lets
the `.http` file show the customer.

## Technical Design

### API endpoints

| Method | Route | Body | Success | Errors |
| --- | --- | --- | --- | --- |
| POST | `/api/customers` | `SignUpCustomerRequest` | `201` `CustomerDto`, `Location: /api/customers/{id}` | 400, 409 |
| GET | `/api/customers` | `name`, `email`, `sortBy`, `sortDirection`, `page`, `pageSize` (v2) | `200` `PagedResult<CustomerDto>` | 400 |
| GET | `/api/customers/{customerId}` | | `200` `CustomerDto` | 404 |

### DTOs

```text
SignUpCustomerRequest  { fullName: string, email: string, phone: string }
CustomerDto            { id, fullName, email, phone, joinedAt }
```

### Domain model

```text
Email (value object, Domain/Customers)
  const MaxLength = 254
  Value: string                          trimmed, lower case
  static Create(string) -> Email         throws DomainValidationException on bad format

PhoneNumber (value object)
  Value: string                          exactly 10 digits
  static Create(string) -> PhoneNumber

Customer : Entity
  const FullNameMaxLength = 100
  FullName: string, Email: Email, Phone: PhoneNumber, JoinedAt: DateTimeOffset
  static SignUp(fullName, email, phone, joinedAt) -> Customer

DuplicateEmailException : ConflictException   (409)   "A customer with email '{email}' already exists."

ICustomerRepository
  Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct)          used by spec 004 (order placement shows the name)
  Task<bool> EmailExistsAsync(Email email, CancellationToken ct)
  void Add(Customer customer)
```

### Database

```mermaid
erDiagram
  customers {
    uuid id PK
    varchar(100) full_name "not null"
    varchar(254) email "not null, unique (ix_customers_email)"
    varchar(10) phone "not null"
    timestamptz joined_at "not null"
  }
```

`Email` and `PhoneNumber` are mapped with value converters to their string value. Migration: `AddCustomers`.

### Validation rules

| Field | Rule | Message |
| --- | --- | --- |
| `fullName` | not empty after trim, at most 100 | "Full name is required." / "Full name must be at most 100 characters." |
| `email` | not empty, at most 254, valid format (DR-003) | "Email is required." / "Email must be a valid email address." |
| `phone` | exactly 10 digits | "Phone is required." / "Phone must be exactly 10 digits." |

### Commands and queries

| Use case | Type | Handler location | Notes |
| --- | --- | --- | --- |
| `SignUpCustomerCommand(FullName, Email, Phone)` → `CustomerDto` | command | Application/Customers | `Email.Create`; `EmailExistsAsync` → `DuplicateEmailException`; `Customer.SignUp`; save |
| `GetCustomerQuery(CustomerId)` → `CustomerDto` | query | Infrastructure/Customers | 404 if missing |
| `BrowseCustomersQuery(Name, Email, SortBy, SortDirection, Page, PageSize)` → `PagedResult<CustomerDto>` (v2) | query | Infrastructure/Customers | name by `ILIKE` with wildcards escaped; email normalised and matched exactly (unique index); id tie-break; one page mapped in memory because email and phone are value-converted |

### Unit tests (`tests/QuickBite.UnitTests/Customers/`)

- `EmailTests`: lower-cases and trims; rejects empty, whitespace inside, missing `@`, missing domain dot, too
  long; equality ignores original casing.
- `PhoneNumberTests`: accepts 10 digits; rejects 9, 11, letters, spaces, `+91` prefix.
- `CustomerTests`: sign-up sets fields and join time; guards on full name.
- `SignUpCustomerCommandValidatorTests`: each rule.
- `SignUpCustomerCommandHandlerTests`: happy path; existing email throws `DuplicateEmailException` and saves
  nothing.

### Integration tests (`tests/QuickBite.IntegrationTests/Customers/`)

- `SignUpCustomerTests`: `201` + `Location`; email returned lower-case; `400` per field; same email in
  different case gives `409`.
- `GetCustomerTests`: `200`; unknown id `404`.
- `BrowseCustomersTests` (v2): default name order; each sort; name filter ignores case and treats `%` literally;
  email filter in any case; paging; `400` per invalid parameter.
- Persistence test: two customers with the same email saved through separate contexts, skipping the
  handler's check, gives `DuplicateEmailException` from the unique index.
