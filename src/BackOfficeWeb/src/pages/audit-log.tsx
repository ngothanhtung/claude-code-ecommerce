import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { useSearchParams } from "react-router"
import { fetchGrid } from "@/lib/api"
import { formatDateTime } from "@/lib/format"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { StatusDot } from "@/components/status"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

/* Audit log (api/audit-logs): sign-ins and every change made through the admin API, newest first. */

type AuditRow = {
  id: number
  createdOn: string
  userId: number | null
  userEmail: string | null
  action: string
  entityType: string | null
  entityId: string | null
  description: string | null
  request: string | null
  statusCode: number | null
  ipAddress: string | null
}

/** Sign-in events (written by AccountApiController). */
const AUTH_ACTIONS: Record<string, string> = {
  "auth.login": t("Đăng nhập"),
  "auth.login-failed": t("Đăng nhập thất bại"),
  "auth.locked-out": t("Tài khoản bị tạm khoá"),
  "auth.two-factor-failed": t("Sai mã xác thực hai bước"),
  "auth.logout": t("Đăng xuất"),
  "auth.password-reset-requested": t("Yêu cầu đặt lại mật khẩu"),
  "auth.password-reset": t("Đặt lại mật khẩu"),
  "auth.password-changed": t("Đổi mật khẩu"),
  "auth.two-factor-enabled": t("Bật xác thực hai bước"),
  "auth.two-factor-disabled": t("Tắt xác thực hai bước"),
  "auth.recovery-codes-renewed": t("Tạo lại mã khôi phục"),
}

const METHOD_LABEL: Record<string, string> = { POST: t("Thêm / thao tác"), PUT: t("Sửa"), DELETE: t("Xoá"), PATCH: t("Sửa") }

const failed = (r: AuditRow) => (r.statusCode ?? 0) >= 400 || r.action.endsWith("-failed") || r.action === "auth.locked-out"

function actionLabel(r: AuditRow) {
  if (AUTH_ACTIONS[r.action]) return AUTH_ACTIONS[r.action]
  const method = r.request?.split(" ")[0] ?? ""
  return `${METHOD_LABEL[method] ?? method} · ${r.entityType ?? r.action}${r.entityId ? ` #${r.entityId}` : ""}`
}

const AUDIT_FILTERS: FilterDef[] = [
  {
    key: "kind",
    field: "Kind",
    label: t("Loại"),
    type: "multi",
    options: [
      { value: "auth", label: t("Đăng nhập và bảo mật") },
      { value: "changes", label: t("Thay đổi dữ liệu") },
    ],
  },
  {
    key: "result",
    field: "Result",
    label: t("Kết quả"),
    type: "multi",
    options: [
      { value: "ok", label: t("Thành công") },
      { value: "failed", label: t("Thất bại / bị từ chối") },
    ],
  },
  { key: "created", field: "Created", label: t("Thời gian"), type: "date" },
]

export function AuditLogPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(AUDIT_FILTERS)
  const [sort, setSort] = useUrlSort({ predicate: "Id", reverse: true })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["audit-log", page, pageSize, sort, q, filters.search],
    queryFn: () => fetchGrid<AuditRow>("/api/audit-logs/grid", { page, pageSize, search: { Search: q || undefined, ...filters.search }, sort }),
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

  return (
    <>
      <PageHeader
        title={t("Nhật ký thao tác")}
        description={t("Đăng nhập (cả lần thất bại), đổi mật khẩu, xác thực hai bước và mọi thay đổi dữ liệu trong trang quản trị. Nội dung dữ liệu gửi lên không được lưu.")}
      />
      <div className="mb-4">
        <FilterBar defs={AUDIT_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo email, địa chỉ hoặc ghi chú")} placeholder={t("Email, /api/…, ghi chú…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Nhật ký thao tác")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title={t("Không có mục nào")} description={t("Thử bộ lọc khác hoặc xoá từ khoá tìm kiếm.")} />}
          columns={[
            { key: "time", sortKey: "Id", header: t("Thời gian"), className: "whitespace-nowrap text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
            { key: "user", sortKey: "UserEmail", header: t("Người thực hiện"), cell: (r) => r.userEmail ?? <span className="text-muted-foreground">—</span> },
            {
              key: "action",
              header: t("Thao tác"),
              cell: (r) => (
                <div className="grid">
                  <span>{actionLabel(r)}</span>
                  {r.description ? <span className="text-xs text-muted-foreground">{t(r.description)}</span> : null}
                </div>
              ),
            },
            { key: "request", header: t("Yêu cầu"), cell: (r) => (r.request ? <code className="font-mono text-xs">{r.request}</code> : null) },
            {
              key: "result",
              sortKey: "StatusCode",
              header: t("Kết quả"),
              cell: (r) => (
                <StatusDot tone={failed(r) ? "red" : "green"}>
                  {failed(r) ? t("Thất bại") : t("Thành công")}
                  {r.statusCode ? <span className="text-muted-foreground tabular-nums"> ({r.statusCode})</span> : null}
                </StatusDot>
              ),
            },
            { key: "ip", sortKey: "IpAddress", header: "IP", className: "font-mono text-xs text-muted-foreground", cell: (r) => r.ipAddress },
          ]}
        />
      )}
    </>
  )
}
