# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project context

VibeCommerce is a modular-monolith e-commerce app (a modified Apache-2.0 open-source project: keep `License.txt` and the license note in `README.md`) on **.NET 11 / EF Core 11**, **PostgreSQL only**, deployed on a **Linux VPS** (dev on macOS/Windows). `global.json` pins SDK `11.0.100` (`rollForward: latestFeature`). `RUN.md` (Vietnamese) is the setup and deployment guide.

The app is split ("F++" architecture) into shared **Core** modules plus two hosts that each load modules via `modules.json`:
- `src/FrontStore/VibeCommerce.FrontStoreWeb`: the shop (MVC + Razor + themes), https://localhost:7100.
- `src/BackOffice/VibeCommerce.BackOfficeHost`: JSON APIs + the React admin app (`backoffice-web`) on the same origin, https://localhost:7200.

## Commands

Run from the repo root unless noted.

```bash
dotnet build VibeCommerce.sln                 # whole solution (105+ projects); or FrontStore.slnf / BackOffice.slnf
dotnet test VibeCommerce.sln                  # xUnit + Moq, includes test/VibeCommerce.ArchitectureTests
dotnet test test/VibeCommerce.Module.Core.Tests --filter "FullyQualifiedName~ClassName.MethodName"

dotnet run --project src/Core/VibeCommerce.Migrations          # apply migrations (deploy step too)
dotnet run --project src/FrontStore/VibeCommerce.FrontStoreWeb
dotnet run --project src/BackOffice/VibeCommerce.BackOfficeHost # admin@vibecommerce.com / 1qazZAQ!

cd src/Core/VibeCommerce.Migrations
dotnet ef migrations add <Name>                # dotnet-ef 11.x
dotnet ef migrations has-pending-model-changes # CI runs this

cd src/BackOffice/backoffice-web && npm run build   # output committed to BackOfficeHost/wwwroot
./deploy/publish.sh                            # linux-x64 artifacts: backoffice, frontstore, migrations
```

- Connection string: `ConnectionStrings:DefaultConnection`. Both hosts and the migrator share the user-secrets id `vibecommerce-dev`; or use `ConnectionStrings__DefaultConnection`.
- Dev config in each host's `appsettings.Development.json`: `Storage:LocalPath` and `DataProtection:KeysPath` under `<repo>/.data/` (gitignored), `FrontStore:BaseUrl`, and for the back office `FrontStore:ContentRootPath` (the storefront folder, for theme management).
- No lint step; `.editorconfig` defines code style.

## Architecture

### Layers and modules
- `src/Core/`: `VibeCommerce.Infrastructure` (shared abstractions), `VibeCommerce.Hosting` (startup shared by both hosts), `VibeCommerce.Migrations` (EF migrations + migrator console app), `Modules/VibeCommerce.Module.X` (**core modules**: entities, `Data/` (repositories, `ICustomModelBuilder`), services, domain event handlers, shared `ViewModels/`, email/PDF templates in `Templates/*.razor`).
- `src/BackOffice/Modules/VibeCommerce.Module.X.BackOffice`: API controllers (`Controllers/`, namespace `...X.BackOffice.Controllers`) and their view models. No Razor views.
- `src/FrontStore/Modules/VibeCommerce.Module.X.FrontStore`: MVC controllers, view components (`Components/`), `Areas/X/Views/**`, `wwwroot/` (served at `_content/VibeCommerce.Module.X.FrontStore/...`), store-only view models.
- A module only has the parts it needs (e.g. Tax has no FrontStore part, WishList no BackOffice part). `test/VibeCommerce.ArchitectureTests` enforces the rules: core modules have no controllers/view components/views; BackOffice/FrontStore modules declare no entities or `ICustomModelBuilder`; BackOffice never references FrontStore and vice versa; both hosts' `modules.json` list every core module that shapes the database (so `VibeDbContext` is identical in both); each module's `kind` and `dependsOn` are consistent.
- Every module has a `module.json` (`id`, `kind`: Core/BackOffice/FrontStore, `dependsOn`), embedded in the assembly (Directory.Build.props). `ModuleLoader` (Hosting) loads the host's `modules.json`, refuses modules of the wrong kind or with missing dependencies. Bundled modules must also be `ProjectReference`d by the host csproj.
- Adding a module part: project under the right `Modules/` folder, `module.json`, entry in the host's `modules.json`, `ProjectReference` from the host, `dotnet sln add --include-references false --solution-folder <Layer>/Modules ...`.
- Each module part may have one `ModuleInitializer : IModuleInitializer` (services, MediatR handlers). Register `INotificationHandler<>`s explicitly there; MediatR does not scan modules (handlers would run twice). Event handlers with business effects belong in core modules, because events fire in whichever host saved the data.
- Background jobs (`IHostedService`) are registered only when `GlobalConfiguration.RunsBackgroundJobs` (BackOffice host).

### Hosting (src/Core/VibeCommerce.Hosting)
- `builder.AddVibeCommerce(ModuleKind.X)`: DB-backed configuration (`Core_AppSetting` via `AddEntityFrameworkConfig`), modules, `VibeDbContext` on Npgsql (`MigrationsAssembly("VibeCommerce.Migrations")`), Identity, localization, MediatR, data protection, `ITemplateRenderer`, `ChangeNotificationListener`, shared paths in `GlobalConfiguration` (`UserContentPath`, `StorefrontContentRootPath`/`StorefrontWebRootPath`, `HostKind`).
- Cross-host sync: `ChangeNotificationInterceptor` sends `pg_notify('vibe_changes', 'settings'|'localization')` after saving `AppSetting` / `Resource` / `Culture` / `LocalizedContentProperty`; every host's listener reloads `IConfigurationRoot` or clears `IMemoryCache`. New cross-process caches must hook into this.
- Media: `StorageLocal` writes to `Storage:LocalPath`; both hosts serve it at `/user-content` (`UseVibeUserContent`), and `no-image.png` is written there at startup.
- Templates: emails and the invoice are Razor components (`Module.Orders/Templates`, `Module.Inventory/Templates`; those two core projects use `Microsoft.NET.Sdk.Razor`) rendered by `ITemplateRenderer` (`HtmlRenderer`), so they work in both hosts. Links in emails use `FrontStore:BaseUrl`.

### Data layer (single DbContext, PostgreSQL)
- One `VibeDbContext` (Module.Core) for all modules, derived from `IdentityDbContext<User, Role, long, ...>`. `OnModelCreating` registers **every non-abstract `EntityBase` subclass** of the loaded modules; table names `{3rd namespace segment}_{ClassName}` (`Catalog_Product`); **all FKs `DeleteBehavior.Restrict`**; per-module fluent config in `ICustomModelBuilder` classes.
- `CoreCustomModelBuilder` `Ignore`s `IdentityUserPasskey<long>`/`IdentityPasskeyData` (Identity 10+); removing that breaks `dotnet ef`.
- Dates: columns are `timestamptz` and every `DateTimeOffset` is converted to UTC on write (converter in `VibeDbContext`); code uses `DateTimeOffset.UtcNow`. Show dates with `ToStoreTime()` (`Infrastructure/StoreTime.cs`, zone from setting `Global.TimeZoneId`, default `Asia/Ho_Chi_Minh`); the admin app formats ISO dates in the browser.
- Grid sort: `SmartTableParam.Sort.Predicate` is a property path of the queried type (`OrderByName`/`TryOrderByName` in `Infrastructure/Extensions/QueryableExtensions.cs`, case-insensitive, dotted navigations); unknown paths fall back to `Id` desc, `Id` breaks ties, and text sorts use the ICU collation `vi-VN-x-icu` on PostgreSQL.
- Text filters: use `query.WhereContainsText(x => x.Name, term)` (`Infrastructure/Data/TextSearch.cs`): `unaccent(col) ILIKE unaccent('%term%')` on Postgres (extension `unaccent` is created by the migration), equivalent .NET logic on in-memory queries (unit tests). Never `string.Contains` on entity text (case/accent-sensitive in Postgres). Equality lookups on user input (coupon codes, slugs, names from imports) compare `x.Code.ToLower() == input.ToLower()`; SQL Server used to ignore case, PostgreSQL does not.
- `MigrationVibeDbContextFactory` (Migrations project) builds the context from every core module assembly; `dotnet ef` and the migrator use it, not the hosts.

### BackOffice (admin)
- `backoffice-web/`: Vite + React 19 + TypeScript, shadcn/ui (Base UI), TanStack Query (server state), TanStack Table v9 (`components/data-table.tsx`, manual pagination/sorting against SmartTable `POST .../grid` endpoints; `sortKey` = entity property, sort kept in the URL as `?sort=Name:asc`; it adds a narrow "#" row-number column and the shadcn data-table pager; rows per page is a per-browser pref in `lib/ui-store.ts`, so list queries use `usePageSize()` in both the request and the query key). Sorting: server-paged grids give columns a `sortKey` (property path of the entity the endpoint sorts, e.g. `Customer.FullName`) and keep the sort in the URL with `useUrlSort` (put `sort` in the query key); fully loaded lists give columns a `sortValue` and sort in the browser (TanStack sorted row model, Vietnamese collator). Don't make a column sortable when the endpoint can't sort it., react-hook-form + zod (`pages/login.tsx`, generic `components/resource.tsx` builds its zod schema from field definitions), zustand for client-only state (`lib/session.tsx` session, `lib/ui-store.ts` persisted UI prefs), React Router 8, Tiptap editor. See its README.
- App shell = shadcn block `sidebar-07` (`components/app-sidebar.tsx`, `nav-main.tsx` (collapsible groups), `nav-projects.tsx` ("Thao tác nhanh"), `nav-user.tsx`, `team-switcher.tsx` (store menu)) + its header with breadcrumb in `components/layout.tsx`. Menu entries live in `lib/nav.ts` (`NAV`, `QUICK_ACTIONS`, `adminOnly`). The sidebar header and page header share one bottom line (64px, 48px when collapsed to icons). Block files may be adapted; `components/ui/*` may not.
- Admin look: stock shadcn/ui theme (default `neutral` tokens in `src/index.css`), not a storefront theme's colors. The header palette menu (`components/theme-switcher.tsx`) lets each browser pick light/dark/system (next-themes, key `vibe-backoffice-mode`), one of the shadcn base colors (Neutral, Stone, Zinc, Mauve, Olive, Mist, Taupe) and the radius (saved in `lib/ui-store.ts`; `index.html` applies them before first paint). Base-color tokens are generated from the shadcn registry by `npm run sync:colors` into `src/base-colors.css` + `src/lib/base-colors.ts`; do not edit those by hand. Dropdowns use shadcn `NativeSelect`/`NativeSelectOption` (`components/ui/native-select.tsx`, default `w-fit`: pass a width class such as `w-full`), never a bare `<select>`.
- `components/ui/*` must stay byte-identical to the shadcn registry (`base-nova`): add/update only with `npx shadcn add <name> --overwrite`, never edit by hand; check with `npx shadcn add <name> --diff` (expect "No changes"; the CLI sometimes writes a stray `"use client"`, remove it). Pages compose those components the way the shadcn docs do (Field/FieldLabel/FieldError, InputGroup for search boxes, Combobox chips for multi-pick, RadioGroup/Checkbox choice cards, Item for rows, Empty, Alert, Card, data-table example markup) and do not restyle them with size/colour classes; layout classes are fine. App-wide wrappers over them live in `components/common.tsx` (`Field`, `CheckboxField`, `SwitchField`, `Section`, `EmptyState`, `ErrorState`). Multi-select Comboboxes ignore Base UI's `escape-key` value change (Escape would clear every chip).
- Add/edit and "view details" never navigate to a separate page: they open a dialog. Config-driven resources (`resources.tsx`) use `ResourceDialog` (state only). Dedicated forms are child routes of their list (`routes.tsx`: `withDialogs(list, [dialog("new", …), dialog(":id", …)])`) rendered in `RouteDialog` (`components/form-dialog.tsx`; size `md`/`lg`/`xl`, or `full` = almost the whole viewport for content-heavy forms/details such as product, category, order, CMS page, news, menu, widget, cart rule), so URLs like `/products/24` still deep-link; the list keeps rendering against its own last URL behind the dialog (background-location pattern in `ListWithDialogs`). Forms use `DialogForm` (header, scrolling body, footer Huỷ + submit, `extra` actions on the left), `DialogLoading` while fetching, and call `useRouteDialog().close()` after saving; `Section` renders as a FieldSet inside dialogs. Every app dialog puts `className={dialogHeaderBar}` (`lib/dialog.ts`) on `DialogHeader` so the header is a band matching the stock `DialogFooter`, and has a `DialogFooter` (at least "Đóng"/"Huỷ"). Detail views (order, shipment, stock history) are route dialogs too, using `DialogView` (footer actions + "Đóng"); a child route of a dialog route opens as a nested dialog (order detail > "ship"). Management pages (inventory, warehouse products, table rates, tax import, translations) stay pages.
- Auth: cookie `.Vibe.BackOffice` (SameSite=Strict). `POST api/account/login` (validates antiforgery itself; only admin/vendor), `POST api/account/logout`, `GET api/account/antiforgery` issues the `XSRF-TOKEN` cookie, `GET api/admin-shell/me`. API calls send `X-XSRF-Token`; `CookieOnlyAutoValidateAntiforgeryTokenAuthorizationFilter` checks cookie-authenticated non-GET `/api` requests. The host returns 401/403 (no redirects); the SPA routes to `/login?returnUrl=`. Unknown `/api/*` = 404, other paths fall back to `index.html`.
- Host is `AddControllers` only (no views): `[ValidateAntiForgeryToken]` and `ViewResult` are not available there.
- Sample data is a back-office-only feature (the storefront has no sample data UI): `GET/POST api/sample-data(/reset)` (admin only, only bundled sets). `SampleContent/` is copied next to the host binaries (`AppContext.BaseDirectory/SampleContent`).
- Themes: `ThemeService`/`ThemeResolver` use the storefront paths; thumbnails at `GET api/themes/{name}/thumbnail`; "preview" opens `{FrontStore:BaseUrl}/?previewTheme=<Name>`.
- HTML from editors is sanitised on save with `Infrastructure/Web/HtmlContent.Sanitize`; uploads are allow-listed (`MediaService`, `api/common/upload` images ≤ 10 MB).

### FrontStore (shop)
- Shopper cookie `.Vibe.Store` (+ `.Vibe.Store.External`, `.Vibe.Store.Antiforgery`); Facebook/Google are registered only when their keys are configured.
- Slug routing: `SlugRouteValueTransformer` (Core.FrontStore) maps `Core_Entity.Slug` to controller actions.
- Public JSON endpoints used by shop scripts live in FrontStore modules (e.g. `LocationApiController`: `/api/countries/{id}/states-provinces`, `/api/states-provinces/{id}/districts`; `BackInStockApiController`). Admin APIs are not reachable from the storefront host.
- Themes in `FrontStoreWeb/Themes/<Theme>` override module views (`ThemeableViewLocationExpander`). `ThemeResolver` picks: `theme` cookie (set by `?previewTheme=`), then setting `Theme`, falling back to `GreenStore`. View components resolve views with `ViewComponentExtensions.GetViewPath` at `/Themes/<Theme>/Areas/<Module>/Views/Shared/Components/<Name>/Default.cshtml` (area = module name, i.e. the 3rd segment of the assembly name). Theme views are compiled into FrontStoreWeb; edits need a rebuild.
- No Bootstrap. Pages a theme does not override (cart, checkout, account, search, contact) use Tailwind `tw:` utilities plus the shared `ui-*` components (`theme-src/shared/ui.css`: `ui-btn`, `ui-input`, `ui-card`, `ui-table`, `ui-alert`, `ui-badge`, `ui-modal`, `ui-collapse`, `ui-dropdown`, …) and `theme-src/shared/reboot.css`; both are compiled into each theme CSS, which `@source`s the module views. Behaviour lives in `_content/VibeCommerce.Module.Core.FrontStore/ui.js` (`vibeUi.showModal/hideModal` on native `<dialog class="ui-modal">`, `data-ui-toggle="modal|collapse|dropdown"`, `data-ui-dismiss`, star ratings from `input.ui-rating`; fires `ui:modal-shown`). jQuery hooks theme layouts must keep: `<dialog id="shopModal">`, `.btn-add-cart`, `.btn-order`, `.cart-badge .badge`, `.product-variation`, `.comparison-item`. The cart page and comments still use AngularJS 1.x (`wwwroot/lib/angular`).
- Module views reach theme partials by absolute path with the current theme (`ThemeResolver.GetCurrentTheme(Context)`), e.g. `_ProductThumbnail` from Search. Hide toggled rows with the `hidden` attribute (`[hidden]` is `display:none !important`) rather than `tw:hidden` when the element also has a display utility such as `tw:flex`.
- Localization strings come from the DB (`EfStringLocalizerFactory`). The request culture is the user's (`EfRequestCultureProvider`, set by `Localization/Localization/SetLanguage`); cultures are read at startup, restart after adding one to `Localization_Culture`.

### Themes (Green Store, Fashion Store)
- Tailwind CSS v4 with prefix `tw:` and **no preflight**. Source `src/FrontStore/theme-src/<Theme>/src/site.css`; `npm install && npm run build` there writes `FrontStoreWeb/wwwroot/themes/<Theme>/site.css` and a Lucide bundle with only the icons used in the views (`vendor/lucide.min.js`). Outputs are committed; rebuild after adding classes/icons.
- Cascade layers: `vendor` (animate.css, Core.FrontStore `site.css`, Catalog.FrontStore `product-detail.css`, smoothproducts, noUiSlider) < `theme` < `base` (`shared/reboot.css`) < `components` (`shared/ui.css`, `gs-*`/`fs-*`) < `utilities`. Theme tokens are emitted with the prefix (`var(--tw-color-action)`, `--tw-color-accent`, `--tw-color-line`, …); each theme defines the semantic ones (`action`, `action-hover`, `accent`, `tint`, `page`, `danger`, `radius-control/field/box`) used by `ui-*`. Import third-party CSS into `vendor` instead of a separate `<link>`.
- No preflight: `border-dashed` needs an explicit width first; `.gs-container`/`.fs-container` must not share an element with margin/padding-inline utilities.
- Fashion Store fonts: Big Shoulders Display (h1–h3, prices) + Be Vietnam Pro; display line-height ≥ ~1.05 for Vietnamese diacritics. Size chart partial `Views/Shared/_FashionSizeChart.cshtml`.
- Seed defaults (`CoreSeedData`): `Theme = GreenStore`, `Global.CurrencyCulture = vi-VN`, `Global.CurrencyDecimalPlace = 0`, `Global.TimeZoneId = Asia/Ho_Chi_Minh`.

### Sample data
- `Module.SampleData/SampleContent/<Set>/ResetToSampleData_Postgres.sql` (one statement per line, run through `ExecuteSqlRaw`, so literal `{`/`}` are doubled) + `Images/` saved through `IMediaService` (file names unique across sets).
- `GreenStore`/`FashionStore` are generated: edit `src/FrontStore/theme-src/<Theme>/sample-data/build_sample_data.py` and run it with python3. Gotchas encoded there: `MediaType.Image = 1`, `ProductLinkType.Super = 1` (variations) vs `Related = 2`, category menu sorts by `DisplayOrder` descending, widget `PublishStart` in the past. FashionStore sizes use `ProductOption` "Size" (Id 2) with one hidden child product per size.
- `src/Database/*.sql`: optional static data (countries, VN provinces/districts, US states, en-US strings) for `psql`, idempotent.

## Gotchas

- Build the solution (or a `.slnf`), not a single host, after changing modules.
- New `DateTimeOffset` values: use `UtcNow`; display with `ToStoreTime()`.
- `GlobalConfiguration` paths differ per host: the back office reaches storefront files through `StorefrontContentRootPath`/`StorefrontWebRootPath`, never its own `ContentRootPath`.
- PDF invoices use DinkToPdf/wkhtmltox. Only `libwkhtmltox.so` (Linux x64) is kept; `wkhtmltox.targets` (imported by both hosts) copies it for Linux builds and `-r linux-x64` publishes, so PDFs do not work on Windows/macOS dev machines. wkhtmltox is unmaintained upstream.
- Removed on purpose (recoverable from git): the AngularJS legacy admin, the former single web host, SQL Server/MySQL/SQLite support and scripts, `Module.HangfireJobs`, `Module.Notifications`, `Module.SignalR`, the theme marketplace ("online themes"), upstream Docker/Travis files (commit `91ec5a1`).
