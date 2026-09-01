# FreshMart Admin Flow

## 1. Overview

FreshMart provides a separate administrative area for managing and monitoring the application.

Admin functionality is protected using ASP.NET Core Identity role-based authorization.

```text
Admin User
    ↓
Authenticated
    ↓
Admin Role
    ↓
Admin Dashboard
```

---

## 2. Admin Authentication

The application seeds an `Admin` role and an administrator account through `IdentitySeeder`.

The admin must authenticate before accessing administrative pages.

Administrative access is protected with:

```csharp
[Authorize(Roles = "Admin")]
```

A normal customer cannot access the admin dashboard.

---

## 3. Admin Dashboard

The admin dashboard currently displays:

```text
Total Products
Total Orders
Total Customers
Total Sales
Recent Orders
```

The dashboard also displays the five most recent orders.

```text
Admin Dashboard
       │
       ├── Product Count
       ├── Order Count
       ├── Customer Count
       ├── Total Sales
       └── Recent Orders
```

---

## 4. Product Information

The admin dashboard obtains the current product count directly from the database.

```text
Products Table
      ↓
Count Products
      ↓
Display Product Count
```

Product availability and inventory are part of the application product model.

---

## 5. Customer Information

The dashboard obtains customers through the ASP.NET Core Identity `Customer` role.

```text
Identity Users
      ↓
Users in Customer Role
      ↓
Customer Count
```

The current implementation counts users assigned to the `Customer` role.

---

## 6. Order Information

The dashboard obtains the total number of orders from the database.

```text
Orders
  ↓
Count
  ↓
Admin Dashboard
```

The five newest orders are displayed based on order date.

```text
Orders
  ↓
OrderByDescending(OrderDate)
  ↓
Take(5)
  ↓
Recent Orders
```

---

## 7. Sales Information

The dashboard calculates total sales from order totals.

```text
Orders
   ↓
Order Total
   ↓
Sum
   ↓
Total Sales
```

The current implementation uses the total value of all orders when calculating the dashboard sales figure.

**Validation required:** confirm whether cancelled orders should be excluded from this calculation.

---

## 8. Order Status Management

Admin order management includes validation for order-status updates.

The application does not allow arbitrary unsupported status transitions.

Current order states used by the application include:

```text
Pending
Confirmed
Cancelled
```

Payment processing additionally uses:

```text
Pending
Paid
Failed
Expired
```

The exact allowed administrative transitions should be verified during the final testing phase.

---

## 9. Payment Information

Administrators can view payment information associated with orders.

Payment information includes data such as:

```text
Payment Status
Payment Method
Amount
Transaction ID
Payment Date
Expiration
```

This allows the admin to inspect the payment state associated with an order.

---

## 10. Order and Payment Relationship

An order has an associated payment record.

```text
Order
  │
  └── Payment
```

The admin order view can therefore use the order's payment information to understand the current payment state.

---

## 11. Customer Order Cancellation

Customers can cancel eligible orders themselves.

Admin functionality must be tested separately to ensure administrative status changes do not create inconsistent inventory or payment states.

Important cases include:

```text
Admin changes order status
        ↓
Does inventory change?
        ↓
Does payment state remain valid?
        ↓
Does cancellation restore stock?
```

These cases belong to the final data-consistency validation.

---

## 12. Authorization Boundary

The application separates customer and administrator access.

```text
                    Application
                         │
              ┌──────────┴──────────┐
              │                     │
          Customer                 Admin
              │                     │
        Customer Pages         Admin Pages
              │                     │
        Own Orders             All Admin Data
```

The admin dashboard requires the `Admin` role.

Customer-specific pages additionally verify the authenticated user's identity when accessing orders.

---

## 13. Admin Access Test

The following authorization cases must be tested:

```text
[ ] Anonymous user → Admin page
[ ] Customer → Admin page
[ ] Admin → Admin page
[ ] Invalid/unknown role → Admin page
```

Expected behavior:

```text
Anonymous / Customer
        ↓
Access Denied / Redirect

Admin
        ↓
Admin Dashboard
```

---

## 14. Admin Flow Summary

```text
Admin Login
     ↓
Identity Authentication
     ↓
Admin Role Validation
     ↓
Admin Dashboard
     │
     ├── View Product Count
     ├── View Customer Count
     ├── View Order Count
     ├── View Total Sales
     └── View Recent Orders
              │
              ↓
        Order Management
              │
              └── Payment Information
```

---

## 15. Validation Status

The following admin scenarios require final end-to-end validation:

```text
[ ] Admin login
[ ] Customer blocked from admin
[ ] Anonymous user blocked from admin
[ ] Dashboard statistics
[ ] Recent orders
[ ] Sales calculation
[ ] Admin order status updates
[ ] Payment information display
[ ] Invalid status transition
[ ] Cancellation and inventory consistency
[ ] Admin/customer authorization boundaries
```

Results should be recorded in:

```text
docs/TESTING.md
```
