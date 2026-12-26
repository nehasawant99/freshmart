# FreshMart – Grocery Shopping Website

FreshMart is a full-stack grocery shopping web application built using ASP.NET Core Razor Pages, C#, Entity Framework Core, and SQL Server. It provides a complete shopping experience with product browsing, cart management, checkout, order placement, and payment handling, along with an admin panel for managing products, orders, customers, and inventory.

## Features

### Customer
- User registration and login
- Browse products and categories
- Add products to cart and manage quantities
- Place orders and view order history
- Payment processing, retries, and order cancellation
- View order details and invoices

### Admin
- Admin dashboard
- Manage products and categories
- View and manage customer orders
- Manage customer information
- Track inventory and product stock
- View invoices and delivery slips

## Technology Stack

| Area | Technologies |
|---|---|
| Backend | C#, ASP.NET Core Razor Pages |
| Frontend | HTML, CSS, Bootstrap, JavaScript |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Version Control | Git and GitHub |

## Getting Started

1. Clone the repository.
2. Open the project in Visual Studio or VS Code.
3. Configure the database connection.
4. Restore the NuGet packages.
5. Apply the required Entity Framework migrations to your development database.
6. Run the application.

## Documentation

Detailed technical documentation is available in the [`docs/`](docs/) folder:

- [Architecture](docs/ARCHITECTURE.md)
- [Features](docs/FEATURES.md)
- [Database](docs/DATABASE.md)
- [User Flow](docs/USER-FLOW.md)
- [Admin Flow](docs/ADMIN-FLOW.md)
- [Security](docs/SECURITY.md)
- [Stock & Concurrency](docs/STOCK-CONCURRENCY.md)
- [Payment](docs/PAYMENT.md)
- [Data Consistency](docs/DATA-CONSISTENCY.md)
- [Testing](docs/TESTING.md)

## Project Documentation

Detailed documentation is available in the `docs` folder:

- Application Architecture
- Features
- Database Design
- Customer User Flow
- Admin Flow
- Security
- Stock and Concurrency
- Payment Flow
- Data Consistency

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.
