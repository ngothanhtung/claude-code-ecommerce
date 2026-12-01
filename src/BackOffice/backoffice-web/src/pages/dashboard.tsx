import { useQuery } from "@tanstack/react-query"
import { PackagePlusIcon, ShoppingBagIcon, StarIcon, PackageIcon, UsersIcon } from "lucide-react"
import { Link } from "react-router"
import { api, fetchGrid } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { ORDER_STATUS } from "@/lib/labels"
import { useSession } from "@/lib/session"
import { DataTable } from "@/components/data-table"
import { EmptyState, PageHeader, Section } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardAction, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card"
import { Skeleton } from "@/components/ui/skeleton"
import { locale, t } from "@/lib/i18n"

type OrderRow = { id: number; customerName: string; orderTotal: number; orderStatus: string; createdOn: string }

function useCount(key: string, path: string, search?: Record<string, unknown>, enabled = true) {
  return useQuery({
    queryKey: ["count", key, search],
    queryFn: async () => (await fetchGrid(path, { page: 1, pageSize: 1, search })).totalRecord,
    enabled,
  })
}

/** Stat tile following the shadcn dashboard "section cards" pattern; the whole card links to the list. */
function StatCard({ label, value, icon: Icon, to, hint }: { label: string; value: number | undefined; icon: typeof PackageIcon; to: string; hint?: string }) {
  return (
    <Link to={to} className="rounded-xl focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none">
      <Card className="h-full">
        <CardHeader>
          <CardDescription>{label}</CardDescription>
          <CardTitle className="text-3xl tabular-nums">{value === undefined ? <Skeleton className="h-9 w-16" /> : value.toLocaleString(locale)}</CardTitle>
          <CardAction>
            <Icon className="size-4 text-muted-foreground" aria-hidden />
          </CardAction>
        </CardHeader>
        {hint ? <CardFooter className="text-sm text-muted-foreground">{hint}</CardFooter> : null}
      </Card>
    </Link>
  )
}

export default function DashboardPage() {
  const session = useSession()
  const money = useMoney()
  const products = useCount("products", "/api/products/grid")
  const orders = useCount("orders", "/api/orders/grid")
  const newOrders = useCount("orders-new", "/api/orders/grid", { Status: 1 })
  const pendingReviews = useCount("reviews-pending", "/api/reviews/grid", { Status: 1 }, session.isAdmin)
  const customers = useCount("customers", "/api/users/grid", { RoleId: 2 }, session.isAdmin)

  const recent = useQuery({
    queryKey: ["orders", "recent"],
    queryFn: () => fetchGrid<OrderRow>("/api/orders/grid", { page: 1, pageSize: 6, sort: { predicate: "CreatedOn", reverse: true } }),
  })

  const mostViewed = useQuery({
    queryKey: ["most-viewed"],
    queryFn: () => api<{ entityId: number; name: string; slug: string; viewedCount: number }[]>("/api/activitylog/most-viewed-entities/Product"),
    enabled: session.isAdmin,
  })
  const keywords = useQuery({ queryKey: ["search-keywords"], queryFn: () => api<{ keyword: string; count: number }[]>("/api/search/most-search-keywords"), enabled: session.isAdmin })

  const firstName = session.fullName.split(" ").filter(Boolean).at(-1) ?? session.fullName

  return (
    <>
      <PageHeader
        title={t("Chào {0}", [firstName])}
        description={t("Tình hình cửa hàng hôm nay.")}
        actions={
          <Button render={<Link to="/products/new" />}>
            <PackagePlusIcon aria-hidden /> {t("Thêm sản phẩm")}
          </Button>
        }
      />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label={t("Đơn hàng mới")} value={newOrders.data} icon={ShoppingBagIcon} to="/orders?status=1" hint={orders.data !== undefined ? t("Tổng {0} đơn", [orders.data.toLocaleString(locale)]) : undefined} />
        <StatCard label={t("Sản phẩm")} value={products.data} icon={PackageIcon} to="/products" />
        {session.isAdmin ? <StatCard label={t("Khách hàng")} value={customers.data} icon={UsersIcon} to="/customers" /> : null}
        {session.isAdmin ? <StatCard label={t("Đánh giá chờ duyệt")} value={pendingReviews.data} icon={StarIcon} to="/reviews?status=1" /> : null}
      </div>

      <div className="mt-8">
        <div className="mb-3 flex items-center justify-between">
          <h2 className="font-semibold">{t("Đơn hàng gần đây")}</h2>
          <Button variant="ghost" size="sm" render={<Link to="/orders" />}>
            {t("Xem tất cả")}
          </Button>
        </div>
        <DataTable
          caption={t("Đơn hàng gần đây")}
          rows={recent.data?.items}
          isLoading={recent.isLoading}
          getRowKey={(row) => row.id}
          empty={<EmptyState title={t("Chưa có đơn hàng nào")} description={t("Đơn hàng mới từ cửa hàng sẽ hiện ở đây.")} />}
          columns={[
            { key: "id", header: t("Mã đơn"), cell: (o) => <Link className="font-medium text-primary hover:underline" to={`/orders/${o.id}`}>#{o.id}</Link> },
            { key: "customer", header: t("Khách hàng"), cell: (o) => o.customerName },
            { key: "status", header: t("Trạng thái"), cell: (o) => <Badge variant={ORDER_STATUS[o.orderStatus]?.tone ?? "outline"}>{ORDER_STATUS[o.orderStatus]?.label ?? o.orderStatus}</Badge> },
            { key: "total", header: t("Tổng tiền"), className: "text-right", cell: (o) => <span className="tabular-nums">{money(o.orderTotal)}</span> },
            { key: "created", header: t("Thời gian"), className: "text-right text-muted-foreground", cell: (o) => formatDateTime(o.createdOn) },
          ]}
        />
      </div>

      {session.isAdmin ? (
        <div className="mt-8 grid gap-6 lg:grid-cols-2">
          <Section title={t("Sản phẩm được xem nhiều")}>
            {mostViewed.data?.length ? (
              <ol className="grid gap-1.5 text-sm">
                {mostViewed.data.map((p) => (
                  <li key={p.entityId} className="flex justify-between gap-3">
                    <a className="hover:underline" href={`/${p.slug}`} target="_blank" rel="noreferrer">
                      {p.name}
                    </a>
                    <span className="tabular-nums text-muted-foreground">{p.viewedCount.toLocaleString(locale)}{" "}{t("lượt")}</span>
                  </li>
                ))}
              </ol>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Chưa có lượt xem nào được ghi nhận.")}</p>
            )}
          </Section>
          <Section title={t("Từ khoá khách tìm nhiều")}>
            {keywords.data?.length ? (
              <ol className="grid gap-1.5 text-sm">
                {keywords.data.map((k) => (
                  <li key={k.keyword} className="flex justify-between gap-3">
                    <span>{k.keyword}</span>
                    <span className="tabular-nums text-muted-foreground">{k.count.toLocaleString(locale)}{" "}{t("lần")}</span>
                  </li>
                ))}
              </ol>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Chưa có lượt tìm kiếm nào.")}</p>
            )}
          </Section>
        </div>
      ) : null}
    </>
  )
}
