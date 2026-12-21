namespace QuickBite.Api.Common;

/// <summary>The overview shown at the top of Swagger UI and Scalar.</summary>
internal static class ApiDescription
{
    public const string Markdown =
        """
        Backend for QuickBite: restaurants publish menus, customers place orders, and restaurants move each
        order through its lifecycle. All amounts are in INR with two decimals. Every list is paged
        (`page`, `pageSize` up to 100) and returns `items`, `totalCount` and `totalPages`.

        **A typical run through**

        1. `POST /api/restaurants` onboards a restaurant. It starts closed.
        2. `PUT /api/restaurants/{id}/status` with `{ "isOpen": true }` opens it.
        3. `POST /api/restaurants/{id}/dishes` adds dishes to its menu.
        4. `POST /api/customers` signs up a customer, or `GET /api/customers?email=priya.sharma@example.com` finds
           a sample customer's id.
        5. `POST /api/orders` places an order. Delivery costs 40.00 below a subtotal of 500.00, and is free from 500.00.
        6. `GET /api/restaurants/{id}/orders?status=Placed&sortDirection=asc` shows the kitchen its queue.
        7. `PUT /api/orders/{id}/status` moves an order Placed → Preparing → OutForDelivery → Delivered, one step at a time.
        8. `POST /api/orders/{id}/cancel` with a reason cancels it, but only while it is still Placed.
        9. `GET /api/customers/{id}/orders` shows a customer's order history, newest first.

        Sample restaurants, dishes and customers are loaded at startup; browse them with `GET /api/restaurants`.

        **Errors** are `application/problem+json`:

        | Status | Meaning |
        | --- | --- |
        | 400 | The request itself is wrong (missing or out-of-range field, unknown sort field). `errors` lists every problem by field. |
        | 404 | The restaurant, dish, customer or order in the route or body does not exist. |
        | 409 | Conflicts with current state: duplicate email, a status change that skips or goes back, cancelling an order that is no longer Placed. |
        | 422 | Well formed but blocked by a business rule: the restaurant is closed, or a dish is unavailable or belongs elsewhere. |
        """;
}
