FreshMart customer-side consolidated update

Included:
- Customer-facing styles, scoped to .customer-site (admin layout/styles are not modified).
- Profile page now contains account information only; no embedded order history or profile-page logout button.
- Customer Account dropdown contains My Profile, My Orders, and aligned Logout.
- My Orders loads only the signed-in customer's orders and displays payment status.
- View Receipt opens /OrderDetails/{id}, with an owner-scoped query.
- Receipt shows customer/delivery details, purchased items, quantities, item totals, subtotal, delivery charge, grand total, payment information and order status.
- Print Receipt invokes the browser print dialog (save as PDF is available from the print dialog).
- Cancellation is restricted to Pending orders with Pending/Failed/Expired or no payment record; Confirmed/Paid orders cannot be cancelled from the customer page.
- Stock is restored inside a serializable database transaction when a permitted cancellation succeeds.

Apply from the project root (after downloading this ZIP to Desktop):
  cd ~/GroceryShopping
  unzip -o ~/Desktop/FreshMart-Customer-Final-Patch.zip -d .
  dotnet build
  dotnet run

No migrations or database reset are required. Keep a backup of your working project before applying. The patch does not include or replace Admin page files, Program.cs, database settings, migrations, or the original site.css.
