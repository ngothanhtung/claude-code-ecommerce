import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { CopyIcon, KeyRoundIcon, MonitorSmartphoneIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime } from "@/lib/format"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { Can, useCan } from "@/lib/session"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { StatusChip, StatusDot } from "@/components/status"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { FloorSummarySection } from "./pos-restaurant"

/*
  Cash registers (api/pos-registers): each sells from one store warehouse and is used from paired computers. A pairing
  code (8 characters, 10 minutes, one use) is read out to whoever installs the POS app, together with the server address;
  revoking a device locks it out on its next request.
*/

type RegisterRow = {
  id: number
  name: string
  code: string
  warehouseId: number
  warehouseName: string
  isActive: boolean
  deviceCount: number
  lastSeenOn: string | null
  hasOpenShift: boolean
  createdOn: string
  template: number
}

type DeviceItem = {
  id: number
  name: string
  pairedOn: string
  pairedByName: string | null
  lastSeenOn: string | null
  lastSeenIp: string | null
  revokedOn: string | null
  revokedByName: string | null
}

type RegisterDetail = {
  id: number
  name: string
  code: string
  warehouseId: number
  warehouseName: string
  isActive: boolean
  hasOpenShift: boolean
  canDelete: boolean
  createdOn: string
  devices: DeviceItem[]
  template: number
  hasOpenTabs: boolean
}

type RegisterForm = { name: string; code: string; warehouseId: string; isActive: boolean; template: string }

/** PosRegisterTemplate: what the register's selling screen is made for. */
const TEMPLATES = [
  { value: "1", label: t("Bán lẻ"), description: t("Quét mã, giỏ hàng, thanh toán ngay.") },
  { value: "2", label: t("Nhà hàng"), description: t("Sơ đồ bàn, gọi món gửi bếp, tách hoá đơn, phí phục vụ.") },
]

const templateLabel = (template: number) => TEMPLATES.find((x) => x.value === String(template))?.label ?? "—"

type PairingCode = { code: string; expiresOn: string; expiresInSeconds: number; serverUrl: string | null }

type WarehouseOption = { id: number; name: string; code: string }

const REGISTER_FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Status",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "active", label: t("Đang dùng") },
      { value: "inactive", label: t("Ngừng dùng") },
    ],
  },
]

const EMPTY_FORM: RegisterForm = { name: "", code: "", warehouseId: "", isActive: true, template: "1" }

function usePosWarehouses() {
  return useQuery({ queryKey: ["pos-warehouses"], queryFn: () => api<WarehouseOption[]>("/api/pos-registers/warehouses") })
}

/** "/pos-registers": registers with their warehouse, devices and whether a shift is open. */
export function PosRegisterListPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(REGISTER_FILTERS)
  const [sort, setSort] = useUrlSort({ predicate: "Code", reverse: false })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["pos-registers", page, pageSize, sort, q, filters.search],
    queryFn: () => fetchGrid<RegisterRow>("/api/pos-registers/grid", { page, pageSize, search: { Search: q || undefined, ...filters.search }, sort }),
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
        title={t("Máy bán hàng")}
        description={t("Mỗi máy bán hàng tại quầy bán từ một kho của cửa hàng. Ghép máy tính cài ứng dụng POS với máy bằng mã ghép, và cấp quyền “Bán tại quầy” cho thu ngân.")}
        actions={
          <Can permission="pos.manage">
            <Button render={<Link to="/pos-registers/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm máy bán hàng")}
            </Button>
          </Can>
        }
      />
      <div className="mb-4">
        <FilterBar defs={REGISTER_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo tên hoặc mã máy")} placeholder={t("Tên, mã máy…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách máy bán hàng")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          rowHref={(r) => `/pos-registers/${r.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title={t("Chưa có máy bán hàng")} description={t("Thêm máy bán hàng cho từng quầy thu ngân của cửa hàng.")} />}
          columns={[
            {
              key: "name",
              sortKey: "Name",
              header: t("Máy bán hàng"),
              cell: (r) => (
                <div className="grid">
                  <Link to={`/pos-registers/${r.id}`} className="font-medium hover:text-primary hover:underline">
                    {r.name}
                  </Link>
                  <span className="font-mono text-xs text-muted-foreground">{r.code}</span>
                </div>
              ),
            },
            { key: "warehouse", sortKey: "Warehouse.Name", header: t("Kho"), cell: (r) => r.warehouseName },
            { key: "template", sortKey: "Template", header: t("Kiểu bán hàng"), cell: (r) => templateLabel(r.template) },
            {
              key: "status",
              sortKey: "IsActive",
              header: t("Trạng thái"),
              cell: (r) =>
                !r.isActive ? (
                  <StatusDot tone="grey">{t("Ngừng dùng")}</StatusDot>
                ) : r.hasOpenShift ? (
                  <StatusDot tone="blue">{t("Đang mở ca")}</StatusDot>
                ) : (
                  <StatusDot tone="green">{t("Đang dùng")}</StatusDot>
                ),
            },
            { key: "devices", header: t("Thiết bị"), className: "text-right tabular-nums", cell: (r) => r.deviceCount },
            {
              key: "lastSeen",
              header: t("Hoạt động gần nhất"),
              className: "text-muted-foreground",
              cell: (r) => (r.lastSeenOn ? formatDateTime(r.lastSeenOn) : "—"),
            },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (r) => formatDate(r.createdOn) },
          ]}
        />
      )}
    </>
  )
}

/** Route dialog "/pos-registers/new" and "/pos-registers/:id". */
export function PosRegisterFormPage() {
  const { id } = useParams()
  const isNew = id === "new"
  const register = useQuery({ queryKey: ["pos-register", id], queryFn: () => api<RegisterDetail>(`/api/pos-registers/${id}`), enabled: !isNew })
  if (isNew) return <PosRegisterEditor />
  if (!register.data) return <DialogLoading title={t("Máy bán hàng")} error={register.error} />
  return <PosRegisterEditor key={`${register.data.id}-${register.data.name}-${register.data.code}-${register.data.warehouseId}-${register.data.isActive}-${register.data.template}`} register={register.data} />
}

function toForm(register: RegisterDetail): RegisterForm {
  return { name: register.name, code: register.code, warehouseId: String(register.warehouseId), isActive: register.isActive, template: String(register.template) }
}

function PosRegisterEditor({ register }: { register?: RegisterDetail }) {
  const { close, replacePath } = useRouteDialog()
  const queryClient = useQueryClient()
  const canManage = useCan()("pos.manage")
  const warehouses = usePosWarehouses()
  const [form, setForm] = useState<RegisterForm>(register ? toForm(register) : EMPTY_FORM)
  const set = <K extends keyof RegisterForm>(key: K, value: RegisterForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["pos-registers"] })
    if (register) queryClient.invalidateQueries({ queryKey: ["pos-register", String(register.id)] })
  }
  const payload = () => ({ name: form.name, code: form.code, warehouseId: Number(form.warehouseId) || 0, isActive: form.isActive, template: Number(form.template) })
  const save = useMutation({
    mutationFn: () =>
      register
        ? api(`/api/pos-registers/${register.id}`, { method: "PUT", json: payload() })
        : api<{ id: number }>("/api/pos-registers", { method: "POST", json: payload() }),
    onSuccess: (result) => {
      refresh()
      if (register) {
        toast.success(t("Đã lưu máy bán hàng"))
        close()
      } else {
        toast.success(t("Đã thêm máy bán hàng. Tạo mã ghép để cài máy tính bán hàng."))
        // Stay in the dialog of the new register, where its pairing code is made.
        replacePath(`/pos-registers/${(result as { id: number }).id}`)
      }
    },
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/pos-registers/${register?.id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá máy bán hàng"))
      refresh()
      close()
    },
  })

  // Every option, plus the register's current warehouse when it is no longer a valid choice (turned off since).
  const options = (warehouses.data ?? []).map((w) => ({ value: w.id, label: `${w.name} (${w.code})` }))
  if (register && !options.some((o) => String(o.value) === String(register.warehouseId))) {
    options.push({ value: register.warehouseId, label: register.warehouseName })
  }

  return (
    <DialogForm
      title={register ? t("Máy bán hàng {0}", [register.code]) : t("Thêm máy bán hàng")}
      description={register ? t("Tạo lúc {0}", [formatDateTime(register.createdOn)]) : undefined}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={register ? t("Lưu") : t("Thêm máy")}
      submitDisabled={!canManage}
      extra={
        register && canManage ? (
          <ConfirmAction
            trigger={
              <Button
                type="button"
                variant="ghost"
                className="text-destructive hover:text-destructive"
                disabled={!register.canDelete}
                title={register.canDelete ? undefined : t("Máy đã có ca hoặc đơn bán nên không xoá được. Hãy ngừng dùng máy.")}
              >
                <Trash2Icon aria-hidden /> {t("Xoá")}
              </Button>
            }
            title={t("Xoá máy bán hàng {0}?", [register.code])}
            description={t("Các thiết bị đã ghép với máy này không dùng được nữa.")}
            confirmLabel={t("Xoá máy")}
            onConfirm={() => remove.mutateAsync()}
          />
        ) : undefined
      }
    >
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Section
          title={t("Máy bán hàng")}
          actions={
            register ? (
              <StatusChip tone={!register.isActive ? "grey" : register.hasOpenShift ? "blue" : "green"}>
                {!register.isActive ? t("Ngừng dùng") : register.hasOpenShift ? t("Đang mở ca") : t("Đang dùng")}
              </StatusChip>
            ) : undefined
          }
        >
          <Field label={t("Tên máy")} htmlFor="pos-name" required>
            <Input id="pos-name" maxLength={450} value={form.name} disabled={!canManage} placeholder={t("Quầy 1")} onChange={(e) => set("name", e.target.value)} />
          </Field>
          <Field label={t("Mã máy")} htmlFor="pos-code" required hint={t("Mã ngắn in trên hoá đơn, ví dụ Q1. Chữ cái không dấu, chữ số hoặc dấu gạch ngang.")}>
            <Input
              id="pos-code"
              className="font-mono uppercase"
              maxLength={20}
              autoComplete="off"
              value={form.code}
              disabled={!canManage}
              onChange={(e) => set("code", e.target.value.toUpperCase())}
            />
          </Field>
          <Field
            label={t("Kho")}
            htmlFor="pos-warehouse"
            required
            hint={register?.hasOpenShift ? t("Đóng ca đang mở trước khi đổi kho.") : t("Hàng bán ở máy này được giữ và xuất từ kho này.")}
          >
            <SelectInput
              id="pos-warehouse"
              className="w-full"
              value={form.warehouseId}
              disabled={!canManage}
              placeholder={t("Chọn kho")}
              onValueChange={(value) => set("warehouseId", value)}
              options={options}
            />
          </Field>
          <Field
            label={t("Kiểu bán hàng")}
            htmlFor="pos-template"
            hint={
              register?.hasOpenShift
                ? t("Đóng ca đang mở trước khi đổi kiểu bán hàng.")
                : register?.hasOpenTabs
                  ? t("Máy còn đơn bàn đang mở: thanh toán hoặc huỷ hết trước khi đổi kiểu.")
                  : TEMPLATES.find((x) => x.value === form.template)?.description
            }
          >
            <SelectInput
              id="pos-template"
              className="w-full"
              value={form.template}
              disabled={!canManage}
              onValueChange={(value) => set("template", value || "1")}
              options={TEMPLATES.map(({ value, label }) => ({ value, label }))}
            />
          </Field>
          <SwitchField
            id="pos-active"
            label={t("Đang dùng")}
            description={t("Máy ngừng dùng không ghép được thiết bị, không mở ca và không bán được.")}
            checked={form.isActive}
            onCheckedChange={(value) => set("isActive", value)}
          />
        </Section>

        {register ? (
          <div className="grid content-start gap-4">
            {register.template === 2 ? <FloorSummarySection registerId={register.id} /> : null}
            {canManage ? <PairingSection register={register} onIssued={refresh} /> : null}
            <DevicesSection register={register} canManage={canManage} onChanged={refresh} />
          </div>
        ) : null}
      </div>
    </DialogForm>
  )
}

/**
 * Seconds left until `deadline` (a Date.now() value; 0 when past), ticking every second, never more than `total`
 * (before the first tick `now` is still the time the component mounted).
 */
function useSecondsLeft(deadline: number | null, total: number) {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    if (!deadline) return
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [deadline])
  return deadline ? Math.min(total, Math.max(0, Math.round((deadline - now) / 1000))) : 0
}

function PairingSection({ register, onIssued }: { register: RegisterDetail; onIssued: () => void }) {
  // The deadline is counted from the server's "seconds left", so a wrong computer clock does not matter.
  const [issued, setIssued] = useState<(PairingCode & { deadline: number }) | null>(null)
  const secondsLeft = useSecondsLeft(issued?.deadline ?? null, issued?.expiresInSeconds ?? 0)
  const expired = issued !== null && secondsLeft === 0
  const create = useMutation({
    mutationFn: () => api<PairingCode>(`/api/pos-registers/${register.id}/pairing-code`, { method: "POST" }),
    onSuccess: (code) => {
      setIssued({ ...code, deadline: Date.now() + code.expiresInSeconds * 1000 })
      onIssued()
    },
  })
  const copy = (text: string) => {
    void navigator.clipboard.writeText(text).then(() => toast.success(t("Đã chép")))
  }

  return (
    <Section
      title={t("Ghép thiết bị")}
      description={t("Mở ứng dụng POS trên máy tính bán hàng, nhập địa chỉ máy chủ và mã ghép. Mã dùng một lần, hết hạn sau 10 phút; tạo mã mới thì mã cũ hết hiệu lực.")}
    >
      {!register.isActive ? (
        <p className="text-sm text-muted-foreground">{t("Máy đã ngừng dùng nên không ghép được thiết bị.")}</p>
      ) : issued && !expired ? (
        <Alert>
          <KeyRoundIcon aria-hidden />
          <AlertTitle>{t("Mã ghép")}</AlertTitle>
          <AlertDescription className="grid gap-3">
            <div className="flex items-center gap-2">
              <span className="font-mono text-2xl tracking-widest text-foreground tabular-nums" aria-live="polite">
                {issued.code}
              </span>
              <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Chép mã ghép")} onClick={() => copy(issued.code)}>
                <CopyIcon />
              </Button>
            </div>
            <div className="grid gap-1">
              <span>{t("Địa chỉ máy chủ")}</span>
              {issued.serverUrl ? (
                <div className="flex items-center gap-2">
                  <span className="font-mono text-foreground">{issued.serverUrl}</span>
                  <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Chép địa chỉ máy chủ")} onClick={() => copy(issued.serverUrl!)}>
                    <CopyIcon />
                  </Button>
                </div>
              ) : (
                <span>{t("Chưa cấu hình PosApi:PublicUrl ở máy chủ quản trị; hỏi người quản trị hệ thống địa chỉ của máy chủ POS.")}</span>
              )}
            </div>
            <span className="tabular-nums">
              {t("Hết hạn sau {0}", [`${Math.floor(secondsLeft / 60)}:${String(secondsLeft % 60).padStart(2, "0")}`])}
            </span>
          </AlertDescription>
        </Alert>
      ) : (
        <div className="flex flex-wrap items-center gap-3">
          <Button type="button" variant="outline" disabled={create.isPending} onClick={() => create.mutate()}>
            <KeyRoundIcon aria-hidden /> {expired ? t("Tạo mã mới") : t("Tạo mã ghép")}
          </Button>
          {expired ? <span className="text-sm text-muted-foreground">{t("Mã ghép đã hết hạn.")}</span> : null}
        </div>
      )}
    </Section>
  )
}

function DevicesSection({ register, canManage, onChanged }: { register: RegisterDetail; canManage: boolean; onChanged: () => void }) {
  const revoke = useMutation({
    mutationFn: (device: DeviceItem) => api(`/api/pos-registers/devices/${device.id}`, { method: "DELETE" }),
    onSuccess: (_, device) => {
      toast.success(t("Đã thu hồi thiết bị {0}", [device.name]))
      onChanged()
    },
  })

  return (
    <Section title={t("Thiết bị")} description={t("Máy tính đã ghép với máy bán hàng này. Thu hồi thì thiết bị bị chặn ngay ở lệnh kế tiếp.")}>
      {register.devices.length ? (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>{t("Thiết bị")}</TableHead>
              <TableHead>{t("Hoạt động gần nhất")}</TableHead>
              <TableHead>{t("Trạng thái")}</TableHead>
              {canManage ? <TableHead className="w-10" /> : null}
            </TableRow>
          </TableHeader>
          <TableBody>
            {register.devices.map((d) => (
              <TableRow key={d.id}>
                <TableCell className="whitespace-normal">
                  <span className="grid">
                    <span className="font-medium">{d.name}</span>
                    <span className="text-xs text-muted-foreground">
                      {t("Ghép lúc {0}", [formatDateTime(d.pairedOn)])}
                      {d.pairedByName ? ` · ${d.pairedByName}` : ""}
                    </span>
                  </span>
                </TableCell>
                <TableCell className="whitespace-normal">
                  <span className="grid">
                    <span>{d.lastSeenOn ? formatDateTime(d.lastSeenOn) : "—"}</span>
                    {d.lastSeenIp ? <span className="font-mono text-xs text-muted-foreground">{d.lastSeenIp}</span> : null}
                  </span>
                </TableCell>
                <TableCell className="whitespace-normal">
                  {d.revokedOn ? (
                    <span className="grid">
                      <StatusDot tone="grey">{t("Đã thu hồi")}</StatusDot>
                      <span className="text-xs text-muted-foreground">
                        {formatDateTime(d.revokedOn)}
                        {d.revokedByName ? ` · ${d.revokedByName}` : ""}
                      </span>
                    </span>
                  ) : (
                    <StatusDot tone="green">{t("Đang dùng")}</StatusDot>
                  )}
                </TableCell>
                {canManage ? (
                  <TableCell className="text-right">
                    {d.revokedOn ? null : (
                      <ConfirmAction
                        trigger={
                          <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Thu hồi {0}", [d.name])} className="text-destructive hover:text-destructive">
                            <Trash2Icon />
                          </Button>
                        }
                        title={t("Thu hồi thiết bị {0}?", [d.name])}
                        description={t("Thiết bị này không gọi được máy chủ POS nữa, kể cả khi thu ngân đang đăng nhập. Muốn dùng lại thì phải ghép lại bằng mã mới.")}
                        confirmLabel={t("Thu hồi")}
                        onConfirm={() => revoke.mutateAsync(d)}
                      />
                    )}
                  </TableCell>
                ) : null}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      ) : (
        <EmptyState
          title={t("Chưa có thiết bị")}
          description={t("Tạo mã ghép rồi nhập mã trong ứng dụng POS trên máy tính bán hàng.")}
          action={<MonitorSmartphoneIcon aria-hidden className="size-5 text-muted-foreground" />}
        />
      )}
    </Section>
  )
}
