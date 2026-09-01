# FreshMart Security

## 1. Overview

FreshMart uses ASP.NET Core Identity, role-based authorization, input validation, user-ownership checks, and database concurrency controls to protect application operations.

This document describes the security mechanisms currently implemented and the areas that still require validation.

---

## 2. Authentication

FreshMart uses **ASP.NET Core Identity** for authentication.

Identity manages:

* User accounts
* Login
* Logout
* Password validation
* Account lockout
* Roles

Protected pages use authentication requirements such as:

```csharp
[Authorize]
```

---

## 3. Password Policy

The application requires passwords to meet the following requirements:

```text id="0v0j2x"
Minimum length: 8 characters
Digit: Required
Uppercase: Required
Lowercase: Required
Non-alphanumeric character: Required
```

This policy is configured in `Program.cs`.

---

## 4. Account Lockout

FreshMart configures account lockout using ASP.NET Core Identity.

Current settings:

```text id="4k1mca"
Maximum failed attempts: 5
Lockout duration: 15 minutes
```

This reduces the risk of repeated password-guessing attempts against an account.

---

## 5. Role-Based Authorization

FreshMart currently uses two roles:

```text id="2s7n4h"
Admin
Customer
```

Administrative pages require:

```csharp id="e1g8kv"
[Authorize(Roles = "Admin")]
```

Therefore:

```text id="1z8b9d"
Anonymous User → No Admin Access
Customer       → No Admin Access
Admin          → Admin Access
```

---

## 6. User Ownership Validation

Customer order operations verify both:

```text id="r0qg1d"
Order ID
+
Authenticated User ID
```

For example, the application retrieves an order using the authenticated user's ID rather than relying only on the supplied order ID.

This protects against a customer attempting to access another customer's order by changing the URL parameter.

---

## 7. Checkout Authorization

Checkout is protected using:

```csharp id="p1jv7n"
[Authorize]
```

The application also obtains the authenticated user's ID from the claims principal before creating an order.

```text id="w9zq2h"
Authenticated User
        ↓
User ID from Claims
        ↓
Create Order for User
```

---

## 8. Input Validation

Checkout uses ASP.NET Core model validation.

Validated fields include:

### Full Name

* Required
* 2–100 characters
* Restricted to the configured name pattern

### Phone Number

* Required
* Exactly 10 digits
* Indian mobile-number format

### Address

* Required
* 5–250 characters

### City

* Required
* 2–50 characters
* Restricted to the configured city pattern

### Pincode

* Required
* Exactly 6 digits

### Payment Method

* Required

Invalid input prevents checkout from proceeding.

---

## 9. Product Availability Validation

Checkout does not trust the cart alone.

For every cart item, the database product is checked again.

```text id="m4f2qj"
Cart Product
     ↓
Database Lookup
     ↓
Exists?
     ↓
Available?
     ↓
Enough Stock?
     ↓
Continue Checkout
```

This protects against products becoming unavailable or stock changing after the item was added to the cart.

---

## 10. Inventory Concurrency Protection

Products use an EF Core row-version concurrency token.

```csharp id="1g3p7h"
.Property(p => p.RowVersion)
.IsRowVersion();
```

If another operation modifies the same product before the current update is saved, EF Core can raise:

```text id="e7k2qp"
DbUpdateConcurrencyException
```

Checkout handles this exception and prevents the conflicting operation from silently overwriting the stock update.

Detailed validation is documented in:

```text id="q1n9cx"
docs/STOCK-CONCURRENCY.md
```

---

## 11. Database Transactions

Checkout uses an explicit database transaction.

The transaction covers:

```text id="z5q8k4"
Order Creation
      +
Order Items
      +
Stock Deduction
```

If validation or database updating fails:

```text id="d6x2pp"
Rollback
```

If everything succeeds:

```text id="g7c1nm"
Save Changes
     ↓
Commit
```

This reduces the risk of an order being created while its inventory update fails.

---

## 12. Payment State Protection

The payment workflow validates payment state before processing.

Important checks include:

```text id="w1y5qs"
Paid payment
    ↓
Cannot be paid again

Expired payment
    ↓
Cannot be processed normally

Failed payment
    ↓
Can be retried

Pending payment
    ↓
Can be processed if not expired
```

The payment flow also checks that the payment belongs to an order owned by the authenticated user.

---

## 13. Duplicate Payment Protection

If a payment is already:

```text id="0v4r8n"
Paid
```

a subsequent payment request does not generate another transaction.

Instead, the customer is redirected to order confirmation.

This provides application-level protection against a basic duplicate payment request.

**Further idempotency testing is still required.**

---

## 14. Session Cart

The shopping cart is stored using ASP.NET Core Session through `CartService`.

The cart is therefore separated from the persistent order database.

```text id="7t8m3z"
Session Cart
     ↓
Checkout
     ↓
Database Order
```

The cart is cleared after successful order creation and transaction commit.

---

## 15. HTTPS

The application uses HTTPS redirection:

```csharp id="x9k2ds"
app.UseHttpsRedirection();
```

In non-development environments, the application also enables HSTS:

```csharp id="3m6j8p"
app.UseHsts();
```

Production HTTPS configuration should still be verified during deployment testing.

---

## 16. Authentication Middleware Order

The request pipeline places authentication before authorization:

```csharp id="5q1b7v"
app.UseAuthentication();
app.UseAuthorization();
```

This is required so that authorization policies can evaluate the authenticated user's identity and roles.

---

## 17. Sensitive Configuration

The application expects sensitive configuration values such as the database connection string and admin password to come from configuration.

These values should **not be committed to Git**.

The repository should contain only safe configuration examples or empty placeholders.

Production secrets should be supplied through environment-specific configuration or a secure secret-management mechanism.

---

## 18. Admin Account

The `IdentitySeeder` creates the administrator account from configuration.

It reads:

```text id="q8m4pv"
AdminAccount:Email
AdminAccount:Password
```

The password must satisfy the configured Identity password policy.

The administrator is assigned the:

```text id="5z9w3a"
Admin
```

role.

**Important:** the actual administrator password must never be stored in source control.

---

## 19. Security Boundaries

The main security boundaries are:

```text id="m6x2d0"
                    Request
                       │
                       ▼
                 Authentication
                       │
             ┌─────────┴─────────┐
             │                   │
         Customer              Admin
             │                   │
       User ownership       Admin role
             │                   │
             ▼                   ▼
      Customer operations   Admin operations
```

---

## 20. Current Security Validation

The following tests still need to be performed:

```text id="8d3j2n"
[ ] Anonymous access to protected pages
[ ] Customer access to admin page
[ ] Admin access to admin page
[ ] Invalid login attempts
[ ] Account lockout
[ ] Weak password rejection
[ ] Cross-user order access
[ ] Invalid order IDs
[ ] Checkout validation bypass attempts
[ ] Product availability manipulation
[ ] Stock manipulation
[ ] Concurrent checkout
[ ] Duplicate payment requests
[ ] Expired payment requests
[ ] Payment state manipulation
[ ] Session/cart tampering
[ ] HTTPS behavior
[ ] Production secret configuration
```

---

## 21. Known Security Limitations

The current implementation is a learning/project implementation and should not be treated as a production payment system.

Important limitations include:

* Payment processing is simulated.
* Payment idempotency requires deeper validation.
* Inventory concurrency requires end-to-end testing.
* Production secret management must be configured separately.
* Security headers and deployment hardening require further review.
* Rate limiting has not yet been validated.
* CSRF protection should be explicitly verified for all state-changing operations.

---

## 22. Security Goal

The goal of the final security review is:

```text id="k4x8q2"
Authenticate
     ↓
Authorize
     ↓
Validate Input
     ↓
Verify Ownership
     ↓
Validate Database State
     ↓
Protect Transactions
     ↓
Handle Concurrency
     ↓
Validate Payment State
     ↓
Test Failure Cases
```

Security findings should be fixed only when reproduced and confirmed during testing.
