import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { Can, useCan } from "@/lib/session"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { PortalAccountFormPage, PortalAccountStatus } from "@/components/portal-account"
import { Button } from "@/components/ui/button"

/*
  The store's own delivery people (api/shippers). They sign in to the shipper portal on the storefront (/shipper), see only
  the manual shipments assigned to them (shipment dialog > "Người giao hàng") and report pickup / delivery from their phone.
*/

type ShipperRow = {
  id: number
  email: string
  fullName: string
  phoneNumber: string | null
  isActive: boolean
  createdOn: string
  lastSignedInOn: string | null
  isPendingInvite: boolean
  openShipments: number
  delivered30Days: number
  codHeldCount: number
  codHeldAmount: number
}

const SHIPPER_FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Status",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "active", label: t("Đang hoạt động") },
      { value: "inactive", label: t("Đã khoá") },
    ],
  },
]

export function ShipperListPage() {
  const queryClient = useQueryClient()
  const canManage = useCan()("shippers.manage")
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(SHIPPER_FILTERS)
  const [sort, setSort] = useUrlSort({ predicate: "FullName", reverse: false })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["shippers", page, pageSize, sort, q, filters.search],
    queryFn: () => fetchGrid<ShipperRow>("/api/shippers/grid", { page, pageSize, search: { Search: q || undefined, ...filters.search }, sort }),
    placeholderData: keepPreviousData,
  })

  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }

  const remove = useMutation({
    mutationFn: (row: ShipperRow) => api(`/api/shippers/${row.id}`, { method: "DELETE" }),
    onSuccess: (_, row) => {
      toast.success(t("Đã xoá tài khoản {0}", [row.email]))
      queryClient.invalidateQueries({ queryKey: ["shippers"] })
    },
    onError: (error) => toast.error(error instanceof Error ? error.message : String(error)),
  })

  return (
    <>
      <PageHeader
        title={t("Người giao hàng")}
        description={t("Người giao hàng của cửa hàng (tự giao, không qua đơn vị vận chuyển). Họ đăng nhập cổng người giao hàng trên cửa hàng (/shipper) và chỉ thấy vận đơn được giao cho mình.")}
        actions={
          <Can permission="shippers.manage">
            <Button render={<Link to="/shippers/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm người giao hàng")}
            </Button>
          </Can>
        }
      />
      <div className="mb-4">
        <FilterBar defs={SHIPPER_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo họ tên, email hoặc số điện thoại")} placeholder={t("Họ tên, email, số điện thoại…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách người giao hàng")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          rowHref={(r) => `/shippers/${r.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title={t("Chưa có người giao hàng")} description={t("Thêm người giao hàng để giao vận đơn tự giao cho họ.")} />}
          columns={[
            {
              key: "name",
              sortKey: "FullName",
              header: t("Họ tên"),
              cell: (r) => (
                <div className="grid">
                  <Link to={`/shippers/${r.id}`} className="font-medium hover:text-primary hover:underline">
                    {r.fullName}
                  </Link>
                  <span className="text-xs text-muted-foreground">{r.email}</span>
                </div>
              ),
            },
            { key: "phone", header: t("Số điện thoại"), className: "tabular-nums", cell: (r) => r.phoneNumber ?? "—" },
            { key: "status", sortKey: "IsActive", header: t("Trạng thái"), cell: (r) => <PortalAccountStatus account={r} /> },
            {
              key: "open",
              header: t("Đang giao"),
              className: "text-right tabular-nums",
              cell: (r) =>
                r.openShipments ? (
                  <Link className="hover:text-primary hover:underline" to={`/shipments?shipper=${r.id}&status=10,20,30,40,60,70,95`}>
                    {r.openShipments}
                  </Link>
                ) : (
                  "0"
                ),
            },
            { key: "delivered", header: t("Đã giao (30 ngày)"), className: "text-right tabular-nums", cell: (r) => r.delivered30Days },
            {
              key: "cod",
              header: t("Tiền thu hộ chưa nộp"),
              className: "text-right tabular-nums",
              cell: (r) =>
                r.codHeldCount ? (
                  <Link className="hover:text-primary hover:underline" to={`/shipments?shipper=${r.id}&cod=held`}>
                    {money(r.codHeldAmount)} ({r.codHeldCount})
                  </Link>
                ) : (
                  "—"
                ),
            },
            {
              key: "lastSignedIn",
              sortKey: "LastSignedInOn",
              header: t("Đăng nhập gần nhất"),
              className: "text-muted-foreground",
              cell: (r) => (r.lastSignedInOn ? formatDateTime(r.lastSignedInOn) : t("Chưa đăng nhập")),
            },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (r) => formatDate(r.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (r) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [r.fullName])} render={<Link to={`/shippers/${r.id}`} />}>
                    <PencilIcon />
                  </Button>
                  {canManage ? (
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [r.fullName])} className="text-destructive hover:text-destructive">
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá tài khoản {0}?", [r.email])}
                      description={t("Người giao hàng này sẽ không đăng nhập được cổng người giao hàng nữa. Vận đơn họ đã giao vẫn giữ tên họ.")}
                      confirmLabel={t("Xoá tài khoản")}
                      onConfirm={() => remove.mutateAsync(r)}
                    />
                  ) : null}
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

export function ShipperFormPage() {
  const { id } = useParams()
  const canManage = useCan()("shippers.manage")
  return (
    <PortalAccountFormPage
      id={id}
      endpoint="/api/shippers"
      canManage={canManage}
      invalidate={[["shippers"], ["shipment-shippers"]]}
      titles={{ create: t("Thêm người giao hàng"), edit: t("Người giao hàng") }}
      portalNote={t("Đăng nhập tại cổng người giao hàng trên cửa hàng: /shipper.")}
    />
  )
}
