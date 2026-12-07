import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { CheckCircle2Icon, RefreshCwIcon, SettingsIcon, WrenchIcon } from "lucide-react"
import { useState } from "react"
import { Link } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { formatDateTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import { Can } from "@/lib/session"
import { DataTable } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { DetailSection } from "@/components/detail-section"
import { StatusDot, type StatusTone } from "@/components/status"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { qty } from "./shared"

type Issue = {
  kind: string
  warehouseId: number | null
  warehouseName: string | null
  productId: number | null
  productName: string | null
  sku: string | null
  orderId: number | null
  expected: number | null
  actual: number | null
  message: string
}

type LowStock = { warehouseId: number; warehouseName: string; productId: number; productName: string; sku: string | null; quantity: number; reserved: number; available: number; minQuantity: number }

type Monitor = { checkedOn: string; issues: Issue[]; lowStock: LowStock[] }

const KIND: Record<string, { label: string; tone: StatusTone; help: string }> = {
  ledger: { label: t("Lệch sổ kho"), tone: "red", help: t("Tồn thực tế khác tổng các dòng sổ kho: có thay đổi ghi thẳng vào dữ liệu mà không qua sổ.") },
  reserved: { label: t("Lệch hàng đang giữ"), tone: "red", help: t("Số đang giữ của kho khác tổng giữ hàng của các đơn.") },
  negative: { label: t("Tồn âm"), tone: "red", help: t("Tồn âm hoặc giữ nhiều hơn tồn thực tế.") },
  available: { label: t("Lệch số bán được"), tone: "amber", help: t("Số bán được của sản phẩm (hiện ở cửa hàng) khác số tính từ các kho; tự sửa mỗi giờ hoặc bấm “Sửa số bán được”.") },
  "order-short": { label: t("Đơn thiếu hàng"), tone: "amber", help: t("Đơn đang mở chưa giữ đủ hàng (đặt khi kho thiếu hoặc mở lại sau khi huỷ): cần nhập thêm hoặc chuyển kho.") },
  "stale-reservation": { label: t("Giữ hàng thừa"), tone: "amber", help: t("Hàng còn được giữ cho đơn đã huỷ hoặc đã giao.") },
}

export function InventoryMonitorPage() {
  const queryClient = useQueryClient()
  const monitor = useQuery({ queryKey: ["inventory-monitor"], queryFn: () => api<Monitor>("/api/inventory/monitor") })
  const fix = useMutation({
    mutationFn: () => api<{ fixedCount: number }>("/api/inventory/monitor/fix-availability", { method: "POST" }),
    onSuccess: ({ fixedCount }) => {
      toast.success(t("Đã tính lại số bán được của {0} sản phẩm", [fixedCount]))
      queryClient.invalidateQueries({ queryKey: ["inventory-monitor"] })
    },
  })
  const m = monitor.data
  const byKind = Object.keys(KIND).map((kind) => ({ kind, rows: m?.issues.filter((i) => i.kind === kind) ?? [] }))
  const hasAvailability = (m?.issues ?? []).some((i) => i.kind === "available")

  return (
    <>
      <PageHeader
        title={t("Giám sát kho")}
        description={t("Đối soát tồn kho với sổ kho và đơn hàng, và các sản phẩm sắp hết. Hệ thống kiểm tra mỗi giờ và gửi email tổng hợp mỗi sáng khi có vấn đề.")}
        actions={
          <>
            <Button variant="outline" disabled={monitor.isFetching} onClick={() => monitor.refetch()}>
              <RefreshCwIcon aria-hidden /> {t("Kiểm tra lại")}
            </Button>
            <Can permission="inventory.approve">
              <Button variant="outline" render={<Link to="/inventory-monitor/settings" />} nativeButton={false}>
                <SettingsIcon aria-hidden /> {t("Cài đặt")}
              </Button>
            </Can>
          </>
        }
      />
      {monitor.error ? (
        <ErrorState error={monitor.error} />
      ) : (
        <div className="grid gap-4">
          {m ? (
            m.issues.length ? (
              <Alert variant="destructive">
                <AlertTitle>{t("Phát hiện {0} vấn đề", [m.issues.length])}</AlertTitle>
                <AlertDescription>{t("Kiểm tra lúc {0}.", [formatDateTime(m.checkedOn)])}</AlertDescription>
              </Alert>
            ) : (
              <Alert>
                <CheckCircle2Icon aria-hidden />
                <AlertTitle>{t("Tồn kho khớp sổ kho và đơn hàng")}</AlertTitle>
                <AlertDescription>{t("Kiểm tra lúc {0}.", [formatDateTime(m.checkedOn)])}</AlertDescription>
              </Alert>
            )
          ) : null}
          {byKind
            .filter((g) => g.rows.length)
            .map((g) => (
              <DetailSection
                key={g.kind}
                title={
                  <span className="flex items-center gap-2">
                    <StatusDot tone={KIND[g.kind].tone}>{KIND[g.kind].label}</StatusDot>
                    <span className="text-muted-foreground">({g.rows.length})</span>
                  </span>
                }
                description={KIND[g.kind].help}
                actions={
                  g.kind === "available" && hasAvailability ? (
                    <Can permission="inventory.approve">
                      <Button size="sm" variant="outline" disabled={fix.isPending} onClick={() => fix.mutate()}>
                        <WrenchIcon aria-hidden /> {t("Sửa số bán được")}
                      </Button>
                    </Can>
                  ) : undefined
                }
              >
                <div className="px-4 pb-2">
                  <DataTable
                    caption={KIND[g.kind].label}
                    rows={g.rows}
                    getRowKey={(i) => `${i.kind}-${i.warehouseId}-${i.productId}-${i.orderId}`}
                    empty={null}
                    columns={[
                      {
                        key: "what",
                        header: t("Đối tượng"),
                        cell: (i) => (
                          <span className="grid">
                            {i.productId ? (
                              i.warehouseId ? (
                                <Link to={`/inventory/card/${i.warehouseId}/${i.productId}`} className="font-medium hover:underline">
                                  {i.productName}
                                </Link>
                              ) : (
                                <Link to={`/products/${i.productId}`} className="font-medium hover:underline">
                                  {i.productName}
                                </Link>
                              )
                            ) : null}
                            <span className="text-xs text-muted-foreground">{[i.sku, i.warehouseName].filter(Boolean).join(" · ")}</span>
                            {i.orderId ? (
                              <Link to={`/orders/${i.orderId}`} className="text-xs hover:underline">
                                {t("Đơn #{0}", [i.orderId])}
                              </Link>
                            ) : null}
                          </span>
                        ),
                      },
                      { key: "expected", header: t("Đúng ra"), className: "text-right tabular-nums", cell: (i) => qty(i.expected) },
                      { key: "actual", header: t("Thực tế"), className: "text-right tabular-nums", cell: (i) => qty(i.actual) },
                      { key: "message", header: t("Chi tiết"), className: "text-muted-foreground", cell: (i) => i.message },
                    ]}
                  />
                </div>
              </DetailSection>
            ))}
          <DetailSection
            title={t("Sắp hết hàng ({0})", [m?.lowStock.length ?? 0])}
            description={t("Có thể bán (tồn trừ đang giữ) bằng hoặc dưới mức tồn tối thiểu của kho. Đặt mức tồn tối thiểu ở thẻ kho của sản phẩm.")}
            actions={
              <Can permission="inventory.manage">
                <Button size="sm" variant="outline" render={<Link to="/stock-receipts/new" />} nativeButton={false}>
                  {t("Tạo phiếu nhập")}
                </Button>
              </Can>
            }
          >
            <div className="px-4 pb-2">
              <DataTable
                caption={t("Sắp hết hàng")}
                rows={m?.lowStock}
                isLoading={monitor.isLoading}
                getRowKey={(i) => `${i.warehouseId}-${i.productId}`}
                empty={<EmptyState title={t("Không có sản phẩm nào dưới mức tồn tối thiểu")} />}
                columns={[
                  {
                    key: "product",
                    header: t("Sản phẩm"),
                    sortValue: (i) => i.productName,
                    cell: (i) => (
                      <span className="grid">
                        <Link to={`/inventory/card/${i.warehouseId}/${i.productId}`} className="font-medium hover:underline">
                          {i.productName}
                        </Link>
                        {i.sku ? <span className="text-xs text-muted-foreground">{i.sku}</span> : null}
                      </span>
                    ),
                  },
                  { key: "warehouse", header: t("Kho"), sortValue: (i) => i.warehouseName, cell: (i) => i.warehouseName },
                  { key: "qty", header: t("Tồn"), className: "text-right tabular-nums", sortValue: (i) => i.quantity, cell: (i) => qty(i.quantity) },
                  { key: "reserved", header: t("Đang giữ"), className: "text-right tabular-nums", sortValue: (i) => i.reserved, cell: (i) => qty(i.reserved) },
                  {
                    key: "available",
                    header: t("Có thể bán"),
                    className: "text-right tabular-nums",
                    sortValue: (i) => i.available,
                    cell: (i) => <span className={i.available <= 0 ? "font-medium text-destructive" : "font-medium"}>{qty(i.available)}</span>,
                  },
                  { key: "min", header: t("Tối thiểu"), className: "text-right tabular-nums", sortValue: (i) => i.minQuantity, cell: (i) => qty(i.minQuantity) },
                ]}
              />
            </div>
          </DetailSection>
        </div>
      )}
    </>
  )
}

/* ---------------------------------------------------------------- Settings */

type Settings = { requireSeparateApprover: boolean; alertEmail: string | null }

export function InventorySettingsPage() {
  const query = useQuery({ queryKey: ["inventory-settings"], queryFn: () => api<Settings>("/api/inventory/settings") })
  if (!query.data) return <DialogLoading title={t("Cài đặt kho")} error={query.error} />
  return <SettingsForm settings={query.data} />
}

function SettingsForm({ settings }: { settings: Settings }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const [form, setForm] = useState({ requireSeparateApprover: settings.requireSeparateApprover, alertEmail: settings.alertEmail ?? "" })
  const save = useMutation({
    mutationFn: () => api("/api/inventory/settings", { method: "PUT", json: form }),
    onSuccess: () => {
      toast.success(t("Đã lưu cài đặt kho"))
      queryClient.invalidateQueries({ queryKey: ["inventory-settings"] })
      close()
    },
  })
  return (
    <DialogForm
      title={t("Cài đặt kho")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
    >
      <Section title={t("Kiểm soát")}>
        <SwitchField
          id="inv-separate"
          label={t("Người duyệt khác người lập")}
          description={t("Phiếu nhập, xuất, chuyển kho và kiểm kê phải do người khác người lập phiếu duyệt.")}
          checked={form.requireSeparateApprover}
          onCheckedChange={(on) => setForm({ ...form, requireSeparateApprover: on })}
        />
        <Field label={t("Email nhận cảnh báo")} htmlFor="inv-email" hint={t("Mỗi sáng (từ 7 giờ) gửi tổng hợp vấn đề tồn kho và hàng sắp hết. Để trống để tắt.")}>
          <Input id="inv-email" type="email" maxLength={450} value={form.alertEmail} onChange={(e) => setForm({ ...form, alertEmail: e.target.value })} />
        </Field>
      </Section>
    </DialogForm>
  )
}
