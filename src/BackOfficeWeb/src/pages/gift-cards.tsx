import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { MailIcon, PlusIcon, SettingsIcon, SparklesIcon, Trash2Icon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { ORDER_STATUS } from "@/lib/labels"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { ConfirmAction } from "@/components/confirm"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { NumberInput } from "@/components/number-input"
import { StatusChip, StatusDot, type StatusTone } from "@/components/status"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { InputGroup, InputGroupAddon, InputGroupButton, InputGroupInput } from "@/components/ui/input-group"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Textarea } from "@/components/ui/textarea"
import { Can } from "@/lib/session"

/** GiftCardType: 0 = virtual (emailed), 1 = physical (shipped). */
type GiftCardType = 0 | 1

type GiftCardRow = {
  id: number
  type: GiftCardType
  code: string | null
  amount: number
  remainingAmount: number
  isActivated: boolean
  recipientName: string | null
  recipientEmail: string | null
  isRecipientNotified: boolean
  purchasedWithOrderId: number | null
  usageCount: number
  createdOn: string
}

type GiftCardUsage = {
  id: number
  orderId: number
  orderStatus: string | null
  customerName: string | null
  usedAmount: number
  createdOn: string
  returnedOn: string | null
}

type GiftCardDetail = {
  id: number
  type: GiftCardType
  code: string | null
  amount: number
  remainingAmount: number
  isActivated: boolean
  recipientName: string | null
  recipientEmail: string | null
  senderName: string | null
  senderEmail: string | null
  message: string | null
  isRecipientNotified: boolean
  purchasedWithOrderId: number | null
  purchasedWithOrderStatus: string | null
  purchasedByName: string | null
  purchasedProductName: string | null
  createdOn: string
  latestUpdatedOn: string
  usages: GiftCardUsage[]
}

type GiftCardForm = {
  type: GiftCardType
  amount: number | null
  isActivated: boolean
  code: string
  recipientName: string
  recipientEmail: string
  senderName: string
  senderEmail: string
  message: string
}

/** GiftCardSettings (app settings "GiftCards.*"). */
type GiftCardSettings = {
  showGiftCardBox: boolean
  allowCheckBalance: boolean
  /** OrderStatus value (30 PaymentReceived, 60 Shipped, 70 Complete) or 0 = by hand. */
  activationOrderStatus: number
  deactivateOnCancel: boolean
  notifyRecipientOnActivation: boolean
}

const TYPE_LABEL: Record<GiftCardType, string> = { 0: t("Điện tử"), 1: t("Vật lý") }

/** Shown state of a card: usable, waiting for activation, or spent. */
function cardState(card: { isActivated: boolean; remainingAmount: number }): { tone: StatusTone; label: string } {
  if (!card.isActivated) return { tone: "grey", label: t("Chưa kích hoạt") }
  if (card.remainingAmount <= 0) return { tone: "amber", label: t("Đã dùng hết") }
  return { tone: "green", label: t("Đang dùng được") }
}

const FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Statuses",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "active", label: t("Đang dùng được") },
      { value: "inactive", label: t("Chưa kích hoạt") },
      { value: "used", label: t("Đã dùng hết") },
    ],
  },
  {
    key: "type",
    field: "Types",
    label: t("Loại thẻ"),
    type: "multi",
    numeric: true,
    options: [
      { value: "0", label: TYPE_LABEL[0] },
      { value: "1", label: TYPE_LABEL[1] },
    ],
  },
  { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
]

/** "Bán hàng > Thẻ quà tặng" (nopCommerce-style): cards bought as gift card products or added by hand. */
export function GiftCardListPage() {
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const filters = useUrlFilters(FILTERS)
  const search = { Search: q || undefined, ...filters.search }
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["gift-cards", page, pageSize, search, sort],
    queryFn: () => fetchGrid<GiftCardRow>("/api/gift-cards/grid", { page, pageSize, search, sort }),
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
  const filtered = q !== "" || Object.keys(filters.values).length > 0

  return (
    <>
      <PageHeader
        title={t("Thẻ quà tặng")}
        description={t("Mỗi sản phẩm thẻ quà tặng khách mua tạo một thẻ. Thẻ được kích hoạt (có mã) theo trạng thái đơn hàng hoặc bằng tay; khách nhập mã ở bước thanh toán để trừ vào đơn hàng, số dư còn lại dùng cho lần sau.")}
        actions={
          <>
            <Button variant="outline" render={<Link to="/gift-cards/settings" />}>
              <SettingsIcon aria-hidden /> {t("Cài đặt")}
            </Button>
            <Can permission="gift-cards.manage"><Button render={<Link to="/gift-cards/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm thẻ")}
            </Button></Can>
          </>
        }
      />
      <div className="mb-4">
        <FilterBar defs={FILTERS} filters={filters}>
          <SearchInput
            label={t("Tìm thẻ quà tặng")}
            placeholder={t("Mã thẻ, người nhận, người gửi, mã đơn…")}
            value={q}
            onChange={(value) => update({ q: value, page: 1 })}
          />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Thẻ quà tặng")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          rowHref={(r) => `/gift-cards/${r.id}`}
          empty={
            <EmptyState
              title={filtered ? t("Không có thẻ nào khớp bộ lọc") : t("Chưa có thẻ quà tặng nào")}
              description={filtered ? undefined : t("Bật “Là thẻ quà tặng” ở mục Giá bán của sản phẩm, hoặc thêm thẻ bằng tay.")}
              action={
                filtered ? (
                  <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                    {t("Xoá bộ lọc")}
                  </Button>
                ) : undefined
              }
            />
          }
          columns={[
            {
              key: "code",
              sortKey: "Code",
              header: t("Mã thẻ"),
              cell: (r) =>
                r.code ? (
                  <Link className="font-mono font-medium hover:underline" to={`/gift-cards/${r.id}`}>
                    {r.code}
                  </Link>
                ) : (
                  <Link className="text-muted-foreground hover:underline" to={`/gift-cards/${r.id}`}>
                    {t("Chưa có mã")}
                  </Link>
                ),
            },
            { key: "type", sortKey: "Type", header: t("Loại"), cell: (r) => TYPE_LABEL[r.type] },
            { key: "amount", sortKey: "Amount", header: t("Giá trị"), className: "text-right tabular-nums", cell: (r) => money(r.amount) },
            { key: "remaining", sortKey: "RemainingAmount", header: t("Còn lại"), className: "text-right tabular-nums", cell: (r) => money(r.remainingAmount) },
            {
              key: "status",
              sortKey: "IsActivated",
              header: t("Trạng thái"),
              cell: (r) => {
                const state = cardState(r)
                return <StatusDot tone={state.tone}>{state.label}</StatusDot>
              },
            },
            {
              key: "recipient",
              sortKey: "RecipientName",
              header: t("Người nhận"),
              cell: (r) => (
                <span className="grid">
                  <span>{r.recipientName}</span>
                  {r.recipientEmail ? <span className="text-muted-foreground">{r.recipientEmail}</span> : null}
                </span>
              ),
            },
            {
              key: "order",
              sortKey: "PurchasedWithOrderId",
              header: t("Đơn mua"),
              cell: (r) =>
                r.purchasedWithOrderId ? (
                  <Link className="hover:underline" to={`/orders/${r.purchasedWithOrderId}`}>
                    #{r.purchasedWithOrderId}
                  </Link>
                ) : (
                  <span className="text-muted-foreground">{t("Thêm bằng tay")}</span>
                ),
            },
            {
              key: "created",
              sortKey: "CreatedOn",
              header: t("Ngày tạo"),
              cell: (r) => <span title={formatDateTime(r.createdOn)}>{formatDate(r.createdOn)}</span>,
            },
          ]}
        />
      )}
    </>
  )
}

const EMPTY_FORM: GiftCardForm = {
  type: 0,
  amount: null,
  isActivated: true,
  code: "",
  recipientName: "",
  recipientEmail: "",
  senderName: "",
  senderEmail: "",
  message: "",
}

function toForm(card: GiftCardDetail): GiftCardForm {
  return {
    type: card.type,
    amount: card.amount,
    isActivated: card.isActivated,
    code: card.code ?? "",
    recipientName: card.recipientName ?? "",
    recipientEmail: card.recipientEmail ?? "",
    senderName: card.senderName ?? "",
    senderEmail: card.senderEmail ?? "",
    message: card.message ?? "",
  }
}

/** Route dialog "/gift-cards/new" and "/gift-cards/:id". */
export function GiftCardFormPage() {
  const { id } = useParams()
  const isNew = id === "new"
  const card = useQuery({ queryKey: ["gift-card", id], queryFn: () => api<GiftCardDetail>(`/api/gift-cards/${id}`), enabled: !isNew })
  if (isNew) return <GiftCardEditor />
  if (!card.data) return <DialogLoading title={t("Thẻ quà tặng")} error={card.error} />
  // Keyed by the saved state, so the form starts over from the server's values after each save.
  return <GiftCardEditor key={card.data.latestUpdatedOn} card={card.data} />
}

function GiftCardEditor({ card }: { card?: GiftCardDetail }) {
  const money = useMoney()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const [form, setForm] = useState<GiftCardForm>(card ? toForm(card) : EMPTY_FORM)
  const set = <K extends keyof GiftCardForm>(key: K, value: GiftCardForm[K]) => setForm((f) => ({ ...f, [key]: value }))
  const used = card ? card.amount - card.remainingAmount : 0

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["gift-cards"] })
    if (card) queryClient.invalidateQueries({ queryKey: ["gift-card", String(card.id)] })
  }
  const save = useMutation({
    mutationFn: () => (card ? api(`/api/gift-cards/${card.id}`, { method: "PUT", json: form }) : api("/api/gift-cards", { method: "POST", json: form })),
    onSuccess: () => {
      toast.success(card ? t("Đã lưu thẻ quà tặng") : t("Đã thêm thẻ quà tặng"))
      refresh()
      close()
    },
  })
  const generate = useMutation({
    mutationFn: () => api<{ code: string }>("/api/gift-cards/generate-code", { method: "POST" }),
    onSuccess: (result) => set("code", result.code),
  })
  const notify = useMutation({
    mutationFn: () => api(`/api/gift-cards/${card?.id}/notify`, { method: "POST" }),
    onSuccess: () => {
      toast.success(t("Đã gửi thẻ quà tặng cho người nhận"))
      refresh()
    },
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/gift-cards/${card?.id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá thẻ quà tặng"))
      refresh()
      close()
    },
  })

  const state = card ? cardState(card) : null
  const dirty = card ? JSON.stringify(form) !== JSON.stringify(toForm(card)) : true

  return (
    <DialogForm
      title={card ? (card.code ? t("Thẻ quà tặng {0}", [card.code]) : t("Thẻ quà tặng")) : t("Thêm thẻ quà tặng")}
      description={card ? t("Tạo lúc {0} · cập nhật {1}", [formatDateTime(card.createdOn), formatDateTime(card.latestUpdatedOn)]) : undefined}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={card ? t("Lưu") : t("Thêm thẻ")}
      extra={
        card ? (
          <>
            <Button
              type="button"
              variant="outline"
              disabled={notify.isPending || dirty || !card.isActivated || !card.code || !card.recipientEmail}
              title={dirty ? t("Lưu thay đổi trước khi gửi") : undefined}
              onClick={() => notify.mutate()}
            >
              <MailIcon aria-hidden /> {card.isRecipientNotified ? t("Gửi lại cho người nhận") : t("Gửi cho người nhận")}
            </Button>
            <ConfirmAction
              trigger={
                <Button type="button" variant="ghost" className="text-destructive hover:text-destructive" disabled={card.usages.length > 0}>
                  <Trash2Icon aria-hidden /> {t("Xoá")}
                </Button>
              }
              title={t("Xoá thẻ quà tặng?")}
              description={t("Mã thẻ không còn dùng được. Thẻ đã dùng cho đơn hàng thì không xoá được, chỉ tắt kích hoạt.")}
              confirmLabel={t("Xoá")}
              onConfirm={() => remove.mutateAsync()}
            />
          </>
        ) : undefined
      }
    >
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div className="grid content-start gap-4">
          <Section title={t("Thẻ")} actions={state ? <StatusChip tone={state.tone}>{state.label}</StatusChip> : undefined}>
            <Field label={t("Loại thẻ")} htmlFor="gc-type" hint={t("Điện tử: gửi mã qua email cho người nhận. Vật lý: cửa hàng gửi thẻ kèm đơn hàng.")}>
              <SelectInput
                id="gc-type"
                className="w-full"
                value={form.type}
                onValueChange={(value) => set("type", Number(value) as GiftCardType)}
                options={[
                  { value: 0, label: TYPE_LABEL[0] },
                  { value: 1, label: TYPE_LABEL[1] },
                ]}
              />
            </Field>
            <Field
              label={t("Giá trị ban đầu")}
              htmlFor="gc-amount"
              required
              hint={card && used > 0 ? t("Các đơn hàng đã dùng {0}; giá trị không được nhỏ hơn số này.", [money(used)]) : undefined}
            >
              <NumberInput id="gc-amount" money min={0} value={form.amount} onValueChange={(value) => set("amount", value)} />
            </Field>
            {card ? (
              <Field label={t("Số dư còn lại")}>
                <p className="text-sm tabular-nums">{money((form.amount ?? 0) - used)}</p>
              </Field>
            ) : null}
            <SwitchField
              id="gc-activated"
              label={t("Đã kích hoạt")}
              description={t("Chỉ thẻ đã kích hoạt mới dùng được khi thanh toán. Kích hoạt mà chưa có mã thì mã được tạo tự động.")}
              checked={form.isActivated}
              onCheckedChange={(value) => set("isActivated", value)}
            />
            <Field label={t("Mã thẻ")} htmlFor="gc-code" hint={t("Khách nhập mã này ở bước thanh toán. Không phân biệt chữ hoa, chữ thường.")}>
              <InputGroup>
                <InputGroupInput
                  id="gc-code"
                  className="font-mono uppercase"
                  maxLength={64}
                  autoComplete="off"
                  value={form.code}
                  onChange={(e) => set("code", e.target.value.toUpperCase())}
                />
                <InputGroupAddon align="inline-end">
                  <InputGroupButton type="button" disabled={generate.isPending} onClick={() => generate.mutate()}>
                    <SparklesIcon aria-hidden /> {t("Tạo mã")}
                  </InputGroupButton>
                </InputGroupAddon>
              </InputGroup>
            </Field>
          </Section>

          <Section title={t("Người nhận và người gửi")} description={t("Thẻ điện tử được gửi tới email người nhận cùng lời nhắn.")}>
            <Field label={t("Tên người nhận")} htmlFor="gc-recipient-name">
              <Input id="gc-recipient-name" maxLength={450} value={form.recipientName} onChange={(e) => set("recipientName", e.target.value)} />
            </Field>
            <Field label={t("Email người nhận")} htmlFor="gc-recipient-email">
              <Input id="gc-recipient-email" type="email" maxLength={450} value={form.recipientEmail} onChange={(e) => set("recipientEmail", e.target.value)} />
            </Field>
            <Field label={t("Tên người gửi")} htmlFor="gc-sender-name">
              <Input id="gc-sender-name" maxLength={450} value={form.senderName} onChange={(e) => set("senderName", e.target.value)} />
            </Field>
            <Field label={t("Email người gửi")} htmlFor="gc-sender-email">
              <Input id="gc-sender-email" type="email" maxLength={450} value={form.senderEmail} onChange={(e) => set("senderEmail", e.target.value)} />
            </Field>
            <Field label={t("Lời nhắn")} htmlFor="gc-message">
              <Textarea id="gc-message" rows={3} maxLength={2000} value={form.message} onChange={(e) => set("message", e.target.value)} />
            </Field>
          </Section>
        </div>

        {card ? (
          <div className="grid content-start gap-4">
            <DetailSection title={t("Nguồn gốc")}>
              <DetailList>
                <DetailRow label={t("Đơn mua")}>
                  {card.purchasedWithOrderId ? (
                    <span className="grid">
                      <Link to={`/orders/${card.purchasedWithOrderId}`} className="font-medium text-primary hover:underline">
                        #{card.purchasedWithOrderId}
                      </Link>
                      <span className="text-muted-foreground">
                        {[card.purchasedByName, card.purchasedWithOrderStatus ? (ORDER_STATUS[card.purchasedWithOrderStatus]?.label ?? card.purchasedWithOrderStatus) : null]
                          .filter(Boolean)
                          .join(" · ")}
                      </span>
                    </span>
                  ) : (
                    t("Thêm bằng tay")
                  )}
                </DetailRow>
                <DetailRow label={t("Sản phẩm")}>{card.purchasedProductName}</DetailRow>
                <DetailRow label={t("Đã gửi cho người nhận")}>{card.isRecipientNotified ? t("Có") : t("Chưa")}</DetailRow>
              </DetailList>
            </DetailSection>
            <DetailSection title={t("Lịch sử sử dụng")} description={t("Các đơn hàng đã trả bằng thẻ này. Đơn bị huỷ hoặc hoàn tiền được hoàn lại số tiền vào thẻ.")}>
              {card.usages.length ? (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t("Đơn hàng")}</TableHead>
                      <TableHead>{t("Ngày")}</TableHead>
                      <TableHead className="text-right">{t("Số tiền")}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {card.usages.map((u) => (
                      <TableRow key={u.id}>
                        <TableCell>
                          <span className="grid">
                            <Link to={`/orders/${u.orderId}`} className="font-medium hover:underline">
                              #{u.orderId}
                            </Link>
                            <span className="text-muted-foreground">{u.customerName}</span>
                          </span>
                        </TableCell>
                        <TableCell>{formatDateTime(u.createdOn)}</TableCell>
                        <TableCell className="text-right tabular-nums">
                          <span className="grid">
                            <span className={u.returnedOn ? "line-through text-muted-foreground" : undefined}>-{money(u.usedAmount)}</span>
                            {u.returnedOn ? <span className="text-xs text-muted-foreground">{t("Đã hoàn lại {0}", [formatDate(u.returnedOn)])}</span> : null}
                          </span>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              ) : (
                <p className="px-4 py-3 text-sm text-muted-foreground">{t("Thẻ chưa được dùng cho đơn hàng nào.")}</p>
              )}
            </DetailSection>
          </div>
        ) : null}
      </div>
    </DialogForm>
  )
}

const ACTIVATION_STATUSES: { value: number; label: string }[] = [
  { value: 0, label: t("Không tự động (kích hoạt bằng tay)") },
  { value: 30, label: ORDER_STATUS.PaymentReceived.label },
  { value: 60, label: ORDER_STATUS.Shipped.label },
  { value: 70, label: ORDER_STATUS.Complete.label },
]

/** Route dialog "/gift-cards/settings". */
export function GiftCardSettingsPage() {
  const settings = useQuery({ queryKey: ["gift-card-settings"], queryFn: () => api<GiftCardSettings>("/api/gift-cards/settings") })
  if (!settings.data) return <DialogLoading title={t("Cài đặt thẻ quà tặng")} error={settings.error} />
  return <GiftCardSettingsForm settings={settings.data} />
}

function GiftCardSettingsForm({ settings }: { settings: GiftCardSettings }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const [form, setForm] = useState(settings)
  const set = <K extends keyof GiftCardSettings>(key: K, value: GiftCardSettings[K]) => setForm((f) => ({ ...f, [key]: value }))
  const save = useMutation({
    mutationFn: () => api("/api/gift-cards/settings", { method: "PUT", json: form }),
    onSuccess: () => {
      toast.success(t("Đã lưu cài đặt thẻ quà tặng"))
      queryClient.invalidateQueries({ queryKey: ["gift-card-settings"] })
      close()
    },
  })

  return (
    <DialogForm
      title={t("Cài đặt thẻ quà tặng")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu cài đặt")}
    >
      <div className="grid gap-4">
        <Section title={t("Kích hoạt thẻ đã bán")}>
          <Field
            label={t("Kích hoạt khi đơn hàng")}
            htmlFor="gc-activation"
            hint={t("Thẻ của đơn được kích hoạt (và tạo mã) khi đơn chuyển sang trạng thái này hoặc các trạng thái sau.")}
          >
            <SelectInput
              id="gc-activation"
              className="w-full"
              value={form.activationOrderStatus}
              onValueChange={(value) => set("activationOrderStatus", Number(value))}
              options={ACTIVATION_STATUSES}
            />
          </Field>
          <SwitchField
            id="gc-notify"
            label={t("Gửi email cho người nhận")}
            description={t("Khi thẻ điện tử được kích hoạt tự động, gửi mã thẻ tới email người nhận.")}
            checked={form.notifyRecipientOnActivation}
            onCheckedChange={(value) => set("notifyRecipientOnActivation", value)}
          />
          <SwitchField
            id="gc-deactivate"
            label={t("Tắt thẻ khi huỷ đơn")}
            description={t("Đơn mua thẻ bị huỷ hoặc hoàn tiền thì các thẻ của đơn bị tắt kích hoạt.")}
            checked={form.deactivateOnCancel}
            onCheckedChange={(value) => set("deactivateOnCancel", value)}
          />
        </Section>
        <Section title={t("Cửa hàng")}>
          <SwitchField
            id="gc-box"
            label={t("Cho nhập mã thẻ khi thanh toán")}
            description={t("Tắt: khách không dùng được thẻ quà tặng.")}
            checked={form.showGiftCardBox}
            onCheckedChange={(value) => set("showGiftCardBox", value)}
          />
          <SwitchField
            id="gc-balance"
            label={t("Cho khách kiểm tra số dư")}
            description={t("Trang kiểm tra số dư thẻ, giới hạn số lần thử theo địa chỉ IP để chống dò mã.")}
            checked={form.allowCheckBalance}
            onCheckedChange={(value) => set("allowCheckBalance", value)}
          />
        </Section>
      </div>
    </DialogForm>
  )
}

/** OrderPurchasedGiftCardVm: a card an order bought. */
export type OrderPurchasedGiftCard = {
  id: number
  type: GiftCardType
  code: string | null
  amount: number
  remainingAmount: number
  isActivated: boolean
  recipientName: string | null
  recipientEmail: string | null
  isRecipientNotified: boolean
}

/** Gift cards an order bought (order detail); hidden when there are none. */
export function OrderGiftCards({ cards }: { cards: OrderPurchasedGiftCard[] }) {
  const money = useMoney()
  if (!cards?.length) return null
  return (
    <DetailSection title={t("Thẻ quà tặng đã bán")}>
      <DetailList>
        {cards.map((card) => {
          const state = cardState(card)
          return (
            <DetailRow
              key={card.id}
              label={
                <Link to={`/gift-cards/${card.id}`} className="font-mono text-foreground hover:underline">
                  {card.code ?? t("Chưa có mã")}
                </Link>
              }
              hint={`${TYPE_LABEL[card.type]} · ${money(card.amount)}`}
            >
              <span className="grid gap-1">
                <StatusDot tone={state.tone}>{state.label}</StatusDot>
                <span className="text-muted-foreground">
                  {[card.recipientName, card.recipientEmail].filter(Boolean).join(" · ")}
                  {card.isRecipientNotified ? ` · ${t("đã gửi email")}` : ""}
                </span>
              </span>
            </DetailRow>
          )
        })}
      </DetailList>
    </DetailSection>
  )
}
