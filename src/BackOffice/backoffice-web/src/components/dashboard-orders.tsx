import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { ChevronDownIcon, Columns3Icon, PlusIcon } from "lucide-react"
import { useState } from "react"
import { Link } from "react-router"
import { fetchGrid } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { ORDER_STATUS } from "@/lib/labels"
import { usePageSize } from "@/lib/ui-store"
import { DataTable, type Column, type SortValue } from "@/components/data-table"
import { EmptyState } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { Label } from "@/components/ui/label"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs"

type OrderRow = { id: number; customerName: string; orderTotal: number; orderStatus: string; createdOn: string }

/** Tabs of the dashboard order table: status code for api/orders/grid and its enum name in the counts. */
const TABS = [
  { value: "all", label: t("Tất cả"), status: undefined, key: undefined },
  { value: "new", label: t("Mới"), status: 1, key: "New" },
  { value: "pending-payment", label: t("Chờ thanh toán"), status: 20, key: "PendingPayment" },
  { value: "shipping", label: t("Đang giao"), status: 50, key: "Shipping" },
  { value: "shipped", label: t("Đã gửi vận chuyển"), status: 60, key: "Shipped" },
  { value: "complete", label: t("Hoàn tất"), status: 70, key: "Complete" },
] as const

type TabValue = (typeof TABS)[number]["value"]

function OrdersTab({ status, hidden }: { status: number | undefined; hidden: Set<string> }) {
  const money = useMoney()
  const pageSize = usePageSize()
  const [page, setPage] = useState(1)
  const [sort, setSort] = useState<SortValue | undefined>({ predicate: "CreatedOn", reverse: true })
  const query = useQuery({
    queryKey: ["orders", "dashboard", status, page, pageSize, sort],
    queryFn: () => fetchGrid<OrderRow>("/api/orders/grid", { page, pageSize, sort, search: { Status: status } }),
    placeholderData: keepPreviousData,
  })
  const columns: Column<OrderRow>[] = [
    { key: "id", sortKey: "Id", header: t("Mã đơn"), cell: (o) => <Link className="font-medium text-primary hover:underline" to={`/orders/${o.id}`}>#{o.id}</Link> },
    { key: "customer", sortKey: "Customer.FullName", header: t("Khách hàng"), cell: (o) => o.customerName },
    {
      key: "status",
      sortKey: "OrderStatus",
      header: t("Trạng thái"),
      cell: (o) => <Badge variant={ORDER_STATUS[o.orderStatus]?.tone ?? "outline"}>{ORDER_STATUS[o.orderStatus]?.label ?? o.orderStatus}</Badge>,
    },
    { key: "total", sortKey: "OrderTotal", header: t("Tổng tiền"), className: "text-right tabular-nums", cell: (o) => money(o.orderTotal) },
    { key: "created", sortKey: "CreatedOn", header: t("Đặt lúc"), className: "text-right text-muted-foreground", cell: (o) => formatDateTime(o.createdOn) },
  ]
  return (
    <DataTable
      caption={t("Đơn hàng")}
      rows={query.data?.items}
      isLoading={query.isLoading}
      getRowKey={(o) => o.id}
      empty={<EmptyState title={t("Chưa có đơn hàng nào")} description={t("Đơn đặt từ cửa hàng sẽ hiện ở đây.")} />}
      page={page}
      pageCount={query.data?.numberOfPages}
      total={query.data?.totalRecord}
      onPageChange={setPage}
      sort={sort}
      onSortChange={(next) => {
        setSort(next)
        setPage(1)
      }}
      columns={columns.filter((c) => !hidden.has(c.key))}
    />
  )
}

/** Order table of the dashboard, laid out like the shadcn/ui dashboard-01 data table (tabs, columns menu, action). */
export function DashboardOrders({ statusCounts }: { statusCounts: Record<string, number> | undefined }) {
  const [tab, setTab] = useState<TabValue>("all")
  const [hidden, setHidden] = useState<Set<string>>(new Set())
  const optional = [
    { key: "customer", label: t("Khách hàng") },
    { key: "status", label: t("Trạng thái") },
    { key: "total", label: t("Tổng tiền") },
    { key: "created", label: t("Đặt lúc") },
  ]
  const count = (key: string | undefined) =>
    key ? statusCounts?.[key] : statusCounts ? Object.values(statusCounts).reduce((a, b) => a + b, 0) : undefined

  return (
    <Tabs value={tab} onValueChange={(value) => setTab(value as TabValue)} className="w-full flex-col justify-start gap-6">
      <div className="flex items-center justify-between">
        <Label htmlFor="orders-view" className="sr-only">
          {t("Lọc theo trạng thái")}
        </Label>
        <NativeSelect id="orders-view" size="sm" className="@4xl/main:hidden" value={tab} onChange={(event) => setTab(event.target.value as TabValue)}>
          {TABS.map((item) => (
            <NativeSelectOption key={item.value} value={item.value}>
              {item.label}
            </NativeSelectOption>
          ))}
        </NativeSelect>
        <TabsList className="hidden **:data-[slot=badge]:size-5 **:data-[slot=badge]:rounded-full **:data-[slot=badge]:bg-muted-foreground/30 **:data-[slot=badge]:px-1 @4xl/main:flex">
          {TABS.map((item) => {
            const n = count(item.key)
            return (
              <TabsTrigger key={item.value} value={item.value}>
                {item.label} {item.key && n ? <Badge variant="secondary">{n}</Badge> : null}
              </TabsTrigger>
            )
          })}
        </TabsList>
        <div className="flex items-center gap-2">
          <DropdownMenu>
            <DropdownMenuTrigger render={<Button variant="outline" size="sm" />}>
              <Columns3Icon data-icon="inline-start" />
              {t("Cột")}
              <ChevronDownIcon data-icon="inline-end" />
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end" className="w-40">
              {optional.map((column) => (
                <DropdownMenuCheckboxItem
                  key={column.key}
                  checked={!hidden.has(column.key)}
                  onCheckedChange={(value) =>
                    setHidden((current) => {
                      const next = new Set(current)
                      if (value) next.delete(column.key)
                      else next.add(column.key)
                      return next
                    })
                  }
                >
                  {column.label}
                </DropdownMenuCheckboxItem>
              ))}
            </DropdownMenuContent>
          </DropdownMenu>
          <Button variant="outline" size="sm" render={<Link to="/orders/new" />}>
            <PlusIcon />
            <span className="hidden lg:inline">{t("Tạo đơn")}</span>
          </Button>
        </div>
      </div>
      {TABS.map((item) => (
        <TabsContent key={item.value} value={item.value} className="relative flex flex-col gap-4 overflow-auto">
          {tab === item.value ? <OrdersTab status={item.status} hidden={hidden} /> : null}
        </TabsContent>
      ))}
    </Tabs>
  )
}
