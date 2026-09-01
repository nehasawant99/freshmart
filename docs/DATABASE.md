# FreshMart Database

## 1. Overview

FreshMart uses **SQL Server** with **Entity Framework Core** for persistent data storage.

Database access is handled through:

```text
Data/ApplicationDbContext.cs
```

The application also uses **ASP.NET Core Identity**, which stores authentication and authorization data in the same database.

---

## 2. Database Architecture

```text
                    SQL Server
                        │
             ApplicationDbContext
                        │
        ┌───────────────┼────────────────┐
        │               │                │
     Identity       Application       Application
      Tables           Tables           Relations
        │               │                │
        ▼               ▼                ▼
 Users / Roles    Products / Orders    Payments
                  Categories           OrderItems
```

---

## 3. Application Entities

FreshMart currently defines these application entities:

```text
Category
Product
Order
OrderItem
Payment
```

`CartItem` is used for the session-based shopping cart and is not represented as a persistent database entity.

---

## 4. Entity Relationships

The main application relationships are:

```text
Category
   │
   │ 1
   │
   └──────────< Product
                 │
                 │
                 │ referenced by
                 ▼
              OrderItem
                 │
                 │
Order ───────────┘
  │
  │ 1
  │
  └────────── Payment
```

Conceptually:

```text
Category 1 ──── * Product

Order 1 ─────── * OrderItem

Order 1 ─────── 1 Payment
```

---

## 5. Category

`Category` represents a grocery product category.

The current seed data contains:

```text
1. Fruits
2. Vegetables
3. Dairy
4. Bakery
5. Snacks
```

Categories are seeded through Entity Framework Core's `HasData()` configuration.

---

## 6. Product

`Product` represents an item available for purchase.

The current product model supports information such as:

```text
Product ID
Name
Description
Price
Stock Quantity
Image URL
Category
Availability
Row Version
```

Product price precision is configured as:

```csharp
.HasPrecision(18, 2)
```

This provides two decimal places for monetary values.

---

## 7. Product Stock

Inventory is stored using:

```text
StockQuantity
```

The application checks stock during both cart operations and checkout.

During successful checkout:

```text
Available Stock
      ↓
Validate Requested Quantity
      ↓
StockQuantity -= Ordered Quantity
```

Stock deduction is performed as part of the checkout transaction.

---

## 8. Product Concurrency

Products contain a `RowVersion` property configured as an EF Core row-version concurrency token:

```csharp
modelBuilder.Entity<Product>()
    .Property(p => p.RowVersion)
    .IsRowVersion();
```

This provides optimistic concurrency control.

When two operations attempt to update the same product concurrently, Entity Framework Core can detect a conflicting update through:

```text
DbUpdateConcurrencyException
```

FreshMart handles this exception during checkout and asks the customer to review the cart.

Detailed testing is documented in:

```text
docs/STOCK-CONCURRENCY.md
```

---

## 9. Order

`Order` represents a customer's completed checkout request.

An order contains information related to:

```text
Customer
Order Date
Subtotal
Delivery Charge
Total
Delivery Information
Order Status
Order Items
Payment
```

The current checkout process initially creates the order with:

```text
Status = Pending
```

---

## 10. Order Items

`OrderItem` represents an individual product within an order.

An order can contain multiple order items:

```text
Order
 ├── OrderItem
 ├── OrderItem
 └── OrderItem
```

Order items preserve information including:

```text
Product ID
Product Name
Price
Quantity
```

The product name and price are stored with the order item so that the order retains the purchase information associated with the transaction.

---

## 11. Payment

`Payment` represents the payment associated with an order.

The relationship is one-to-one:

```text
Order
  │
  └── Payment
```

The relationship is configured using `OrderId` as the payment foreign key.

```csharp
modelBuilder.Entity<Order>()
    .HasOne(o => o.Payment)
    .WithOne(p => p.Order)
    .HasForeignKey<Payment>(p => p.OrderId)
    .OnDelete(DeleteBehavior.Cascade);
```

Therefore, an order can have one associated payment record.

---

## 12. Payment State

The current payment workflow uses these states:

```text
Pending
Paid
Failed
Expired
```

The payment record includes information such as:

```text
Order
Amount
Payment Method
Status
Transaction ID
Payment Date
Expiration Time
```

The payment amount is based on the order total.

---

## 13. Payment Expiration

A new payment is given an expiration time of 15 minutes:

```text
Current UTC Time
       +
   15 minutes
       ↓
ExpiresAt
```

When a pending payment reaches its expiration time:

```text
Payment → Expired
Order   → Cancelled
```

Payment lifecycle details are documented separately in:

```text
docs/PAYMENT.md
```

---

## 14. Identity Tables

`ApplicationDbContext` inherits from:

```csharp
IdentityDbContext<IdentityUser, IdentityRole, string>
```

Therefore, ASP.NET Core Identity tables are also part of the database.

These support:

* User accounts
* Roles
* User-role relationships
* Authentication data
* Account lockout information
* Other Identity-managed data

FreshMart currently uses two application roles:

```text
Admin
Customer
```

---

## 15. Cart Storage

The shopping cart is different from persistent application entities.

`CartItem` is managed by `CartService` using ASP.NET Core Session.

```text
Customer
   ↓
CartService
   ↓
Session
```

The cart is not stored as an `Order` until checkout.

At checkout:

```text
Session Cart
     ↓
Order
     +
OrderItems
     +
Payment
```

---

## 16. Checkout Transaction

Checkout uses an explicit database transaction.

The transaction covers the critical order and inventory operations:

```text
Begin Transaction
      ↓
Create Order
      ↓
Create Order Items
      ↓
Validate Products
      ↓
Validate Availability
      ↓
Validate Stock
      ↓
Deduct Stock
      ↓
Save Changes
      ↓
Commit
```

If an error occurs:

```text
Rollback
```

This prevents a partially completed checkout from being committed.

---

## 17. Database Migrations

Entity Framework Core migrations are stored in:

```text
Migrations/
```

Current migration history includes:

```text
CreateCategoriesAndProducts
SeedFreshMartProducts
AddIdentity
AddOrders
AddProductConcurrency
AddPayment
AddPaymentExpiry
```

The migration history reflects the major stages of database development.

---

## 18. Seed Data

The database model currently seeds five categories and six initial products.

### Categories

```text
Fruits
Vegetables
Dairy
Bakery
Snacks
```

### Initial Products

```text
Fresh Apples
Fresh Bananas
Potatoes
Fresh Milk
Brown Bread
Potato Chips
```

Seed data is configured inside `ApplicationDbContext.OnModelCreating()`.

---

## 19. Data Consistency

FreshMart uses several mechanisms to protect data consistency:

### Transactions

Checkout uses a database transaction for order creation and stock changes.

### Optimistic Concurrency

Product `RowVersion` detects conflicting updates.

### Foreign Keys

Relationships between orders, order items, payments, products, and categories are represented through EF Core relationships.

### Validation

Application logic validates:

```text
Product existence
Product availability
Stock quantity
Payment state
Order state
User ownership
```

Detailed consistency testing is documented in:

```text
docs/DATA-CONSISTENCY.md
```

---

## 20. Database Validation Status

The database structure is implemented, but the following still require explicit testing:

```text
[ ] Entity relationship validation
[ ] Foreign-key behavior
[ ] Cascade-delete behavior
[ ] Stock concurrency
[ ] Concurrent cancellation
[ ] Transaction rollback
[ ] Duplicate order prevention
[ ] Payment/order consistency
[ ] Payment idempotency
[ ] Database constraint validation
```

These tests will be performed before the feature branch is merged into `main`.
