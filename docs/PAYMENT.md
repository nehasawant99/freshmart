# FreshMart Payment

## 1. Overview

FreshMart currently uses a **simulated payment workflow**.

Payment records are associated with orders through a one-to-one relationship.

```text
Order
  │
  └── Payment
```

The payment lifecycle supports:

```text
Pending
Paid
Failed
Expired
```

---

## 2. Payment Creation

A payment is created during checkout.

The initial state is:

```text
Order   → Pending
Payment → Pending
```

The payment amount is the final order total:

```text
Amount = Subtotal + Delivery Charge
```

Each pending payment receives an expiration timestamp 15 minutes after creation.

---

## 3. Payment State Machine

```text
                    ┌──────────┐
                    │ Pending  │
                    └────┬─────┘
                         │
              ┌──────────┼──────────┐
              │          │          │
              ▼          ▼          ▼
          ┌──────┐   ┌────────┐  ┌─────────┐
          │ Paid │   │ Failed │  │ Expired │
          └──────┘   └───┬────┘  └─────────┘
                           │
                           │ Retry
                           ▼
                       ┌─────────┐
                       │  Paid   │
                       └─────────┘
```

---

## 4. Successful Payment

When a pending or failed payment is successfully processed:

```text
Payment Status
      ↓
Paid
      ↓
Generate Transaction ID
      ↓
Record Payment Date
      ↓
Order Status = Confirmed
```

A transaction ID is generated using a random GUID-based value.

---

## 5. Payment Failure

The application provides a simulated payment-failure flow.

When payment fails:

```text
Payment → Failed
Order   → Pending
```

The transaction ID is cleared.

The customer remains able to retry the payment.

---

## 6. Payment Retry

A failed payment can be retried.

```text
Failed
   ↓
Retry
   ↓
Payment Processing
   ↓
Paid
   ↓
Order Confirmed
```

A successful retry updates the existing payment rather than creating a new payment record.

---

## 7. Duplicate Payment Protection

The application checks whether a payment is already marked as:

```text
Paid
```

If so, another payment attempt does not create another transaction.

Instead, the customer is redirected to the order confirmation page.

```text
Paid Payment
     ↓
New Payment Request
     ↓
Already Paid
     ↓
Order Confirmation
```

This provides basic application-level duplicate-payment protection.

---

## 8. Payment Expiration

Each new payment receives:

```text
ExpiresAt = Current UTC Time + 15 Minutes
```

A pending payment is checked for expiration when the payment page is accessed or when payment is submitted.

If:

```text
Current UTC Time >= ExpiresAt
```

the payment becomes:

```text
Payment → Expired
Order   → Cancelled
```

---

## 9. Expired Payment Protection

An expired payment cannot be processed normally.

If a payment request arrives after expiration:

```text
Pending
   ↓
Expiration Reached
   ↓
Expired
   ↓
Order Cancelled
```

The application returns an error rather than marking the payment as paid.

---

## 10. Invalid Payment State Transitions

The payment flow prevents certain invalid transitions.

### Paid → Failed

Not allowed.

```text
Paid
 ↓
Attempt Failed
 ↓
Existing Paid State Preserved
```

### Expired → Failed

Not allowed.

### Expired → Paid

Not allowed.

### Failed → Paid

Allowed through retry if the payment has not expired.

### Pending → Paid

Allowed if the payment has not expired.

---

## 11. Payment and Order States

Payment and order states are connected.

| Payment | Order     |
| ------- | --------- |
| Pending | Pending   |
| Paid    | Confirmed |
| Failed  | Pending   |
| Expired | Cancelled |

The relationship should be validated during integration testing.

---

## 12. Payment Ownership

Payment access is performed through the authenticated customer's order.

The application queries the order using:

```text
Order ID
+
Authenticated User ID
```

Therefore, a customer cannot normally access another customer's payment by supplying their order ID.

---

## 13. Payment Flow

```text
Checkout
   ↓
Create Order
   ↓
Create Payment
   ↓
Payment = Pending
   ↓
Payment Page
   │
   ├── Pay
   │    ↓
   │   Paid
   │    ↓
   │   Order Confirmed
   │
   ├── Fail
   │    ↓
   │   Failed
   │    ↓
   │   Retry
   │
   └── Timeout
        ↓
      Expired
        ↓
      Order Cancelled
```

---

## 14. Important Consistency Issue to Validate

Payment expiration currently changes:

```text
Payment → Expired
Order   → Cancelled
```

However, the stock deducted during checkout must also be considered.

The final validation must determine whether an expired payment should restore the reserved/ordered stock.

This is an important data-consistency test.

```text
Checkout
   ↓
Stock Deducted
   ↓
Payment Pending
   ↓
Payment Expires
   ↓
Order Cancelled
   ↓
Should Stock Be Restored?
```

This behavior should be explicitly tested before merging to `main`.

---

## 15. Duplicate Request Testing

The following scenarios should be tested:

```text
[ ] Click Pay twice
[ ] Submit Pay request twice rapidly
[ ] Refresh after successful payment
[ ] Open payment page after payment succeeds
[ ] Retry an already-paid payment
[ ] Submit payment after expiration
[ ] Submit failure after expiration
[ ] Submit failure after payment succeeds
```

Expected behavior:

```text
One Order
+
One Payment
+
One Successful Transaction
```

---

## 16. Payment Security Tests

The following should be validated:

```text
[ ] Customer cannot access another customer's payment
[ ] Unauthenticated payment request is rejected
[ ] Invalid order ID is rejected
[ ] Paid payment cannot become failed
[ ] Expired payment cannot become paid
[ ] Expired payment cannot become failed
[ ] Failed payment can be retried
[ ] Duplicate payment does not create another transaction
```

---

## 17. Production Limitation

The current implementation is a **simulated payment system**.

It does not integrate with a real payment gateway.

The generated transaction ID is application-generated and should not be treated as proof of a real financial transaction.

A production implementation would require a payment provider, server-side verification, webhook handling, idempotency keys, secure gateway credentials, and reconciliation.

---

## 18. Current Payment Status

| Capability                     | Status          |
| ------------------------------ | --------------- |
| Payment model                  | Implemented     |
| Payment creation               | Implemented     |
| Pending state                  | Implemented     |
| Successful payment             | Implemented     |
| Transaction ID generation      | Implemented     |
| Payment failure                | Implemented     |
| Payment retry                  | Implemented     |
| Payment expiration             | Implemented     |
| Duplicate payment check        | Implemented     |
| Payment ownership check        | Implemented     |
| Real payment gateway           | Not implemented |
| Full idempotency testing       | Pending         |
| Expiration + stock consistency | Pending         |
| Concurrent payment testing     | Pending         |
