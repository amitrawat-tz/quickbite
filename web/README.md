# QuickBite web app

A small React app (Vite, TypeScript, React Router) for the [QuickBite API](../README.md). It covers every user story:

- **Customers** log in by email or sign up (US-09). They browse restaurants by city, open status and sort order (US-02), open a menu with filters for category, maximum price, available-only and vegetarian (US-03, US-08, US-15), and build a cart. Then they place the order (US-10), see it with its progress (US-11), cancel it with a reason while it is Placed (US-14, US-16), and see their order history (US-12).
- **Restaurant managers** pick their restaurant or onboard a new one (US-01), and open or close it (US-04). They add and edit dishes (US-05, US-06), take dishes off sale (US-07), and move incoming orders forward one step at a time (US-13), with the oldest Placed order first.

The API has no authentication, so the first screen only asks who you are. Your choice is kept in the browser's local storage. Log in uses `GET /api/customers?email=`, and the kitchen queue uses `GET /api/restaurants/{id}/orders`.

API errors are shown as the API sends them: the status, the title, every field error (400), and every dish that blocked an order (422 `problemDishes`).

## Run it

**With Docker**, from the repository root: `docker compose up --build`, then open <http://localhost:3000>.

**With the dev server**, with the API already running:

```bash
cd web
npm install
npm run dev                                          # API in Docker on :8080
QUICKBITE_API_URL=http://localhost:5080 npm run dev  # API started with dotnet run
```

Then open <http://localhost:5173>.

Sample customers: `priya.sharma@example.com`, `rahul.verma@example.com`, `ananya.iyer@example.com`.

## How it talks to the API

The app calls relative URLs (`/api/...`). In development, Vite's proxy forwards them to the API. In Docker, nginx forwards them to the `api` service (see `nginx.conf`). The browser only ever sees one origin, so the API needs no CORS settings.

```text
src/
  api/          types.ts (API shapes), client.ts (fetch + problem details), quickbite.ts (one function per endpoint)
  state/        session (who you are) and cart (one restaurant, at most 20 dishes, 1–10 of each)
  hooks/        useApi: load data, reload on filter change, ignore stale answers
  components/   badges, error panel, pager, icons, cart panel
  pages/        one file per screen
  index.css     colours, type and layout (Figtree is bundled in assets/fonts)
```

## Checks

```bash
npm run lint    # oxlint
npm run build   # type-check (strict) and production build
```
