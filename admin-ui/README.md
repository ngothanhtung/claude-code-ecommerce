# Green Store admin (React + shadcn/ui)

The store back-office served by `SimplCommerce.WebHost` at **`/admin`**. It covers every screen of
the AngularJS 1.6 admin, which stays available at **`/legacy-admin`** as a fallback. The only legacy
feature not ported is "online themes": it downloads themes from simplcommerce.com, which is offline.

Stack: Vite, React 19, TypeScript, Tailwind CSS v4, shadcn/ui (Base UI flavour), TanStack Query,
React Router, Lucide icons, Tiptap (rich text), DOMPurify, Be Vietnam Pro.

## Build

```bash
npm install
npm run build      # type-checks, then writes ../src/SimplCommerce.WebHost/wwwroot/admin-app
```

The build output is committed, so the WebHost works without Node. Rebuild after changing
anything under `src/`.

## Develop

Run the WebHost (`dotnet run` in `src/SimplCommerce.WebHost`, HTTPS on port 49206), log in as
admin once at `https://localhost:49206/admin` (this sets the auth and `XSRF-TOKEN` cookies), then:

```bash
npm run dev        # proxies /api and /user-content to SIMPL_BACKEND (default https://localhost:49206)
```

## Layout of the code

| Path | What |
|---|---|
| `src/components/resource.tsx` | Generic list + form screens driven by a config object (dialog or page form, grid or plain list, dependent selects, slugs, field errors). |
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

- `AdminAppController` (Core module) serves `wwwroot/admin-app/index.html` for `/admin/**`, requires
  the `admin` or `vendor` role, and sets the `XSRF-TOKEN` cookie. `GET /api/admin-shell/me` returns
  the current user and currency settings. Menu items marked `adminOnly` are hidden for vendors.
- All data comes from the module APIs (`/api/products`, `/api/orders`, …). `src/lib/api.ts` adds the
  `X-XSRF-Token` header, maps ModelState errors, and sends the user to `/login` on 401. `download()`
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
- Auth cookies are `SameSite=None`, so the admin only works over HTTPS (Chrome drops the cookie on
  plain HTTP).

## Rich text safety

Tiptap parses content into a fixed schema: `<script>`, `<iframe>`, `style`, inline event handlers
and `javascript:` links are dropped on load, on paste and when leaving the HTML view. Editor image
uploads go to `api/common/upload`, which only accepts PNG/JPG/GIF/WebP up to 10 MB. The server
sanitises the HTML again on save (`HtmlContent.Sanitize` in Infrastructure), so content sent by other
API clients is cleaned too.
