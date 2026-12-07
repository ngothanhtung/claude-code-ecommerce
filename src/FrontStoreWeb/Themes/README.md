# Storefront themes

Each theme is its own Razor class library, `VibeCommerce.Theme.<Name>`, loaded by the FrontStoreWeb host as a
module of kind `Theme`. It brings its views, styles, scripts and preview image; the storefront modules know
nothing about it.

```
Themes/
  (../package.json                npm workspace of the storefront: every theme + Core.FrontStoreWeb's browser libraries)
  theme-kit/                      shared by all themes
    storefront.css                module styles compiled into each theme (base, product page, price slider)
    reboot.css, ui.css            base styles and the ui-* components used by pages a theme does not override
    build-icons.mjs               Lucide bundle with only the icons the theme's, modules' and host views use
  VibeCommerce.Theme.GreenStore/
    module.json                   kind "Theme", theme name/display name/thumbnail, dependsOn
    Themes/GreenStore/            views; same layout as a module's: Views/Shared/_Layout.cshtml, Areas/<Module>/Views/...
    Styles/site.css               Tailwind source (prefix tw:, no preflight)
    wwwroot/                      built site.css, vendor/lucide.min.js, the theme's script, thumbnail.png
    sample-data/                  generator of the matching sample data set
```

Bundled themes: `GreenStore` (default seed), `FashionStore` and `Vibe` (the look of the Next.js storefront in
`src/HeadlessWebClients/FrontStoreWebNextjs`, page for page; it has no sample data set of its own).

- Views keep the path `/Themes/<Name>/...` inside the project, so `ThemeableViewLocationExpander` finds them
  before the module views. Override only the views the theme changes; other pages use the module views,
  styled by `theme-kit/ui.css` with the theme's semantic tokens (`--tw-color-action`, `accent`, `line`, ...).
- Assets are served at `/_content/VibeCommerce.Theme.<Name>/...`; link them from the layout with `~/_content/...`.
- Build: `npm install` once in `src/FrontStoreWeb`, then `npm run build` (all themes) or `npm run build` / `npm run watch` in a
  theme folder. With the workspace installed, `dotnet build` rebuilds a theme's assets when its styles or any
  storefront view changed. Outputs are committed.
- The storefront publishes its installed themes to the `Theme.Installed.*` settings at startup; the back office
  lists and switches themes from there.
- Widget zones: `module.json` `theme.widgetZones` lists the zones the theme's views render, so the back office
  can tell admins where widgets will show. Standard zones are strings (`home-featured`, `home-main`,
  `home-after-main`, `category-top`, `category-bottom`, `product-after-details`, `cart-top`, `cart-bottom`,
  `checkout-top`, `checkout-sidebar`, `checkout-success`, `footer-top`; `WidgetZoneKeys`; the cart and checkout zones
  are rendered by module views, so every theme lists them); a zone of the theme's own is `{ "key": "lookbook", "name": "…", "page": "Home" }` and is
  registered at startup. Render one anywhere with
  `@await Component.InvokeAsync("WidgetZone", new { key = "lookbook" })` (optional `containerClass`). The
  architecture tests fail when the list and the views disagree (shared module views such as the cart count for
  every theme).

## Adding a theme

1. Copy a theme folder to `VibeCommerce.Theme.<Name>`, rename the `.csproj`, `Themes/<Name>/`, and update
   `module.json` (`id`, `theme.name`, `theme.displayName`, `theme.widgetZones`), `package.json` (`name`, paths) and the layout's
   `_content` links and partial paths (`/Themes/<Name>/...`).
2. `dotnet sln add --include-references false --solution-folder FrontStoreWeb/Themes <csproj>` (and the
   `FrontStoreWeb.slnf`), reference it from `VibeCommerce.FrontStoreWeb.csproj` and list it in its `modules.json`.
3. `npm install && npm run build` in `src/FrontStoreWeb`, then build the solution.
