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
const media = () => import("@/pages/media")
const sales = () => import("@/pages/sales")
const shipments = () => import("@/pages/shipments")
const shippers = () => import("@/pages/shippers")
const pos = () => import("@/pages/pos")
const posShifts = () => import("@/pages/pos-shifts")
const posSettings = () => import("@/pages/pos-settings")
const posRestaurant = () => import("@/pages/pos-restaurant")
const vendors = () => import("@/pages/vendors")
const returns = () => import("@/pages/returns")
const discounts = () => import("@/pages/discounts")
const rewardPoints = () => import("@/pages/reward-points")
const giftCards = () => import("@/pages/gift-cards")
const affiliates = () => import("@/pages/affiliates")
const affiliateProgram = () => import("@/pages/affiliate-program")
const affiliateRates = () => import("@/pages/affiliate-rates")
const system = () => import("@/pages/system")
const stockDocuments = () => import("@/pages/stock/documents")
const stockCounts = () => import("@/pages/stock/counts")
const stockLedger = () => import("@/pages/stock/ledger")
const stockMonitor = () => import("@/pages/stock/monitor")
const catalog = () => import("@/pages/catalog-extra")
const productEditors = () => import("@/pages/products/edit")
const productStock = () => import("@/pages/products/stock")
type ProductEditor = Exclude<keyof Awaited<ReturnType<typeof productEditors>>, "VariantEditPage">
const productEdit = (section: string, name: ProductEditor, size: "md" | "lg" | "xl") =>
  dialog(`edit/${section}`, named(productEditors, name), { size, up: 2 })

function Splash() {
  return (
    <div className="grid min-h-svh place-items-center text-sm text-muted-foreground" role="status">
      {t("Đang tải trang quản trị…")}
    </div>
  )
}

export const routes: RouteObject[] = [
  { path: "login", element: page(() => import("@/pages/login")) },
  { path: "forgot-password", element: page(() => import("@/pages/forgot-password")) },
  { path: "reset-password", element: page(() => import("@/pages/reset-password")) },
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
          // Product detail (read-only sections, Medusa style); each section's edit dialog is nested on top of it.
          dialog(":id", page(() => import("@/pages/products/detail")), {
            size: "full",
            children: [
              productEdit("general", "EditGeneralPage", "xl"),
              productEdit("media", "EditMediaPage", "xl"),
              productEdit("options", "EditOptionsPage", "xl"),
              productEdit("attributes", "EditAttributesPage", "lg"),
              productEdit("documents", "EditDocumentsPage", "lg"),
              productEdit("seo", "EditSeoPage", "lg"),
              productEdit("status", "EditStatusPage", "md"),
              productEdit("pricing", "EditPricingPage", "lg"),
              productEdit("organize", "EditOrganizePage", "lg"),
              productEdit("inventory", "EditInventoryPage", "lg"),
              dialog("edit/components", named(productStock, "EditComponentsPage"), { size: "lg", up: 2 }),
              dialog("variants/new", named(productEditors, "VariantEditPage"), { size: "lg", up: 2 }),
              dialog("variants/:variantId", named(productEditors, "VariantEditPage"), { size: "lg", up: 2 }),
              dialog("clone", named(catalog, "ProductClonePage"), { size: "md" }),
            ],
          }),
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
          dialog(":id", named(() => import("@/pages/orders"), "OrderDetailPage"), {
            size: "full",
            children: [dialog("ship", named(shipments, "ShipmentCreatePage"), { size: "full" }), dialog("status", named(() => import("@/pages/orders"), "OrderStatusPage"))],
          }),
        ]),
      },
      {
        path: "customers",
        ...withDialogs(named(() => import("@/pages/customers"), "CustomerListPage"), [
          dialog("new", named(() => import("@/pages/customers"), "CustomerFormPage")),
          dialog(":id", named(() => import("@/pages/customers"), "CustomerFormPage")),
        ]),
      },
      {
        path: "staff",
        ...withDialogs(named(() => import("@/pages/staff"), "StaffListPage"), [
          dialog("new", named(() => import("@/pages/staff"), "StaffFormPage")),
          dialog("security-settings", named(() => import("@/pages/staff"), "SecuritySettingsPage"), { size: "md" }),
          dialog(":id", named(() => import("@/pages/staff"), "StaffFormPage")),
        ]),
      },
      {
        path: "roles",
        ...withDialogs(named(() => import("@/pages/roles"), "RoleListPage"), [
          dialog("new", named(() => import("@/pages/roles"), "RoleFormPage"), { size: "full" }),
          dialog(":id", named(() => import("@/pages/roles"), "RoleFormPage"), { size: "full" }),
        ]),
      },
      { path: "audit-log", element: named(() => import("@/pages/audit-log"), "AuditLogPage") },
      { path: "account/security", element: page(() => import("@/pages/account-security")) },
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
        ...withDialogs(page(() => import("@/pages/inventory")), [dialog("card/:warehouseId/:productId", named(stockLedger, "StockCardPage"), { size: "full", up: 3 })]),
      },
      { path: "stock-receipts", ...withDialogs(named(stockDocuments, "StockReceiptListPage"), [dialog(":id", named(stockDocuments, "StockReceiptPage"), { size: "full" })]) },
      { path: "stock-issues", ...withDialogs(named(stockDocuments, "StockIssueListPage"), [dialog(":id", named(stockDocuments, "StockIssuePage"), { size: "full" })]) },
      { path: "stock-transfers", ...withDialogs(named(stockDocuments, "StockTransferListPage"), [dialog(":id", named(stockDocuments, "StockTransferPage"), { size: "full" })]) },
      {
        path: "stock-counts",
        ...withDialogs(named(stockCounts, "StockCountListPage"), [
          dialog("new", named(stockCounts, "StockCountCreatePage"), { size: "lg" }),
          dialog(":id", named(stockCounts, "StockCountPage"), { size: "full" }),
        ]),
      },
      { path: "stock-ledger", element: named(stockLedger, "StockLedgerPage") },
      { path: "stock-report", element: named(stockLedger, "StockReportPage") },
      {
        path: "inventory-monitor",
        ...withDialogs(named(stockMonitor, "InventoryMonitorPage"), [dialog("settings", named(stockMonitor, "InventorySettingsPage"), { size: "md" })]),
      },
      { path: "themes", element: page(() => import("@/pages/themes")) },
      { path: "settings", element: page(() => import("@/pages/settings")) },
      { path: "sample-data", element: page(() => import("@/pages/sample-data")) },

      // Catalog
      { path: "product-prices", element: named(catalog, "ProductPricesPage") },
      { path: "product-templates", ...withDialogs(named(catalog, "ProductTemplateListPage"), [dialog(":id", named(catalog, "ProductTemplateFormPage"), { size: "lg" })]) },
      { path: "translations/:type/:id", element: page(() => import("@/pages/translations")) },

      // Sales
      {
        path: "shipments",
        ...withDialogs(named(shipments, "ShipmentListPage"), [
          dialog(":id", named(shipments, "ShipmentDetailPage"), {
            size: "full",
            children: [
              dialog("status", named(shipments, "ShipmentManualStatusPage"), { size: "lg" }),
              dialog("cancel", named(shipments, "ShipmentCancelPage"), { size: "md" }),
              dialog("destination", named(shipments, "ShipmentDestinationPage"), { size: "lg" }),
              dialog("shipper", named(shipments, "ShipmentShipperPage"), { size: "md" }),
            ],
          }),
        ]),
      },
      {
        path: "pos-registers",
        ...withDialogs(named(pos, "PosRegisterListPage"), [
          dialog("new", named(pos, "PosRegisterFormPage"), { size: "lg" }),
          dialog(":id", named(pos, "PosRegisterFormPage"), {
            size: "xl",
            children: [dialog("floor", named(posRestaurant, "PosFloorPage"), { size: "xl" })],
          }),
        ]),
      },
      {
        path: "pos-kitchen",
        ...withDialogs(named(posRestaurant, "PosKitchenPage"), [
          dialog("stations/:id", named(posRestaurant, "PosStationFormPage"), { size: "md" }),
          dialog("modifiers/:id", named(posRestaurant, "PosModifierGroupFormPage"), { size: "xl" }),
        ]),
      },
      {
        path: "pos-shifts",
        ...withDialogs(named(posShifts, "PosShiftListPage"), [
          dialog(":id", named(posShifts, "PosShiftReportPage"), {
            size: "xl",
            children: [dialog("close", named(posShifts, "PosShiftClosePage"), { size: "md" })],
          }),
        ]),
      },
      { path: "pos-settings", element: named(posSettings, "PosSettingsPage") },
      {
        path: "shippers",
        ...withDialogs(named(shippers, "ShipperListPage"), [
          dialog("new", named(shippers, "ShipperFormPage"), { size: "lg" }),
          dialog(":id", named(shippers, "ShipperFormPage"), { size: "lg" }),
        ]),
      },
      {
        path: "vendors",
        ...withDialogs(named(vendors, "VendorListPage"), [
          dialog("new", named(vendors, "VendorFormPage")),
          dialog(":id", named(vendors, "VendorFormPage"), {
            children: [
              dialog("accounts/new", named(vendors, "VendorAccountFormPage"), { size: "lg", up: 2 }),
              dialog("accounts/:accountId", named(vendors, "VendorAccountFormPage"), { size: "lg", up: 2 }),
            ],
          }),
        ]),
      },
      { path: "cart-rules", ...withDialogs(named(discounts, "CartRuleListPage"), [dialog(":id", named(discounts, "CartRuleFormPage"), { size: "full" })]) },
      { path: "cart-rule-usages", element: named(sales, "CartRuleUsagePage") },
      { path: "reward-points", element: named(rewardPoints, "RewardPointsSettingsPage") },
      { path: "affiliates", ...withDialogs(named(affiliates, "AffiliateListPage"), [dialog(":id", named(affiliates, "AffiliateFormPage"), { size: "full" })]) },
      { path: "affiliate-overview", element: named(affiliateProgram, "AffiliateOverviewPage") },
      { path: "affiliate-commissions", element: named(affiliateProgram, "AffiliateCommissionListPage") },
      {
        path: "affiliate-payouts",
        ...withDialogs(named(affiliateProgram, "AffiliatePayoutListPage"), [dialog(":id", named(affiliateProgram, "AffiliatePayoutPage"), { size: "xl" })]),
      },
      {
        path: "affiliate-tiers",
        ...withDialogs(named(affiliateRates, "AffiliateTierListPage"), [dialog(":id", named(affiliateRates, "AffiliateTierPage"), { size: "md" })]),
      },
      { path: "affiliate-rules", element: named(affiliateRates, "AffiliateRuleListPage") },
      { path: "affiliate-settings", element: named(affiliateProgram, "AffiliateSettingsPage") },
      {
        path: "gift-cards",
        ...withDialogs(named(giftCards, "GiftCardListPage"), [
          dialog("settings", named(giftCards, "GiftCardSettingsPage"), { size: "lg" }),
          dialog(":id", named(giftCards, "GiftCardFormPage"), { size: "xl" }),
        ]),
      },
      {
        path: "return-requests",
        ...withDialogs(named(returns, "ReturnRequestListPage"), [dialog(":id", named(returns, "ReturnRequestDetailPage"), { size: "xl" })]),
      },

      // Content
      { path: "widgets", ...withDialogs(named(content, "WidgetListPage"), [dialog(":type/:id", named(content, "WidgetFormPage"), { size: "full", up: 2 })]) },
      { path: "media", ...withDialogs(named(media, "MediaLibraryPage"), [dialog(":id", named(media, "MediaEditPage"), { size: "xl" })]) },
      { path: "widget-zones", ...withDialogs(named(content, "WidgetZoneListPage"), [dialog(":id", named(content, "WidgetZoneFormPage"), { size: "md" })]) },
      { path: "menus", ...withDialogs(named(content, "MenuListPage"), [dialog(":id", named(content, "MenuFormPage"), { size: "full" })]) },
      { path: "news", ...withDialogs(named(content, "NewsListPage"), [dialog(":id", named(content, "NewsFormPage"), { size: "full" })]) },
      { path: "comments", element: page(() => content().then((m) => ({ default: () => <m.ModerationPage kind="comments" /> }))) },
      { path: "review-replies", element: page(() => content().then((m) => ({ default: () => <m.ModerationPage kind="replies" /> }))) },
      { path: "contacts", element: named(content, "ContactListPage") },
      { path: "languages", element: page(() => import("@/pages/languages")) },
      { path: "localization", element: named(content, "LocalizationPage") },

      // System
      { path: "payments", ...withDialogs(named(system, "PaymentProvidersPage"), [dialog(":provider", named(system, "PaymentConfigPage"), { size: "lg" })]) },
      {
        path: "shipping",
        ...withDialogs(named(system, "ShippingProvidersPage"), [
          dialog("ghn", named(shipments, "GhnSettingsPage"), { size: "lg" }),
          dialog("grab", named(shipments, "GrabSettingsPage"), { size: "lg" }),
          dialog("settings", named(shipments, "ShipmentSettingsPage"), { size: "lg" }),
        ]),
      },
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
