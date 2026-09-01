# FreshMart Data Consistency

## 1. Overview

FreshMart manages several related pieces of data during shopping and checkout:

```text id="g8q7v2"
Cart
 ↓
Order
 ↓
Order Items
 ↓
Product Stock
 ↓
Payment
```

The application must keep these states consistent when operations succeed, fail, are cancelled, or occur concurrently.

---

## 2. Main Consistency Rules

FreshMart should maintain these rules:

```text id="8f3j2p"
Order exists
    ↓
Order Items exist

Order exists
    ↓
Payment exists

Successful checkout
    ↓
Stock is deducted

Order cancellation
    ↓
Stock is restored

Successful payment
    ↓
Order becomes Confirmed

Expired payment
    ↓
Order becomes Cancelled
```

These rules must be validated during integration testing.

---

## 3. Checkout Consistency

Checkout performs multiple database operations.

```text id="yq3s8k"
Create Order
     +
Create Order Items
     +
Create Payment
     +
Deduct Stock
```

These operations should produce a consistent database state.

The critical order/stock operations are wrapped in a database transaction.

```text id="x3d6a1"
Begin Transaction
       ↓
Create Order
       ↓
Create Order Items
       ↓
Validate Stock
       ↓
Deduct Stock
       ↓
Save
       ↓
Commit
```

If checkout fails:

```text id="v0j3de"
Rollback
```

---

## 4. Successful Checkout

Expected state after successful checkout:

```text id="r3p4q7"
Order
 ├── Status = Pending
 ├── Order Items = Created
 └── Payment = Pending

Product
 └── Stock = Previous Stock - Ordered Quantity

Cart
 └── Cleared
```

The customer is then redirected to the payment page.

---

## 5. Failed Checkout

If a product does not exist, is unavailable, or has insufficient stock:

```text id="h5d1q8"
Checkout
   ↓
Validation Failure
   ↓
Rollback
   ↓
No successful order transaction
   ↓
Customer remains on checkout
```

The customer's cart should remain available so the customer can review the problem.

---

## 6. Stock Consistency

For every successful order:

```text id="j7w2c4"
New Stock =
Previous Stock - Ordered Quantity
```

For example:

```text id="n5b8x1"
Stock = 20
Order = 4

Expected Stock = 16
```

The application must never allow a successful order to reduce stock below zero.

---

## 7. Order Cancellation Consistency

When an eligible order is cancelled:

```text id="4kq9f6"
Order
 ↓
Cancelled
```

The associated product quantities are restored:

```text id="v7m2d9"
Current Stock
     +
Ordered Quantity
     ↓
Restored Stock
```

Example:

```text id="c1x8v5"
Before:
Stock = 16
Order Quantity = 4

After Cancellation:
Stock = 20
```

---

## 8. Payment Consistency

Payment and order state should remain logically consistent.

Expected transitions:

```text id="z3f6w1"
Order Pending
      │
      ├── Payment Paid
      │       ↓
      │   Order Confirmed
      │
      ├── Payment Failed
      │       ↓
      │   Order Pending
      │
      └── Payment Expired
              ↓
          Order Cancelled
```

---

## 9. Payment Expiration Consistency

Payment expiration is an important consistency case.

Current implementation:

```text id="n2r7q4"
Payment Pending
      ↓
Expires
      ↓
Payment Expired
      ↓
Order Cancelled
```

However, checkout has already deducted stock before the payment is completed.

Therefore, the final validation must determine whether stock should also be restored when a payment expires.

This is currently an important business-rule decision and test case.

---

## 10. Payment Failure Consistency

When payment fails:

```text id="p8s4x2"
Payment = Failed
Order   = Pending
```

The order remains available for payment retry.

Stock remains associated with the pending order unless the application later cancels the order.

---

## 11. Duplicate Payment Consistency

A payment already marked as `Paid` should not create another successful transaction.

Expected:

```text id="q4c9s7"
One Order
    +
One Payment
    +
One Successful Transaction
```

Repeated requests should not create duplicate payment records or additional successful transaction IDs.

---

## 12. User Ownership Consistency

Orders belong to authenticated users.

Customer operations should therefore always respect:

```text id="w8d2m5"
Order.UserId == CurrentUser.Id
```

This applies to:

* Viewing orders
* Viewing order confirmation
* Accessing payment
* Cancelling orders

---

## 13. Transaction Rollback

A transaction failure must not leave partially completed checkout data.

Example:

```text id="m3k7p2"
Order Creation
      ↓
Stock Validation
      ↓
Stock Update Fails
      ↓
ROLLBACK
```

Expected result:

```text id="s9q1x6"
No partial checkout state
```

The exact database state should be verified during testing.

---

## 14. Concurrency Consistency

Two customers may attempt to purchase the same product at approximately the same time.

The application uses:

```text id="d5w8n3"
Database Transaction
+
Product RowVersion
+
DbUpdateConcurrencyException Handling
```

Expected result:

```text id="v2x6k9"
Customer A → Successful Update

Customer B → Concurrency Conflict
             ↓
           Rollback
```

The losing request must not silently overwrite the successful stock update.

---

## 15. Cancellation Concurrency

Cancellation also modifies product stock.

Therefore, this scenario requires testing:

```text id="f4p8r2"
Customer A
   ↓
Cancel Existing Order
   ↓
Restore Stock

Customer B
   ↓
Purchase Same Product
   ↓
Deduct Stock
```

The final stock must reflect both operations correctly.

---

## 16. Referential Consistency

The following relationships should remain valid:

```text id="j2k7m5"
Category
   ↓
Product

Order
   ↓
OrderItem

Order
   ↓
Payment
```

Deleting or modifying related records must not unexpectedly create orphaned records.

The configured order/payment relationship uses cascade delete:

```csharp id="q7n4s2"
.OnDelete(DeleteBehavior.Cascade);
```

This behavior should be explicitly tested.

---

## 17. Cart vs Database Consistency

The cart is stored in Session and can become outdated relative to the database.

Therefore:

```text id="x6m3q8"
Session Cart
     ↓
Checkout
     ↓
Database Validation
```

The application re-checks:

* Product existence
* Product availability
* Current stock

This prevents the session cart from being treated as the authoritative inventory source.

---

## 18. Important Consistency Scenarios

### Scenario A — Normal Purchase

```text id="r8v2k5"
Cart
 ↓
Checkout
 ↓
Order Created
 ↓
Stock Deducted
 ↓
Payment Pending
```

Expected: all related records exist and stock is correct.

### Scenario B — Insufficient Stock

```text id="m4q7x1"
Cart
 ↓
Checkout
 ↓
Insufficient Stock
 ↓
Rollback
```

Expected: no successful checkout and no incorrect stock deduction.

### Scenario C — Successful Payment

```text id="c8n3p6"
Payment Pending
 ↓
Payment Paid
 ↓
Order Confirmed
```

Expected: order and payment states agree.

### Scenario D — Failed Payment

```text id="y5r1k9"
Payment Pending
 ↓
Payment Failed
 ↓
Order Pending
```

Expected: customer can retry.

### Scenario E — Expired Payment

```text id="b7m2q4"
Payment Pending
 ↓
Expired
 ↓
Order Cancelled
```

Expected: stock behavior must be verified.

### Scenario F — Order Cancellation

```text id="p6x9v3"
Order Confirmed/Pending
 ↓
Cancelled
 ↓
Stock Restored
```

Expected: inventory returns to the correct value.

### Scenario G — Concurrent Checkout

```text id="k3w8n2"
Customer A ─┐
            ├── Same Product
Customer B ─┘
```

Expected: no lost update or negative stock.

---

## 19. Consistency Validation Checklist

```text id="n7c2x5"
[ ] Order + OrderItems created together
[ ] Payment created with order
[ ] Stock deducted correctly
[ ] Failed checkout rolls back
[ ] Insufficient stock does not create successful checkout
[ ] Cancelled order restores stock
[ ] Payment success confirms order
[ ] Payment failure keeps order pending
[ ] Payment expiration cancels order
[ ] Expired payment stock behavior verified
[ ] Duplicate payment prevented
[ ] Cross-user access prevented
[ ] Concurrent checkout tested
[ ] Concurrent cancellation tested
[ ] Cascade delete tested
[ ] No orphan OrderItems
[ ] No orphan Payments
[ ] No negative stock
```

---

## 20. Final Consistency Goal

The final FreshMart implementation should maintain:

```text id="q9v4m1"
             DATA CONSISTENCY
                    │
       ┌────────────┼────────────┐
       ▼            ▼            ▼
     Order        Stock        Payment
       │            │            │
       └──────┬─────┴─────┬──────┘
              ▼           ▼
          Transaction   Concurrency
              │           │
              └─────┬─────┘
                    ▼
              Valid Final State
```

Any inconsistency discovered during testing should be reproduced first, then fixed and retested before the feature branch is merged into `main`.
