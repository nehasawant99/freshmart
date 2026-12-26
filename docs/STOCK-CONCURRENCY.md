# FreshMart Stock & Concurrency

## 1. Overview

FreshMart manages product inventory through `Product.StockQuantity`.

Checkout validates the current database stock before deducting inventory.

The application also uses **optimistic concurrency control** through an EF Core `RowVersion` property to detect conflicting stock updates.

---

## 2. Stock Lifecycle

```text
Product Stock
     ↓
Customer Adds Product
     ↓
Cart Quantity
     ↓
Checkout
     ↓
Validate Current Database Stock
     ↓
Deduct Stock
     ↓
Save Changes
```

The cart does **not** permanently reserve stock.

Stock is actually deducted during checkout.

---

## 3. Cart Stock Validation

When a customer increases a product quantity in the cart, `CartService` checks the current product.

```text
Increase Quantity
       ↓
Find Product
       ↓
Product Exists?
       ↓
IsAvailable?
       ↓
Quantity < StockQuantity?
       ↓
Increase Quantity
```

If any validation fails, the cart quantity is not increased.

---

## 4. Checkout Stock Validation

Checkout performs another stock check against the database.

This is important because the stock may have changed after the product was added to the cart.

For every cart item:

```text
Product Exists
      ↓
Product Available
      ↓
Enough Stock
      ↓
Deduct Quantity
```

The application does not rely only on the quantity stored in the session cart.

---

## 5. Stock Deduction

During checkout:

```text
product.StockQuantity -= item.Quantity;
```

Example:

```text
Before:
Stock = 10
Order = 3

After:
Stock = 7
```

The stock update is saved together with the order transaction.

---

## 6. Database Transaction

Checkout starts an explicit database transaction before creating the order and changing stock.

```text
Begin Transaction
       ↓
Create Order
       ↓
Create Order Items
       ↓
Validate Products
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

This prevents the checkout operation from being partially committed.

---

## 7. Optimistic Concurrency

`Product.RowVersion` is configured as an EF Core row-version concurrency token.

```csharp
modelBuilder.Entity<Product>()
    .Property(p => p.RowVersion)
    .IsRowVersion();
```

The database therefore tracks the version of a product row.

Conceptually:

```text
Product
 ├── StockQuantity
 └── RowVersion
```

When the row is changed by another transaction, the row version changes.

---

## 8. Concurrent Checkout Scenario

Consider two customers attempting to purchase the last available units.

```text
Customer A                 Customer B
     │                           │
     ▼                           ▼
Read Stock                    Read Stock
     │                           │
     ▼                           ▼
Attempt Update               Attempt Update
     │                           │
     └──────────┬────────────────┘
                ▼
        Database Concurrency
             Check
                │
        ┌───────┴───────┐
        │               │
     One succeeds    Conflict
                        │
                        ▼
             DbUpdateConcurrencyException
```

The losing operation should not silently overwrite the successful stock update.

---

## 9. Concurrency Exception Handling

Checkout explicitly catches:

```csharp
DbUpdateConcurrencyException
```

The customer receives a message explaining that the product was purchased by another customer and should review the cart.

The transaction is rolled back.

```text
Concurrency Conflict
        ↓
Rollback
        ↓
Show Error
        ↓
Customer Reviews Cart
```

---

## 10. Why Both Transaction and RowVersion?

These mechanisms solve related but different problems.

### Transaction

Protects the group of database operations as one unit.

```text
Order
+
Order Items
+
Stock Changes
```

### RowVersion

Detects conflicting updates to the same product row.

```text
Product A
   ↓
Customer 1 updates
   +
Customer 2 updates
   ↓
Conflict detected
```

Together they provide stronger protection than using either mechanism alone.

---

## 11. Order Cancellation and Stock Restoration

When a customer cancels an eligible order, FreshMart restores the ordered quantity.

```text
Cancelled Order
      ↓
Read Order Items
      ↓
Find Products
      ↓
Stock += Ordered Quantity
      ↓
Order = Cancelled
      ↓
Save Changes
```

Example:

```text
Before Cancellation:
Stock = 7
Ordered Quantity = 3

After Cancellation:
Stock = 10
```

---

## 12. Important Concurrency Case: Cancellation

Cancellation also modifies product stock.

This creates an important test case:

```text
Customer A → Cancels Order
Customer B → Purchases Product
```

Both operations may attempt to modify the same product inventory.

This must be tested to verify that concurrent cancellation and checkout do not produce an incorrect final stock value.

---

## 13. Important Test Scenarios

### Test 1 — Normal Checkout

```text
Stock = 10
Cart = 3

Expected:
Order created
Stock = 7
```

### Test 2 — Exact Stock

```text
Stock = 5
Cart = 5

Expected:
Checkout succeeds
Stock = 0
```

### Test 3 — Insufficient Stock

```text
Stock = 5
Cart = 6

Expected:
Checkout rejected
Stock = 5
No successful order
```

### Test 4 — Product Disabled

```text
IsAvailable = false

Expected:
Checkout rejected
Stock unchanged
```

### Test 5 — Product Deleted/Unavailable

```text
Product missing from database

Expected:
Checkout rejected
Transaction rolled back
```

### Test 6 — Concurrent Checkout

```text
Two customers
     ↓
Same product
     ↓
Limited stock
     ↓
Simultaneous checkout
```

Expected:

* No negative stock
* No silent stock overwrite
* Conflicting update detected
* Failed transaction rolled back

### Test 7 — Cancellation

```text
Order Quantity = 3
Stock = 7

Cancel Order

Expected:
Stock = 10
Order = Cancelled
```

### Test 8 — Concurrent Cancellation + Purchase

```text
Cancellation
     +
New Purchase
     ↓
Same Product
```

Expected:

* Database remains consistent
* No lost stock update
* No negative stock
* Correct final inventory

---

## 14. Negative Stock Protection

The application checks:

```text
item.Quantity > product.StockQuantity
```

before deducting inventory.

Therefore, a normal checkout request should not intentionally deduct more stock than is currently available.

Concurrency testing is still required to verify this under simultaneous requests.

---

## 15. Current Protection

| Protection                        | Implemented |
| --------------------------------- | ----------- |
| Cart stock check                  | Yes         |
| Checkout stock check              | Yes         |
| Product availability check        | Yes         |
| Product existence check           | Yes         |
| Database transaction              | Yes         |
| RowVersion                        | Yes         |
| Concurrency exception handling    | Yes         |
| Stock restoration on cancellation | Yes         |
| Concurrent checkout testing       | Pending     |
| Concurrent cancellation testing   | Pending     |
| Negative-stock stress testing     | Pending     |

---

## 16. Validation Goal

The final inventory validation should prove:

```text
Stock never becomes negative
        +
No successful order exceeds available stock
        +
Concurrent updates are detected
        +
Failed transactions do not partially modify data
        +
Cancelled orders restore inventory correctly
```

Actual test results should be recorded in:

```text
docs/TESTING.md
```
