# Product

<!-- impeccable:product-schema 1 -->

Covers the QuickBite web app in `web/`. The API's requirements are in `docs/specs/`.

## Platform

web

## Users

- **Primary: the capstone reviewer**, watching a 15-minute demo and code walkthrough. Their job is to see that each
  user story works and to match what is on screen to the brief. Customer and manager screens matter equally.
- **The presenter**, who drives the app live and needs each step to be quick to reach and easy to explain.
- **The roles shown in the demo:** a customer (signs up, browses, orders, tracks, cancels) and a restaurant manager
  (onboards and opens a restaurant, edits the menu, moves orders forward). Onboarding belongs to a platform admin in
  the brief; the web app puts it on the manager's side.

## Product Purpose

QuickBite is the backend for a food-ordering platform, built as a training capstone. The web app is a demo aid: an
optional extra that shows the API working. The brief puts any user interface out of scope, so the API stays the real
deliverable. Success means a reviewer can follow a full order, from sign-up to delivery or cancellation, without
needing the code explained first.

## Positioning

The screens exercise the real API and its business rules. Nothing is mocked: prices, the delivery fee, status changes
and refusals all come from the API.

## Operating Context

- Shown live, usually next to an editor, the `.http` file and the API log. The script is `docs/DEMO.md`.
- Started with `docker compose up --build` (<http://localhost:3000>) or the Vite dev server (<http://localhost:5173>).
- Sample restaurants, dishes, customers and orders are loaded into an empty database, so screens have content at once.

## Capabilities and Constraints

- **Customer:** log in by email or sign up; browse restaurants by city, open status and sort order; filter a menu by
  category, maximum price, availability and vegetarian; build a cart; place, view and cancel orders; see order history.
- **Manager:** pick or onboard a restaurant; open or close it; add and edit dishes; take dishes off sale; see incoming
  orders and move them forward one step at a time.
- **No authentication.** The first screen only asks who you are, and the choice is kept in local storage.
- **Rules the interface must respect:** one restaurant per order; 1 to 20 different dishes; quantity 1 to 10; an order
  can be cancelled only while Placed, with a reason of up to 250 characters; Delivered and Cancelled are final.
- **Order statuses:** Placed, Preparing, Out for delivery, Delivered, Cancelled.
- **Money** is in INR with two decimals. The API works out the delivery fee and total when the order is placed.
- **Refusals carry detail:** the API returns a status, a title, field errors (400) and the dishes that blocked an
  order (422). Showing them is part of what the demo proves.
- **Stack:** React, TypeScript, React Router and Vite, served by nginx. No UI component library.
- **Out of scope in the brief:** online payment, delivery-partner tracking, notifications, ratings and reviews.

## Brand Commitments

- The product name is QuickBite.
- The owner chose this palette: `#6F5849`, `#A78B71`, `#E5BF89`, `#F6EBCE`. Layout is open to change.

## Evidence on Hand

- Sample data: 6 restaurants, 34 dishes, 3 customers and 4 orders (`SampleDataSeeder.cs`).
- Asset: `web/public/favicon.svg`.
- There are no dish or restaurant photos, ratings, reviews, delivery times, testimonials or usage figures. Do not
  invent any.

## Product Principles

1. **Show the rule working.** A refusal, a fee or a final status is as important to the demo as a successful order.
2. **Both roles get equal care.** The story only makes sense when the customer and manager sides are both clear.
3. **Never show what the API does not provide.** No invented data or features that look real.
4. **Keep the demo quick and predictable.** The common path should need little typing and hold no surprises.
5. **Stay a demo aid.** Interface work must not add risk or change the API it exists to show.
