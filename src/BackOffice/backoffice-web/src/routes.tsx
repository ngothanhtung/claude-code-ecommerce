import { lazy, Suspense, type ComponentType } from "react"
import type { RouteObject } from "react-router"
import { AppLayout } from "@/components/layout"
import { RequireSession } from "@/lib/session"
import { Skeleton } from "@/components/ui/skeleton"
import { ResourceFormPage, ResourceListPage, type ResourceConfig } from "@/components/resource"
import { RESOURCES, states } from "@/resources"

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
  const routes: RouteObject[] = [{ path: base, element: <ResourceListPage config={config} /> }]
  if (config.form === "page") routes.push({ path: `${base}/:id`, element: <ResourceFormPage config={config} /> })
  return routes
}

const content = () => import("@/pages/content")
const sales = () => import("@/pages/sales")
const system = () => import("@/pages/system")
const catalog = () => import("@/pages/catalog-extra")

function Splash() {
  return (
    <div className="grid min-h-svh place-items-center text-sm text-muted-foreground" role="status">
      Đang tải trang quản trị…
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
      { path: "products", element: page(() => import("@/pages/products/list")) },
      { path: "products/new", element: page(() => import("@/pages/products/form")) },
      { path: "products/:id", element: page(() => import("@/pages/products/form")) },
      { path: "categories", element: named(() => import("@/pages/categories"), "CategoryListPage") },
      { path: "categories/new", element: named(() => import("@/pages/categories"), "CategoryFormPage") },
      { path: "categories/:id", element: named(() => import("@/pages/categories"), "CategoryFormPage") },
      { path: "brands", element: page(() => import("@/pages/brands")) },
      { path: "orders", element: named(() => import("@/pages/orders"), "OrderListPage") },
      { path: "orders/:id", element: named(() => import("@/pages/orders"), "OrderDetailPage") },
      { path: "customers", element: named(() => import("@/pages/customers"), "CustomerListPage") },
      { path: "customers/new", element: named(() => import("@/pages/customers"), "CustomerFormPage") },
      { path: "customers/:id", element: named(() => import("@/pages/customers"), "CustomerFormPage") },
      { path: "reviews", element: page(() => import("@/pages/reviews")) },
      { path: "pages", element: named(() => import("@/pages/cms-pages"), "PageListPage") },
      { path: "pages/new", element: named(() => import("@/pages/cms-pages"), "PageFormPage") },
      { path: "pages/:id", element: named(() => import("@/pages/cms-pages"), "PageFormPage") },
      { path: "inventory", element: page(() => import("@/pages/inventory")) },
      { path: "themes", element: page(() => import("@/pages/themes")) },
      { path: "settings", element: page(() => import("@/pages/settings")) },
      { path: "sample-data", element: page(() => import("@/pages/sample-data")) },

      // Catalog
      { path: "products/:id/clone", element: named(catalog, "ProductClonePage") },
      { path: "product-prices", element: named(catalog, "ProductPricesPage") },
      { path: "product-templates", element: named(catalog, "ProductTemplateListPage") },
      { path: "product-templates/:id", element: named(catalog, "ProductTemplateFormPage") },
      { path: "translations/:type/:id", element: page(() => import("@/pages/translations")) },

      // Sales
      { path: "orders/new", element: named(sales, "OrderCreatePage") },
      { path: "orders/:orderId/ship", element: named(sales, "ShipmentCreatePage") },
      { path: "shipments", element: named(sales, "ShipmentListPage") },
      { path: "shipments/:id", element: named(sales, "ShipmentDetailPage") },
      { path: "cart-rules", element: named(sales, "CartRuleListPage") },
      { path: "cart-rules/:id", element: named(sales, "CartRuleFormPage") },
      { path: "cart-rule-usages", element: named(sales, "CartRuleUsagePage") },

      // Content
      { path: "widgets", element: named(content, "WidgetListPage") },
      { path: "widgets/:type/:id", element: named(content, "WidgetFormPage") },
      { path: "menus", element: named(content, "MenuListPage") },
      { path: "menus/:id", element: named(content, "MenuFormPage") },
      { path: "news", element: named(content, "NewsListPage") },
      { path: "news/:id", element: named(content, "NewsFormPage") },
      { path: "comments", element: page(() => content().then((m) => ({ default: () => <m.ModerationPage kind="comments" /> }))) },
      { path: "review-replies", element: page(() => content().then((m) => ({ default: () => <m.ModerationPage kind="replies" /> }))) },
      { path: "contacts", element: named(content, "ContactListPage") },
      { path: "localization", element: named(content, "LocalizationPage") },

      // System
      { path: "payments", element: named(system, "PaymentProvidersPage") },
      { path: "payments/:provider", element: named(system, "PaymentConfigPage") },
      { path: "shipping", element: named(system, "ShippingProvidersPage") },
      { path: "shipping/table-rate", element: named(system, "TableRatePage") },
      { path: "tax-rates/import", element: named(system, "TaxRateImportPage") },
      { path: "warehouses/:warehouseId/products", element: named(system, "WarehouseProductsPage") },
      { path: "inventory/history/:warehouseId/:productId", element: named(system, "StockHistoryPage") },

      // Simple config-driven entities
      ...RESOURCES.flatMap((r) => resourceRoutes(r)),
      ...resourceRoutes(states, "countries/:countryId/states"),

      { path: "*", element: named(() => import("@/pages/not-found"), "NotFoundPage") },
    ],
  },
]
