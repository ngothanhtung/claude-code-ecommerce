import { useEffect, useState } from "react"
import { useQuery } from "@tanstack/react-query"
import { PrinterIcon } from "lucide-react"
import { toast } from "sonner"
import { SelectInput } from "@/components/common"
import { NumberInput } from "@/components/number-input"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Field, FieldDescription, FieldGroup, FieldLabel, FieldSeparator } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { Switch } from "@/components/ui/switch"
import { language, POS_LANGUAGES, setLanguage, t } from "@/lib/i18n"
import { errorMessage } from "@/lib/problem"
import { hardware } from "@/lib/hardware"
import { useMenu } from "@/lib/restaurant"
import { useSession } from "@/lib/session"
import { saveSettings, useSettings, type MachineSettings, type PrinterSettings } from "@/lib/settings"

/** Settings of this computer: receipt printer, cash drawer, scanner timing, customer display, language. */
export function SettingsDialog({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const saved = useSettings()
  const [draft, setDraft] = useState<MachineSettings>(saved)
  const [testing, setTesting] = useState(false)
  useEffect(() => {
    if (open) setDraft(useSettings.getState())
  }, [open])

  const queues = useQuery({ queryKey: ["printers"], queryFn: hardware.listPrinters, enabled: open })
  const monitors = useQuery({ queryKey: ["monitors"], queryFn: hardware.listMonitors, enabled: open })

  const restaurant = useSession((s) => s.cashier?.register.template === "restaurant")
  const printerKind = draft.printer?.kind ?? "none"
  const set = (patch: Partial<MachineSettings>) => setDraft((d) => ({ ...d, ...patch }))

  const save = async () => {
    await saveSettings(draft)
    toast.success(t("Đã lưu cài đặt máy."))
    onOpenChange(false)
  }

  const testPrint = async () => {
    setTesting(true)
    try {
      await saveSettings(draft)
      await hardware.testPrint()
      toast.success(t("Đã gửi trang in thử."))
    } catch (error) {
      toast.error(t("In thử lỗi: {0}", [errorMessage(error)]))
    } finally {
      setTesting(false)
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[90vh] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>{t("Cài đặt máy")}</DialogTitle>
          <DialogDescription>{t("Chỉ áp dụng cho máy tính này.")}</DialogDescription>
        </DialogHeader>
        {/* Only the fields scroll: "Lưu" stays visible on short screens (the counter window is often 800 px high). */}
        <div className="-mx-4 overflow-y-auto px-4">
          <FieldGroup>
            <Field>
              <FieldLabel htmlFor="printer-kind">{t("Máy in hoá đơn")}</FieldLabel>
              <SelectInput
                id="printer-kind"
                className="w-full"
                value={printerKind}
                onValueChange={(kind) =>
                  set({ printer: kind === "tcp" ? { kind: "tcp", address: draft.printer?.kind === "tcp" ? draft.printer.address : "" } : kind === "queue" ? { kind: "queue", name: queues.data?.[0] ?? "" } : null })
                }
                options={[
                  { value: "none", label: t("Không dùng máy in") },
                  { value: "tcp", label: t("Máy in mạng LAN (cổng 9100)") },
                  { value: "queue", label: t("Máy in của hệ điều hành (USB)") },
                ]}
              />
            </Field>
            {draft.printer?.kind === "tcp" && (
              <Field>
                <FieldLabel htmlFor="printer-address">{t("Địa chỉ máy in")}</FieldLabel>
                <Input id="printer-address" value={draft.printer.address} onChange={(e) => set({ printer: { kind: "tcp", address: e.target.value } })} placeholder="192.168.1.50:9100" />
              </Field>
            )}
            {draft.printer?.kind === "queue" && (
              <Field>
                <FieldLabel htmlFor="printer-queue">{t("Máy in")}</FieldLabel>
                <SelectInput
                  id="printer-queue"
                  className="w-full"
                  value={draft.printer.name}
                  onValueChange={(name) => set({ printer: { kind: "queue", name } })}
                  options={(queues.data ?? []).map((name) => ({ value: name, label: name }))}
                  placeholder={queues.isPending ? t("Đang tìm máy in…") : t("Chọn máy in")}
                />
                <FieldDescription>{t("Máy in nhiệt ESC/POS cài trong hệ điều hành; app gửi lệnh thô (RAW).")}</FieldDescription>
              </Field>
            )}
            {draft.printer && (
              <>
                <Field>
                  <FieldLabel htmlFor="paper">{t("Khổ giấy")}</FieldLabel>
                  <SelectInput
                    id="paper"
                    className="w-full"
                    value={String(draft.paperWidth)}
                    onValueChange={(v) => set({ paperWidth: v === "58" ? 58 : 80 })}
                    options={[
                      { value: "80", label: "80 mm" },
                      { value: "58", label: "58 mm" },
                    ]}
                  />
                </Field>
                <Field orientation="horizontal">
                  <Switch id="auto-print" checked={draft.autoPrint} onCheckedChange={(autoPrint) => set({ autoPrint })} />
                  <FieldLabel htmlFor="auto-print">{t("Tự in hoá đơn sau mỗi đơn")}</FieldLabel>
                </Field>
                <Field orientation="horizontal">
                  <Switch id="drawer" checked={draft.openDrawerOnCash} onCheckedChange={(openDrawerOnCash) => set({ openDrawerOnCash })} />
                  <FieldLabel htmlFor="drawer">{t("Mở két khi thu tiền mặt")}</FieldLabel>
                </Field>
                <Field>
                  <FieldLabel htmlFor="drawer-pin">{t("Chân mở két")}</FieldLabel>
                  <SelectInput
                    id="drawer-pin"
                    className="w-full"
                    value={String(draft.drawerPin)}
                    onValueChange={(v) => set({ drawerPin: v === "5" ? 5 : 2 })}
                    options={[
                      { value: "2", label: t("Chân 2 (phổ biến)") },
                      { value: "5", label: t("Chân 5") },
                    ]}
                  />
                  <FieldDescription>{t("Đổi sang chân 5 nếu két không mở khi bấm \"Mở két\".")}</FieldDescription>
                </Field>
                <Button variant="outline" size="lg" onClick={() => void testPrint()} disabled={testing}>
                  <PrinterIcon data-icon="inline-start" />
                  {t("In thử")}
                </Button>
              </>
            )}
            {restaurant && <KitchenPrinters value={draft.kitchenPrinters} queues={queues.data ?? []} onChange={(kitchenPrinters) => set({ kitchenPrinters })} />}
            <FieldSeparator />
            <Field>
              <FieldLabel htmlFor="display">{t("Màn hình cho khách")}</FieldLabel>
              <SelectInput
                id="display"
                className="w-full"
                value={draft.customerDisplay ?? ""}
                onValueChange={(name) => set({ customerDisplay: name || null })}
                clearLabel={t("Tắt")}
                options={(monitors.data ?? []).filter((m) => !m.primary).map((m) => ({ value: m.name, label: `${m.name} (${m.width}×${m.height})` }))}
              />
              <FieldDescription>{monitors.data && monitors.data.length < 2 ? t("Máy chỉ có một màn hình: mã VietQR hiện trên màn hình chính.") : t("Cửa sổ toàn màn hình cho khách xem giỏ hàng, mã QR và tiền thối.")}</FieldDescription>
            </Field>
            <FieldSeparator />
            <Field>
              <FieldLabel htmlFor="scan-length">{t("Máy quét: số ký tự tối thiểu")}</FieldLabel>
              <NumberInput id="scan-length" decimals={0} grouping={false} value={draft.scanner.minLength} onValueChange={(v) => set({ scanner: { ...draft.scanner, minLength: Math.max(2, v ?? 6) } })} />
            </Field>
            <Field>
              <FieldLabel htmlFor="scan-gap">{t("Máy quét: khoảng cách tối đa giữa hai phím (ms)")}</FieldLabel>
              <NumberInput id="scan-gap" decimals={0} grouping={false} value={draft.scanner.maxIntervalMs} onValueChange={(v) => set({ scanner: { ...draft.scanner, maxIntervalMs: Math.max(5, v ?? 35) } })} />
              <FieldDescription>{t("Tăng lên nếu máy quét chậm bị nhận nhầm là gõ tay.")}</FieldDescription>
            </Field>
            <FieldSeparator />
            <Field>
              <FieldLabel htmlFor="lang">{t("Ngôn ngữ")}</FieldLabel>
              <SelectInput id="lang" className="w-full" value={language} onValueChange={(v) => setLanguage(v === "en" ? "en" : "vi")} options={POS_LANGUAGES.map((l) => ({ value: l.id, label: l.label }))} />
            </Field>
          </FieldGroup>
        </div>
        <DialogFooter>
          <Button variant="outline" size="lg" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button size="lg" onClick={() => void save()}>
            {t("Lưu")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/** Restaurant registers: the printer of each kitchen station on this computer ("Máy in hoá đơn" = the receipt printer). */
function KitchenPrinters({ value, queues, onChange }: { value: Record<string, PrinterSettings>; queues: string[]; onChange: (value: Record<string, PrinterSettings>) => void }) {
  const menu = useMenu()
  const stations = menu.data?.stations ?? []
  if (!stations.length) return null
  const setStation = (id: number, printer: PrinterSettings | null) => {
    const next = { ...value }
    if (printer) next[String(id)] = printer
    else delete next[String(id)]
    onChange(next)
  }
  return (
    <>
      <FieldSeparator />
      {stations.map((station) => {
        const current = value[String(station.id)] ?? null
        return (
          <Field key={station.id}>
            <FieldLabel htmlFor={`station-${station.id}`}>{t("Máy in bếp: {0}", [station.name])}</FieldLabel>
            <SelectInput
              id={`station-${station.id}`}
              className="w-full"
              value={current?.kind ?? "receipt"}
              onValueChange={(kind) => setStation(station.id, kind === "tcp" ? { kind: "tcp", address: current?.kind === "tcp" ? current.address : "" } : kind === "queue" ? { kind: "queue", name: queues[0] ?? "" } : null)}
              options={[
                { value: "receipt", label: t("Dùng máy in hoá đơn") },
                { value: "tcp", label: t("Máy in mạng LAN (cổng 9100)") },
                { value: "queue", label: t("Máy in của hệ điều hành (USB)") },
              ]}
            />
            {current?.kind === "tcp" && <Input aria-label={t("Địa chỉ máy in")} value={current.address} onChange={(e) => setStation(station.id, { kind: "tcp", address: e.target.value })} placeholder="192.168.1.51:9100" />}
            {current?.kind === "queue" && (
              <SelectInput className="w-full" value={current.name} onValueChange={(name) => setStation(station.id, { kind: "queue", name })} options={queues.map((name) => ({ value: name, label: name }))} placeholder={t("Chọn máy in")} />
            )}
          </Field>
        )
      })}
      <FieldDescription>{t("Phiếu bếp in ở máy in của từng bếp; bếp chưa chọn máy in thì in ở máy in hoá đơn.")}</FieldDescription>
    </>
  )
}
