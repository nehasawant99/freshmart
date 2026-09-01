# FreshMart Customer User Flow

## 1. Overview

This document describes the customer journey through FreshMart, from account registration to shopping, checkout, payment, order confirmation, and cancellation.

---

## 2. Customer Journey

```text
Register / Login
       ↓
Homepage
       ↓
Browse Products
       ↓
Select Category / Product
       ↓
Add Product to Cart
       ↓
View Cart
       ↓
Update Cart
       ↓
Checkout
       ↓
Enter Delivery Information
       ↓
Select Payment Method
       ↓
Create Order
       ↓
Validate Stock
       ↓
Deduct Stock
       ↓
Create Payment
       ↓
Payment
       ↓
Order Confirmation
       ↓
View Orders
       ↓
Optional Cancellation
```

---

## 3. Registration

A new customer can create an account through the registration page.

```text
Registration
     ↓
Enter Account Information
     ↓
Identity Validation
     ↓
Create User
     ↓
Login
```

ASP.NET Core Identity handles user account creation and authentication.

---

## 4. Login

The customer logs in using their registered credentials.

```text
Login
  ↓
Identity Authentication
  ↓
Authenticated User
  ↓
Access Protected Pages
```

Authenticated access is required for customer-specific operations such as cart and checkout.

---

## 5. Browse Products

After authentication, the customer can browse grocery products.

Available categories currently include:

```text
Fruits
Vegetables
Dairy
Bakery
Snacks
```

Product information includes details such as name, description, price, availability, stock, and image.

---

## 6. Add to Cart

The customer adds an available product to the shopping cart.

```text
Product
   ↓
Add to Cart
   ↓
Session Cart
```

The cart is managed through `CartService`.

---

## 7. Update Cart

The customer can:

```text
Increase Quantity
Decrease Quantity
Remove Product
Clear Cart
```

When increasing quantity, the application checks:

```text
Product exists
      ↓
Product is available
      ↓
Quantity does not exceed stock
      ↓
Update Cart
```

The cart subtotal and item count are recalculated from the current session cart.

---

## 8. Delivery Charges

The cart and checkout calculate delivery charges using the current business rule:

```text
Subtotal >= ₹500
        ↓
Free Delivery

Subtotal < ₹500
        ↓
₹40 Delivery Charge
```

```text
Total = Subtotal + Delivery Charge
```

---

## 9. Checkout

Checkout requires authentication.

The customer provides:

```text
Full Name
Phone Number
Address
City
Pincode
Payment Method
```

The submitted information is validated before order creation.

---

## 10. Order Creation

After successful checkout validation:

```text
Cart
 ↓
Calculate Subtotal
 ↓
Calculate Delivery
 ↓
Calculate Total
 ↓
Create Order
 ↓
Create Order Items
 ↓
Create Payment
```

The initial states are:

```text
Order   = Pending
Payment = Pending
```

---

## 11. Stock Validation

Before checkout is committed, FreshMart verifies each product.

```text
Product Exists?
      │
      ├── No → Checkout Failed
      │
      ▼
Available?
      │
      ├── No → Checkout Failed
      │
      ▼
Enough Stock?
      │
      ├── No → Checkout Failed
      │
      ▼
Deduct Stock
```

The order and stock changes are processed inside a database transaction.

---

## 12. Successful Checkout

When checkout succeeds:

```text
Order Created
      ↓
Order Items Created
      ↓
Stock Deducted
      ↓
Payment Created
      ↓
Transaction Committed
      ↓
Cart Cleared
      ↓
Payment Page
```

The customer is then redirected to the payment page.

---

## 13. Payment Flow

The payment starts in the `Pending` state.

```text
Pending
   │
   ├──────────→ Paid
   │
   ├──────────→ Failed
   │                │
   │                └──→ Retry
   │
   └──────────→ Expired
```

---

## 14. Successful Payment

When payment succeeds:

```text
Payment
   ↓
Status = Paid
   ↓
Transaction ID Generated
   ↓
Payment Date Recorded
   ↓
Order = Confirmed
   ↓
Order Confirmation
```

---

## 15. Failed Payment

When payment fails:

```text
Payment = Failed
Order   = Pending
```

The customer can return to the payment page and retry.

A successful retry changes the payment to `Paid` and the order to `Confirmed`.

---

## 16. Expired Payment

Pending payments have a 15-minute expiration period.

If the payment expires:

```text
Payment = Expired
Order   = Cancelled
```

An expired payment cannot be processed as a normal payment.

---

## 17. Order Confirmation

After successful payment, the customer is redirected to the order confirmation page.

The application retrieves the order using:

```text
Order ID
+
Authenticated User ID
```

This ensures the customer can only access their own order.

---

## 18. Order History

Customers can view their previous orders.

Orders are:

* Associated with the authenticated customer
* Ordered by newest first
* Displayed with their order items

---

## 19. Order Cancellation

Customers can cancel orders that are currently:

```text
Pending
Confirmed
```

The cancellation process is:

```text
Customer Requests Cancellation
          ↓
Verify Order Ownership
          ↓
Check Order Status
          ↓
Restore Product Stock
          ↓
Order = Cancelled
          ↓
Save Changes
```

---

## 20. Unauthorized Order Access

Customer order operations verify the authenticated user's ID.

Conceptually:

```text
Requested Order
      +
Logged-in User
      ↓
Ownership Check
      ↓
Match → Continue
No Match → Not Found
```

This prevents a customer from accessing another customer's order using only an order ID.

---

## 21. Customer Flow Summary

```text
                Customer
                    │
                    ▼
              Register / Login
                    │
                    ▼
             Browse Products
                    │
                    ▼
               Add to Cart
                    │
                    ▼
              Review Cart
                    │
                    ▼
                Checkout
                    │
          ┌─────────┴─────────┐
          │                   │
      Validation           Invalid
          │                   │
          ▼                   ▼
      Create Order          Retry
          │
          ▼
      Validate Stock
          │
          ▼
      Deduct Stock
          │
          ▼
       Payment
          │
     ┌────┼────┐
     ▼    ▼    ▼
    Paid Failed Expired
     │     │      │
     │    Retry  Cancel
     │     │
     └─────┘
       │
       ▼
 Order Confirmed
       │
       ▼
Order Confirmation
       │
       ▼
 Order History
       │
       ▼
 Optional Cancellation
```

---

## 22. Validation Status

The user flow is implemented, but the complete flow still requires end-to-end testing.

### Pending validation

```text
[ ] Registration
[ ] Login
[ ] Product browsing
[ ] Cart operations
[ ] Checkout validation
[ ] Stock validation
[ ] Successful payment
[ ] Failed payment
[ ] Payment retry
[ ] Payment expiration
[ ] Order confirmation
[ ] Order history
[ ] Order cancellation
[ ] Unauthorized order access
[ ] Duplicate requests
[ ] Concurrent operations
```

Detailed test results will be recorded in:

```text
docs/TESTING.md
```
