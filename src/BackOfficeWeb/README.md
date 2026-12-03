# Green Store back office (React + shadcn/ui)

The standalone React admin runs at `http://localhost:5173` in development and `https://admin.<domain>` in production. Vite and Caddy serve the UI and proxy API requests on the frontend origin. It replaced the
AngularJS admin, which was removed. The only upstream feature not ported is "online themes" (the
upstream theme marketplace is offline).

Stack and conventions:

| Concern | Library | Rule |
|---|---|---|
| Server data | TanStack Query | Everything that comes from the API lives in the query cache. |
| Client state | zustand | Only client state: session (`lib/session.tsx`), UI preferences (`lib/ui-store.ts`, persisted). Never copy server data into a store. |
| Tables | TanStack Table v9 | Use `components/data-table.tsx` (manual pagination and sorting; `sortKey` = server sort field, kept in the URL as `?sort=Name:asc`). |
| Forms | react-hook-form + zod | New forms use `useForm` + `zodResolver`. `components/resource.tsx` builds its schema from the field definitions. |
| UI | shadcn/ui (Base UI flavour), Tailwind v4, Lucide | Compose shadcn components; no one-off UI kits. |
| Routing | React Router 8 | Routes in `src/routes.tsx`; `/login` is outside the session guard. |
| Rich text | Tiptap + DOMPurify | `components/rich-text-editor.tsx`, `components/safe-html.tsx`. |

## Build

```bash
npm install
npm run build      # type-checks, then writes dist/
```

Deploy the static build as a separate artifact. The production Caddy configuration serves it with history fallback and proxies `/api/*` and `/user-content/*` to BackOfficeApi.

## Develop

From the repository root run the API (`dotnet run --project src/BackOfficeApi/VibeCommerce.BackOfficeApi`, https://localhost:7200), then:

```bash
npm run dev        # http://localhost:5173, proxies /api and /user-content to VIBE_BACKEND (default https://localhost:7200)
```

Sign in at `/login` (admin@vibecommerce.com / 1qazZAQ!).

## Layout of the code

| Path | What |
|---|---|
| `src/components/data-table.tsx` | TanStack Table v9 grid used by every list (server pagination/sorting). |
| `src/components/resource.tsx` | Generic list + form screens driven by a config object (dialog or page form, grid or plain list, dependent selects, slugs, zod validation + server field errors). |
| `src/pages/login.tsx`, `src/pages/sample-data.tsx` | Sign-in and sample data reset (react-hook-form + zod). |
| `src/resources.tsx` | Configs for the small entities: attribute groups, attributes, options, tax classes/rates, news categories, contact areas, customer groups, vendors, countries, states, warehouses. |
| `src/components/rich-text-editor.tsx` | Tiptap editor used for products, categories, pages, news, HTML widgets and translations. |
| `src/components/safe-html.tsx` | DOMPurify-sanitised preview of stored HTML. |
| `src/pages/products/*` | Product list and form (options, variations with images, attributes, templates, related/cross-sell products, documents). |
| `src/pages/sales.tsx` | Shipments, create order for a customer, cart rules (coupons), coupon usage. |
| `src/pages/content.tsx` | Widgets (7 types), menus, news, contact messages, comment/reply moderation, UI string translations. |
| `src/pages/system.tsx` | Payment and shipping providers and their settings, table-rate shipping, tax-rate CSV import, warehouse products, stock history. |
| `src/pages/catalog-extra.tsx` | Product clone, bulk prices, product templates. |
| `src/pages/translations.tsx` | Content translations for products, categories, pages and contact areas. |

## How it talks to the backend

- The host serves `index.html` for every non-`/api` path. `RequireSession` calls `GET /api/admin-shell/me`
  and sends the user to `/login?returnUrl=…` on 401/403. `POST /api/account/login` / `logout` manage the
  `.Vibe.BackOffice` cookie; `GET /api/account/antiforgery` issues the `XSRF-TOKEN` cookie (also renewed
  on sign-in). Only `admin` and `vendor` users can sign in; menu items marked `adminOnly` are hidden for vendors.
- All data comes from the module APIs (`/api/products`, `/api/orders`, …). `src/lib/api.ts` adds the
  `X-XSRF-Token` header, maps ModelState errors, and sends the user to `/login` on 401 (pass
  `on401: "throw"` to handle it yourself). `download()`
  saves POST-only CSV exports.
- SmartTable grids: `fetchGrid()` posts `{ pagination, search: { predicateObject }, sort }`; search
  keys are PascalCase entity properties (`Name`, `Status`, `CustomerName`, `RoleId`…).
- Multipart forms (products, categories, news, carousel and space-bar widgets) use bracket notation
  (`product[variations][0][thumbnailImage]`), see `toFormData()`. `PUT /api/products/{id}` deletes
  options, variations, attributes and links that are not sent, so the product form always sends them.
- Creating an order for a customer uses `POST /api/checkout/for-customer` (items + coupon), then the
  existing `update-tax-and-shipping-prices` and `api/checkout/{id}/order` endpoints.
- Menu items linked to a category/page always show that entity's name on the storefront, so only
  custom links can be renamed.
- The auth cookie is `Secure`, so the app only works over HTTPS.
- `GET /api/themes` lists the themes the storefront published at startup; thumbnails are storefront URLs
  (`/_content/VibeCommerce.Theme.<Name>/thumbnail.png`); "Xem thử" opens the storefront with
  `?previewTheme=<Name>` (`storefrontUrl` from `/api/admin-shell/me`).

## Rich text safety

Tiptap parses content into a fixed schema: `<script>`, `<iframe>`, `style`, inline event handlers
and `javascript:` links are dropped on load, on paste and when leaving the HTML view. Editor image
uploads go to `api/common/upload`, which only accepts PNG/JPG/GIF/WebP up to 10 MB. The server
sanitises the HTML again on save (`HtmlContent.Sanitize` in `src/Core/VibeCommerce.Infrastructure`), so content sent by other
API clients is cleaned too.
