import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ChevronLeftIcon, ChevronRightIcon, PlusIcon } from "lucide-react"
import { useState } from "react"
import { Link } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { locale, t } from "@/lib/i18n"
import { ORDER_STATUS } from "@/lib/labels"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { NumberInput } from "@/components/number-input"
import { StatusDot, type StatusTone } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Textarea } from "@/components/ui/textarea"

/** RewardPointsSettings (app settings "RewardPoints.*"). */
type RewardPointsSettings = {
  enabled: boolean
  exchangeRate: number
  minimumPointsToUse: number
  maximumPointsPerOrder: number
  maximumRedeemedPercent: number
  pointsForPurchasesAmount: number
  pointsForPurchasesPoints: number
  purchasesPointsValidityDays: number
  minimumOrderTotal: number
  pointsForRegistration: number
  registrationPointsValidityDays: number
  activationDelay: number
  /** 0 = days, 1 = hours. */
  activationDelayPeriod: number
  displayHowMuchWillBeEarned: boolean
  /** OrderStatus value: 30 PaymentReceived, 60 Shipped, 70 Complete. */
  awardedOrderStatus: number
  pageSize: number
}

const AWARDED_STATUSES: { value: number; key: keyof typeof ORDER_STATUS }[] = [
  { value: 30, key: "PaymentReceived" },
  { value: 60, key: "Shipped" },
  { value: 70, key: "Complete" },
]

const count = (value: number) => value.toLocaleString(locale)

/** "Khuyến mãi > Điểm thưởng": the reward points program (nopCommerce-style). */
export function RewardPointsSettingsPage() {
  const queryClient = useQueryClient()
  const money = useMoney()
  const settings = useQuery({ queryKey: ["reward-points-settings"], queryFn: () => api<RewardPointsSettings>("/api/reward-points/settings") })
  const [form, setForm] = useState<RewardPointsSettings | null>(null)
  const [loaded, setLoaded] = useState<RewardPointsSettings | undefined>(undefined)
  const [error, setError] = useState<string | null>(null)
  // Loaded or saved settings replace the form (adjusting state while rendering, as React recommends).
  if (settings.data && settings.data !== loaded) {
    setLoaded(settings.data)
    setForm(settings.data)
  }

  const save = useMutation({
    mutationFn: (value: RewardPointsSettings) => api("/api/reward-points/settings", { method: "PUT", json: value }),
    meta: { silent: true },
    onSuccess: () => {
      setError(null)
      toast.success(t("Đã lưu cài đặt điểm thưởng"))
      queryClient.invalidateQueries({ queryKey: ["reward-points-settings"] })
    },
    onError: (e) => setError(e instanceof Error ? e.message : String(e)),
  })

  if (settings.error) return <ErrorState error={settings.error} />
  if (!form) return <Skeleton className="h-96" />

  const set = <K extends keyof RewardPointsSettings>(key: K, value: RewardPointsSettings[K]) => setForm((f) => (f ? { ...f, [key]: value } : f))
  const dirty = JSON.stringify(form) !== JSON.stringify(settings.data)
  const exampleTotal = form.pointsForPurchasesAmount > 0 ? form.pointsForPurchasesAmount * 5 : 0
  const examplePoints = form.pointsForPurchasesAmount > 0 ? Math.floor(exampleTotal / form.pointsForPurchasesAmount) * form.pointsForPurchasesPoints : 0

  return (
    <>
      <PageHeader
        title={t("Điểm thưởng")}
        description={t("Khách hàng có tài khoản tích điểm khi đăng ký và mua hàng, rồi dùng điểm để trả một phần đơn hàng ở bước thanh toán. Đơn bị huỷ hoặc hoàn tiền sẽ bị thu hồi điểm đã tích và được hoàn điểm đã dùng.")}
        actions={
          <Button disabled={!dirty || save.isPending} onClick={() => save.mutate(form)}>
            {save.isPending ? t("Đang lưu…") : t("Lưu cài đặt")}
          </Button>
        }
      />
      {error ? (
        <Alert variant="destructive" className="mb-6">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      ) : null}
      <div className="grid items-start gap-6 xl:grid-cols-2">
        <Section title={t("Chung")} description={t("Giá trị của điểm và giới hạn khi dùng điểm.")}>
          <SwitchField
            id="rp-enabled"
            label={t("Bật điểm thưởng")}
            description={t("Tắt: khách không tích, không dùng được điểm; điểm đã có vẫn được giữ.")}
            checked={form.enabled}
            onCheckedChange={(value) => set("enabled", value)}
          />
          <Field label={t("Giá trị 1 điểm")} htmlFor="rp-rate" hint={t("Số tiền được giảm cho mỗi điểm khách dùng.")}>
            <NumberInput id="rp-rate" money min={0} value={form.exchangeRate} onValueChange={(value) => set("exchangeRate", value ?? 0)} />
          </Field>
          <Field label={t("Số điểm tối thiểu để dùng")} htmlFor="rp-min" hint={t("Khách cần có ít nhất số điểm này mới dùng được. 0 = không yêu cầu.")}>
            <NumberInput id="rp-min" decimals={0} min={0} value={form.minimumPointsToUse} onValueChange={(value) => set("minimumPointsToUse", value ?? 0)} />
          </Field>
          <Field label={t("Số điểm tối đa mỗi đơn")} htmlFor="rp-max" hint={t("0 = không giới hạn.")}>
            <NumberInput id="rp-max" decimals={0} min={0} value={form.maximumPointsPerOrder} onValueChange={(value) => set("maximumPointsPerOrder", value ?? 0)} />
          </Field>
          <Field label={t("Tối đa % đơn hàng trả bằng điểm")} htmlFor="rp-percent" hint={t("Ví dụ 60: điểm trả tối đa 60% tổng đơn. 0 = không giới hạn.")}>
            <NumberInput id="rp-percent" decimals={2} min={0} max={100} value={form.maximumRedeemedPercent} onValueChange={(value) => set("maximumRedeemedPercent", value ?? 0)} />
          </Field>
        </Section>

        <Section
          title={t("Tích điểm khi mua hàng")}
          description={exampleTotal ? t("Ví dụ: đơn {0} (không tính phí vận chuyển, phí thanh toán) được {1} điểm.", [money(exampleTotal), count(examplePoints)]) : t("Nhập số tiền và số điểm để bật tích điểm khi mua hàng.")}
        >
          <Field label={t("Mỗi số tiền")} htmlFor="rp-step" hint={t("Số tiền khách trả (không gồm phí vận chuyển, phí thanh toán) cho mỗi lần cộng điểm. 0 = không tích điểm khi mua hàng.")}>
            <NumberInput id="rp-step" money min={0} value={form.pointsForPurchasesAmount} onValueChange={(value) => set("pointsForPurchasesAmount", value ?? 0)} />
          </Field>
          <Field label={t("Được số điểm")} htmlFor="rp-step-points">
            <NumberInput id="rp-step-points" decimals={0} min={0} value={form.pointsForPurchasesPoints} onValueChange={(value) => set("pointsForPurchasesPoints", value ?? 0)} />
          </Field>
          <Field label={t("Đơn tối thiểu để tích điểm")} htmlFor="rp-min-order" hint={t("Tổng đơn không gồm phí vận chuyển, phí thanh toán. 0 = không yêu cầu.")}>
            <NumberInput id="rp-min-order" money min={0} value={form.minimumOrderTotal} onValueChange={(value) => set("minimumOrderTotal", value ?? 0)} />
          </Field>
          <Field label={t("Hạn dùng (ngày)")} htmlFor="rp-purchase-days" hint={t("Số ngày điểm mua hàng còn hiệu lực. 0 = không hết hạn.")}>
            <NumberInput id="rp-purchase-days" decimals={0} min={0} value={form.purchasesPointsValidityDays} onValueChange={(value) => set("purchasesPointsValidityDays", value ?? 0)} />
          </Field>
          <Field label={t("Cộng điểm khi đơn hàng")} htmlFor="rp-status" hint={t("Đơn được cộng điểm khi chuyển sang trạng thái này hoặc các trạng thái sau (đến Hoàn tất).")}>
            <SelectInput
              id="rp-status"
              className="w-full"
              value={form.awardedOrderStatus}
              onValueChange={(value) => set("awardedOrderStatus", Number(value))}
              options={AWARDED_STATUSES.map((s) => ({ value: s.value, label: ORDER_STATUS[s.key].label }))}
            />
          </Field>
        </Section>

        <Section title={t("Tích điểm khi đăng ký")} description={t("Tặng điểm cho khách tạo tài khoản ở cửa hàng (web, ứng dụng, đăng nhập mạng xã hội).")}>
          <Field label={t("Điểm thưởng đăng ký")} htmlFor="rp-register" hint={t("0 = không tặng.")}>
            <NumberInput id="rp-register" decimals={0} min={0} value={form.pointsForRegistration} onValueChange={(value) => set("pointsForRegistration", value ?? 0)} />
          </Field>
          <Field label={t("Hạn dùng (ngày)")} htmlFor="rp-register-days" hint={t("0 = không hết hạn.")}>
            <NumberInput id="rp-register-days" decimals={0} min={0} value={form.registrationPointsValidityDays} onValueChange={(value) => set("registrationPointsValidityDays", value ?? 0)} />
          </Field>
        </Section>

        <Section title={t("Kích hoạt và hiển thị")}>
          <Field label={t("Kích hoạt điểm sau")} htmlFor="rp-delay" hint={t("Điểm vừa tích chỉ dùng được sau khoảng thời gian này. 0 = dùng được ngay.")}>
            <div className="flex gap-2">
              <NumberInput id="rp-delay" className="w-32" decimals={0} min={0} value={form.activationDelay} onValueChange={(value) => set("activationDelay", value ?? 0)} />
              <SelectInput
                aria-label={t("Đơn vị")}
                value={form.activationDelayPeriod}
                onValueChange={(value) => set("activationDelayPeriod", Number(value))}
                options={[
                  { value: 0, label: t("ngày") },
                  { value: 1, label: t("giờ") },
                ]}
              />
            </div>
          </Field>
          <SwitchField
            id="rp-display"
            label={t("Hiện số điểm sẽ nhận")}
            description={t("Trang thanh toán cho khách biết đơn hàng sẽ được cộng bao nhiêu điểm.")}
            checked={form.displayHowMuchWillBeEarned}
            onCheckedChange={(value) => set("displayHowMuchWillBeEarned", value)}
          />
          <Field label={t("Số dòng lịch sử mỗi trang")} htmlFor="rp-page-size" hint={t("Trang “Điểm thưởng” trong tài khoản của khách.")}>
            <NumberInput id="rp-page-size" decimals={0} min={1} max={100} value={form.pageSize} onValueChange={(value) => set("pageSize", value ?? 10)} />
          </Field>
        </Section>
      </div>
    </>
  )
}

/** RewardPointsType values. */
const TYPE_LABEL: Record<number, string> = {
  1: t("Thưởng đăng ký"),
  2: t("Tích từ đơn hàng"),
  3: t("Dùng cho đơn hàng"),
  4: t("Cửa hàng điều chỉnh"),
  5: t("Thu hồi điểm của đơn"),
  6: t("Hoàn điểm đã dùng"),
  7: t("Hết hạn"),
}

const STATE: Record<string, { label: string; tone: StatusTone }> = {
  pending: { label: t("Chờ kích hoạt"), tone: "amber" },
  active: { label: t("Còn hiệu lực"), tone: "green" },
  used: { label: t("Đã dùng hết"), tone: "grey" },
  expired: { label: t("Hết hạn"), tone: "red" },
}

type HistoryItem = {
  id: number
  points: number
  remainingPoints: number | null
  usedAmount: number | null
  type: number
  message: string | null
  orderId: number | null
  createdOn: string
  activatedOn: string
  endOn: string | null
  state: string | null
  createdByName: string | null
}

type CustomerRewardPoints = {
  customerId: number
  enabled: boolean
  isRegistered: boolean
  balance: number
  balanceAmount: number
  pending: number
  expiringPoints: number
  nextExpiry: string | null
  history: { items: HistoryItem[]; page: number; pageSize: number; totalCount: number }
}

const PAGE_SIZE = 10

/** A customer's points in the customer dialog: balance, ledger and a manual adjustment. */
export function CustomerRewardPointsSection({ customerId }: { customerId: number }) {
  const money = useMoney()
  const [page, setPage] = useState(1)
  const [adjusting, setAdjusting] = useState(false)
  const data = useQuery({
    queryKey: ["reward-points", customerId, page],
    queryFn: () => api<CustomerRewardPoints>(`/api/reward-points/customers/${customerId}?page=${page}&pageSize=${PAGE_SIZE}`),
    placeholderData: keepPreviousData,
  })
  const title = t("Điểm thưởng")
  if (data.error) return <DetailSection title={title}><div className="p-4"><ErrorState error={data.error} /></div></DetailSection>
  if (!data.data) return <Skeleton className="h-40" />

  const points = data.data
  const pages = Math.max(1, Math.ceil(points.history.totalCount / points.history.pageSize))
  return (
    <DetailSection
      title={title}
      description={points.enabled ? undefined : t("Chương trình điểm thưởng đang tắt.")}
      actions={
        points.isRegistered ? (
          <Button type="button" variant="outline" size="sm" onClick={() => setAdjusting(true)}>
            <PlusIcon />
            {t("Cộng / trừ điểm")}
          </Button>
        ) : null
      }
    >
      {!points.isRegistered ? (
        <div className="p-4">
          <EmptyState title={t("Tài khoản khách vãng lai")} description={t("Chỉ khách hàng có tài khoản mới tích và dùng điểm thưởng.")} />
        </div>
      ) : (
        <>
          <DetailList>
            <DetailRow label={t("Điểm dùng được")}>
              <span className="font-medium tabular-nums">{count(points.balance)}</span>{" "}
              <span className="text-muted-foreground tabular-nums">({money(points.balanceAmount)})</span>
            </DetailRow>
            <DetailRow label={t("Chờ kích hoạt")}>{points.pending ? <span className="tabular-nums">{count(points.pending)}</span> : null}</DetailRow>
            <DetailRow label={t("Sắp hết hạn")}>
              {points.nextExpiry ? <span className="tabular-nums">{t("{0} điểm vào {1}", [count(points.expiringPoints), formatDate(points.nextExpiry)])}</span> : null}
            </DetailRow>
          </DetailList>
          {points.history.totalCount ? (
            <div className="border-t">
              <Table aria-label={t("Lịch sử điểm thưởng")}>
                <TableHeader>
                  <TableRow className="bg-muted/50 hover:bg-muted/50">
                    <TableHead className="pl-4">{t("Thời gian")}</TableHead>
                    <TableHead>{t("Nội dung")}</TableHead>
                    <TableHead className="text-right">{t("Điểm")}</TableHead>
                    <TableHead className="pr-4">{t("Trạng thái")}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {points.history.items.map((item) => (
                    <TableRow key={item.id}>
                      <TableCell className="pl-4 align-top tabular-nums">{formatDateTime(item.createdOn)}</TableCell>
                      <TableCell className="align-top whitespace-normal">
                        {TYPE_LABEL[item.type] ?? item.type}
                        {item.orderId ? (
                          <>
                            {" · "}
                            <Link className="text-primary hover:underline" to={`/orders/${item.orderId}`}>
                              {t("Đơn #{0}", [item.orderId])}
                            </Link>
                          </>
                        ) : null}
                        {item.usedAmount ? <span className="block text-xs text-muted-foreground tabular-nums">{money(item.usedAmount)}</span> : null}
                        {item.message ? <span className="block text-xs text-muted-foreground">{item.message}</span> : null}
                        {item.createdByName ? <span className="block text-xs text-muted-foreground">{t("Bởi {0}", [item.createdByName])}</span> : null}
                      </TableCell>
                      <TableCell className={`text-right align-top font-medium tabular-nums ${item.points < 0 ? "text-destructive" : ""}`}>
                        {item.points > 0 ? "+" : "−"}
                        {count(Math.abs(item.points))}
                      </TableCell>
                      <TableCell className="pr-4 align-top">
                        {item.state ? (
                          <>
                            <StatusDot tone={STATE[item.state].tone}>{STATE[item.state].label}</StatusDot>
                            <span className="block text-xs text-muted-foreground tabular-nums">
                              {item.state === "pending"
                                ? t("Dùng được từ {0}", [formatDateTime(item.activatedOn)])
                                : item.state === "active"
                                  ? item.endOn
                                    ? t("Còn {0} · hết hạn {1}", [count(item.remainingPoints ?? 0), formatDate(item.endOn)])
                                    : t("Còn {0} · không hết hạn", [count(item.remainingPoints ?? 0)])
                                  : null}
                            </span>
                          </>
                        ) : null}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
              {pages > 1 ? (
                <div className="flex items-center justify-end gap-2 border-t px-4 py-2 text-sm">
                  <span className="text-muted-foreground">{t("Trang {0}/{1}", [points.history.page, pages])}</span>
                  <Button type="button" variant="outline" size="icon-sm" aria-label={t("Trang trước")} disabled={page <= 1} onClick={() => setPage(page - 1)}>
                    <ChevronLeftIcon />
                  </Button>
                  <Button type="button" variant="outline" size="icon-sm" aria-label={t("Trang sau")} disabled={page >= pages} onClick={() => setPage(page + 1)}>
                    <ChevronRightIcon />
                  </Button>
                </div>
              ) : null}
            </div>
          ) : (
            <div className="border-t p-4">
              <EmptyState title={t("Chưa có điểm thưởng")} description={t("Khách tích điểm khi đăng ký và khi đơn hàng đạt trạng thái cộng điểm.")} />
            </div>
          )}
        </>
      )}
      <AdjustPointsDialog
        customerId={customerId}
        balance={points.balance}
        open={adjusting}
        onOpenChange={setAdjusting}
        onSaved={() => setPage(1)}
      />
    </DetailSection>
  )
}

/** Adds (positive) or takes off (negative) points. No <form>: it opens inside the customer dialog's form. */
function AdjustPointsDialog({
  customerId,
  balance,
  open,
  onOpenChange,
  onSaved,
}: {
  customerId: number
  balance: number
  open: boolean
  onOpenChange: (open: boolean) => void
  onSaved: () => void
}) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        {/* Mounted while open only, so every opening starts empty. */}
        <AdjustPointsForm customerId={customerId} balance={balance} onClose={() => onOpenChange(false)} onSaved={onSaved} />
      </DialogContent>
    </Dialog>
  )
}

function AdjustPointsForm({ customerId, balance, onClose, onSaved }: { customerId: number; balance: number; onClose: () => void; onSaved: () => void }) {
  const queryClient = useQueryClient()
  const [points, setPoints] = useState<number | null>(null)
  const [validityDays, setValidityDays] = useState<number | null>(null)
  const [message, setMessage] = useState("")
  const [error, setError] = useState<string | null>(null)

  const save = useMutation({
    mutationFn: () => api(`/api/reward-points/customers/${customerId}/adjust`, { method: "POST", json: { points, validityDays, message } }),
    meta: { silent: true },
    onSuccess: () => {
      toast.success((points ?? 0) > 0 ? t("Đã cộng {0} điểm", [count(points ?? 0)]) : t("Đã trừ {0} điểm", [count(-(points ?? 0))]))
      queryClient.invalidateQueries({ queryKey: ["reward-points", customerId] })
      onSaved()
      onClose()
    },
    onError: (e) => setError(e instanceof Error ? e.message : String(e)),
  })

  const submit = () => {
    if (!points) {
      setError(t("Nhập số điểm cộng (dương) hoặc trừ (âm)."))
      return
    }
    if (points < 0 && -points > balance) {
      setError(t("Khách hàng chỉ còn {0} điểm dùng được.", [count(balance)]))
      return
    }
    save.mutate()
  }

  return (
    <>
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{t("Cộng / trừ điểm thưởng")}</DialogTitle>
        <DialogDescription>{t("Số dương để cộng, số âm để trừ. Điểm cộng dùng được ngay. Số dư hiện tại: {0} điểm.", [count(balance)])}</DialogDescription>
      </DialogHeader>
      <div className={`${dialogBody} grid gap-4`}>
        {error ? (
          <Alert variant="destructive">
            <AlertDescription>{error}</AlertDescription>
          </Alert>
        ) : null}
        <Field label={t("Số điểm")} htmlFor="rp-adjust-points" required>
          <NumberInput id="rp-adjust-points" autoFocus decimals={0} allowNegative value={points} onValueChange={setPoints} />
        </Field>
        {(points ?? 0) > 0 ? (
          <Field label={t("Hạn dùng (ngày)")} htmlFor="rp-adjust-days" hint={t("Để trống hoặc 0 = không hết hạn.")}>
            <NumberInput id="rp-adjust-days" decimals={0} min={0} value={validityDays} onValueChange={setValidityDays} />
          </Field>
        ) : null}
        <Field label={t("Ghi chú")} htmlFor="rp-adjust-message" hint={t("Khách hàng thấy ghi chú này trong lịch sử điểm thưởng.")}>
          <Textarea id="rp-adjust-message" rows={2} maxLength={1000} value={message} onChange={(e) => setMessage(e.target.value)} />
        </Field>
      </div>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose}>
          {t("Huỷ")}
        </Button>
        <Button type="button" disabled={save.isPending} onClick={submit}>
          {save.isPending ? t("Đang lưu…") : t("Lưu")}
        </Button>
      </DialogFooter>
    </>
  )
}
