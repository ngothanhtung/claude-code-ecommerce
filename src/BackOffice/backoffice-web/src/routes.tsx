import { lazy, Suspense, useState, type ComponentType, type ReactNode } from "react"
import { Route, Routes, useLocation, useOutlet, useResolvedPath, type RouteObject } from "react-router"
import { AppLayout } from "@/components/layout"
import { RequireSession } from "@/lib/session"
import { Skeleton } from "@/components/ui/skeleton"
import { RouteDialog } from "@/components/form-dialog"
import { ResourceListPage, type ResourceConfig } from "@/components/resource"
import { RESOURCES, states } from "@/resources"
import { t } from "@/lib/i18n"

function page(load: () => Promise<{ default: ComponentType }>) {
  const Component = lazy(load)
  return (
    <Suspense fallback={<Skeleton className="h-64 w-full" />}>
      <Component />
    </Suspense>
  )
}

const named = <K extends string>(load: () => Promise<Record<K, ComponentType>>, name: K) =>
  page(() => load().then((m) => ({ default: m[name] })))

function resourceRoutes(config: ResourceConfig, base = config.path): RouteObject[] {
  return [{ path: base, element: <ResourceListPage config={config} /> }]
}

/**
 * A list page whose add/edit screens are child routes shown as dialogs (React Router "background location"
 * pattern): while a dialog is open the list keeps rendering against its last own URL, so its page, filters
 * and sort (kept in the query string) stay put behind the dialog.
 */
function ListWithDialogs({ children }: { children: ReactNode }) {
  const location = useLocation()
  const outlet = useOutlet()
  const listPath = useResolvedPath(".").pathname
  const [saved, setSaved] = useState(location)
  if (!outlet && saved !== location) setSaved(location)
  // The saved location only counts if it is this list's own URL: the element is reused across list routes,
  // and a dialog opened from a direct link has no list URL yet (then the list shows its defaults).
  const listLocation = !outlet ? location : saved.pathname === listPath ? saved : { ...location, pathname: listPath, search: "", hash: "" }
  return (
    <>
      <Routes location={listLocation}>
        <Route path="*" element={children} />
      </Routes>
      {outlet}
    </>
  )
}

const withDialogs = (list: ReactNode, children: RouteObject[]) => ({ element: <ListWithDialogs>{list}</ListWithDialogs>, children })
const dialog = (path: string, element: ReactNode, options: { size?: "md" | "lg" | "xl" | "full"; up?: number; children?: RouteObject[] } = {}): RouteObject => ({
  path,
  element: (
    <RouteDialog size={options.size ?? "xl"} up={options.up ?? 1}>
      {element}
    </RouteDialog>
  ),
  children: options.children,
})

const content = () => import("@/pages/content")
const sales = () => import("@/pages/sales")
const system = () => import("@/pages/system")
const catalog = () => import("@/pages/catalog-extra")

function Splash() {
  return (
    <div className="grid min-h-svh place-items-center text-sm text-muted-foreground" role="status">
      {t("Đang tải trang quản trị…")}
    </div>
  )
}

export const routes: RouteObject[] = [
  { path: "login", element: page(() => import("@/pages/login")) },
  {
    element: (
      <RequireSession fallback={<Splash />}>
        <AppLayout />
      </RequireSession>
    ),
    children: [
      { index: true, element: page(() => import("@/pages/dashboard")) },
      {
        path: "products",
        ...withDialogs(page(() => import("@/pages/products/list")), [
          dialog("new", page(() => import("@/pages/products/form")), { size: "full" }),
          dialog(":id", page(() => import("@/pages/products/form")), { size: "full" }),
          dialog(":id/clone", named(catalog, "ProductClonePage"), { size: "md", up: 2 }),
        ]),
      },
      {
        path: "categories",
        ...withDialogs(named(() => import("@/pages/categories"), "CategoryListPage"), [
          dialog("new", named(() => import("@/pages/categories"), "CategoryFormPage"), { size: "full" }),
          dialog(":id", named(() => import("@/pages/categories"), "CategoryFormPage"), { size: "full" }),
        ]),
      },
      { path: "brands", element: page(() => import("@/pages/brands")) },
      {
        path: "orders",
        ...withDialogs(named(() => import("@/pages/orders"), "OrderListPage"), [
          dialog("new", named(sales, "OrderCreatePage"), { size: "full" }),
          // Order detail is a dialog; creating a shipment opens a nested dialog on top of it.
          dialog(":id", named(() => import("@/pages/orders"), "OrderDetailPage"), { size: "full", children: [dialog("ship", named(sales, "ShipmentCreatePage"))] }),
        ]),
      },
      {
        path: "customers",
        ...withDialogs(named(() => import("@/pages/customers"), "CustomerListPage"), [
          dialog("new", named(() => import("@/pages/customers"), "CustomerFormPage")),
          dialog(":id", named(() => import("@/pages/customers"), "CustomerFormPage")),
        ]),
      },
      { path: "reviews", element: page(() => import("@/pages/reviews")) },
      {
        path: "pages",
        ...withDialogs(named(() => import("@/pages/cms-pages"), "PageListPage"), [
          dialog("new", named(() => import("@/pages/cms-pages"), "PageFormPage"), { size: "full" }),
          dialog(":id", named(() => import("@/pages/cms-pages"), "PageFormPage"), { size: "full" }),
        ]),
      },
      {
        path: "inventory",
        ...withDialogs(page(() => import("@/pages/inventory")), [dialog("history/:warehouseId/:productId", named(system, "StockHistoryPage"), { size: "lg", up: 3 })]),
      },
      { path: "themes", element: page(() => import("@/pages/themes")) },
      { path: "settings", element: page(() => import("@/pages/settings")) },
      { path: "sample-data", element: page(() => import("@/pages/sample-data")) },

      // Catalog
      { path: "product-prices", element: named(catalog, "ProductPricesPage") },
      { path: "product-templates", ...withDialogs(named(catalog, "ProductTemplateListPage"), [dialog(":id", named(catalog, "ProductTemplateFormPage"), { size: "lg" })]) },
      { path: "translations/:type/:id", element: page(() => import("@/pages/translations")) },

      // Sales
      { path: "shipments", ...withDialogs(named(sales, "ShipmentListPage"), [dialog(":id", named(sales, "ShipmentDetailPage"))]) },
      { path: "cart-rules", ...withDialogs(named(sales, "CartRuleListPage"), [dialog(":id", named(sales, "CartRuleFormPage"), { size: "full" })]) },
      { path: "cart-rule-usages", element: named(sales, "CartRuleUsagePage") },

      // Content
      { path: "widgets", ...withDialogs(named(content, "WidgetListPage"), [dialog(":type/:id", named(content, "WidgetFormPage"), { size: "full", up: 2 })]) },
      { path: "menus", ...withDialogs(named(content, "MenuListPage"), [dialog(":id", named(content, "MenuFormPage"), { size: "full" })]) },
      { path: "news", ...withDialogs(named(content, "NewsListPage"), [dialog(":id", named(content, "NewsFormPage"), { size: "full" })]) },
      { path: "comments", element: page(() => content().then((m) => ({ default: () => <m.ModerationPage kind="comments" /> }))) },
      { path: "review-replies", element: page(() => content().then((m) => ({ default: () => <m.ModerationPage kind="replies" /> }))) },
      { path: "contacts", element: named(content, "ContactListPage") },
      { path: "languages", element: page(() => import("@/pages/languages")) },
      { path: "localization", element: named(content, "LocalizationPage") },

      // System
      { path: "payments", ...withDialogs(named(system, "PaymentProvidersPage"), [dialog(":provider", named(system, "PaymentConfigPage"), { size: "lg" })]) },
      { path: "shipping", element: named(system, "ShippingProvidersPage") },
      { path: "shipping/table-rate", element: named(system, "TableRatePage") },
      { path: "tax-rates/import", element: named(system, "TaxRateImportPage") },
      { path: "warehouses/:warehouseId/products", element: named(system, "WarehouseProductsPage") },

      // Simple config-driven entities
      ...RESOURCES.flatMap((r) => resourceRoutes(r)),
      ...resourceRoutes(states, "countries/:countryId/states"),

      { path: "*", element: named(() => import("@/pages/not-found"), "NotFoundPage") },
    ],
  },
]
