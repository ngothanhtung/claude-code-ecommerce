import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { LanguagesIcon, PlusIcon, StarIcon, Trash2Icon } from "lucide-react"
import { useState, type FormEvent } from "react"
import { Link } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { ConfirmAction } from "@/components/confirm"
import { DataTable } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Combobox, ComboboxContent, ComboboxEmpty, ComboboxInput, ComboboxItem, ComboboxList } from "@/components/ui/combobox"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Switch } from "@/components/ui/switch"
import { dialogHeaderBar } from "@/lib/dialog"
import { locale, t } from "@/lib/i18n"

export type Language = {
  id: string
  name: string
  nativeName: string
  isEnabled: boolean
  isDefault: boolean
  isSource: boolean
  urlPrefix: string | null
  translatedStrings: number
  totalStrings: number
  translatedContent: number
}

type AvailableCulture = { id: string; name: string; englishName: string }

const cultureLabel = (c: AvailableCulture) => `${c.name} · ${c.englishName} (${c.id})`

function AddLanguageDialog({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const queryClient = useQueryClient()
  const available = useQuery({ queryKey: ["languages", "available"], queryFn: () => api<AvailableCulture[]>("/api/languages/available"), enabled: open })
  const [culture, setCulture] = useState<AvailableCulture | null>(null)
  const [name, setName] = useState("")
  const [error, setError] = useState<string>()

  const add = useMutation({
    mutationFn: () => api("/api/languages", { method: "POST", json: { id: culture?.id, name: name.trim() || culture?.name } }),
    onSuccess: () => {
      toast.success(t("Đã thêm {0}", [name.trim() || culture?.name]))
      queryClient.invalidateQueries({ queryKey: ["languages"] })
      queryClient.invalidateQueries({ queryKey: ["cultures"] })
      onOpenChange(false)
      setCulture(null)
      setName("")
    },
    onError: (e) => setError(e instanceof Error ? e.message : String(e)),
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (!culture) {
      setError(t("Chọn một ngôn ngữ."))
      return
    }
    setError(undefined)
    add.mutate()
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent>
        <form onSubmit={submit} noValidate className="grid gap-4">
          <DialogHeader className={dialogHeaderBar}>
            <DialogTitle>{t("Thêm ngôn ngữ")}</DialogTitle>
            <DialogDescription>{t("Ngôn ngữ mới được bật ngay, có địa chỉ riêng trên cửa hàng (ví dụ /en/) và xuất hiện ở nút chọn ngôn ngữ.")}</DialogDescription>
          </DialogHeader>
          <Field label={t("Ngôn ngữ")} htmlFor="language-culture" required error={error}>
            <Combobox
              items={available.data ?? []}
              value={culture}
              onValueChange={(next: AvailableCulture | null) => {
                setCulture(next)
                if (next) setName(next.name)
              }}
              itemToStringLabel={cultureLabel}
              isItemEqualToValue={(a: AvailableCulture, b: AvailableCulture) => a.id === b.id}
            >
              <ComboboxInput id="language-culture" placeholder={available.isLoading ? t("Đang tải…") : t("Gõ tên hoặc mã, ví dụ English, en-US…")} />
              <ComboboxContent>
                <ComboboxEmpty>{t("Không có ngôn ngữ phù hợp.")}</ComboboxEmpty>
                <ComboboxList>
                  {(item: AvailableCulture) => (
                    <ComboboxItem key={item.id} value={item}>
                      {cultureLabel(item)}
                    </ComboboxItem>
                  )}
                </ComboboxList>
              </ComboboxContent>
            </Combobox>
          </Field>
          <Field label={t("Tên hiển thị")} htmlFor="language-name" hint={t("Tên khách thấy ở nút chọn ngôn ngữ.")}>
            <Input id="language-name" value={name} onChange={(e) => setName(e.target.value)} />
          </Field>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
              {t("Huỷ")}
            </Button>
            <Button type="submit" disabled={add.isPending}>
              {add.isPending ? t("Đang thêm…") : t("Thêm ngôn ngữ")}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

export default function LanguagesPage() {
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["languages"], queryFn: () => api<Language[]>("/api/languages") })
  const [adding, setAdding] = useState(false)
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["languages"] })
    queryClient.invalidateQueries({ queryKey: ["cultures"] })
  }

  const toggle = useMutation({
    mutationFn: (l: Language) => api(`/api/languages/${l.id}`, { method: "PUT", json: { name: l.name, isEnabled: !l.isEnabled } }),
    onSuccess: (_, l) => {
      toast.success(l.isEnabled ? t("Đã tắt {0}", [l.name]) : t("Đã bật {0}", [l.name]))
      refresh()
    },
  })
  const makeDefault = useMutation({
    mutationFn: (l: Language) => api(`/api/languages/${l.id}/default`, { method: "POST" }),
    onSuccess: (_, l) => {
      toast.success(t("{0} là ngôn ngữ mặc định", [l.name]))
      refresh()
    },
  })
  const remove = useMutation({
    mutationFn: (l: Language) => api(`/api/languages/${l.id}`, { method: "DELETE" }),
    onSuccess: (_, l) => {
      toast.success(t("Đã xoá {0}", [l.name]))
      refresh()
    },
  })

  return (
    <>
      <PageHeader
        title={t("Ngôn ngữ")}
        description={t("Ngôn ngữ mặc định là ngôn ngữ của nội dung gốc (tên sản phẩm, trang…) và có địa chỉ không kèm mã. Mỗi ngôn ngữ khác có địa chỉ riêng như /en/. Thay đổi áp dụng ngay, không cần khởi động lại.")}
        actions={
          <Button onClick={() => setAdding(true)}>
            <PlusIcon aria-hidden /> {t("Thêm ngôn ngữ")}
          </Button>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Ngôn ngữ của cửa hàng")}
          rows={query.data}
          isLoading={query.isLoading}
          getRowKey={(l) => l.id}
          empty={<EmptyState title={t("Chưa có ngôn ngữ nào")} />}
          columns={[
            {
              key: "name",
              header: t("Ngôn ngữ"),
              sortValue: (l) => l.name,
              cell: (l) => (
                <div className="grid gap-0.5">
                  <span className="flex items-center gap-2 font-medium">
                    {l.name}
                    {l.isDefault ? <Badge>{t("Mặc định")}</Badge> : null}
                    {l.isSource ? <Badge variant="outline">{t("Ngôn ngữ gốc của mã nguồn")}</Badge> : null}
                  </span>
                  <span className="text-xs text-muted-foreground">
                    {l.nativeName} · {l.id}
                  </span>
                </div>
              ),
            },
            { key: "url", header: t("Địa chỉ"), className: "font-mono text-sm", cell: (l) => (l.isDefault ? "/" : (l.urlPrefix ?? "—")) },
            {
              key: "strings",
              header: t("Chuỗi giao diện"),
              sortValue: (l) => (l.totalStrings ? l.translatedStrings / l.totalStrings : 0),
              cell: (l) => (
                <Link className="tabular-nums hover:underline" to={`/localization?culture=${encodeURIComponent(l.id)}`}>
                  {l.translatedStrings.toLocaleString(locale)} / {l.totalStrings.toLocaleString(locale)}
                </Link>
              ),
            },
            {
              key: "content",
              header: t("Nội dung đã dịch"),
              className: "tabular-nums",
              sortValue: (l) => l.translatedContent,
              cell: (l) => (l.isDefault ? <span className="text-muted-foreground">{t("Nội dung gốc")}</span> : l.translatedContent.toLocaleString(locale)),
            },
            {
              key: "enabled",
              header: t("Bật"),
              sortValue: (l) => l.isEnabled,
              cell: (l) => (
                <Switch
                  aria-label={`${l.isEnabled ? t("Tắt") : t("Bật")} ${l.name}`}
                  checked={l.isEnabled}
                  disabled={l.isDefault || toggle.isPending}
                  onCheckedChange={() => toggle.mutate(l)}
                />
              ),
            },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-px whitespace-nowrap text-right",
              cell: (l) => (
                <div className="flex justify-end gap-1">
                  {!l.isDefault ? (
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="sm" disabled={!l.isEnabled}>
                          <StarIcon aria-hidden /> {t("Đặt mặc định")}
                        </Button>
                      }
                      title={t("Đặt {0} làm ngôn ngữ mặc định?", [l.name])}
                      description={t("Ngôn ngữ mặc định là ngôn ngữ của nội dung gốc trong cửa hàng (tên sản phẩm, danh mục, trang…) và có địa chỉ không kèm mã ngôn ngữ. Chỉ đổi khi nội dung gốc của bạn viết bằng ngôn ngữ này.")}
                      confirmLabel={t("Đặt mặc định")}
                      onConfirm={() => makeDefault.mutateAsync(l)}
                    />
                  ) : null}
                  <Button variant="ghost" size="icon-sm" render={<Link to={`/localization?culture=${encodeURIComponent(l.id)}`} />} aria-label={t("Dịch giao diện sang {0}", [l.name])}>
                    <LanguagesIcon />
                  </Button>
                  {!l.isDefault && !l.isSource ? (
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [l.name])}>
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá {0}?", [l.name])}
                      description={t("Mọi bản dịch giao diện ({0}) và bản dịch nội dung ({1}) của ngôn ngữ này cũng bị xoá. Nếu chỉ muốn tạm ẩn, hãy tắt ngôn ngữ.", [l.translatedStrings, l.translatedContent])}
                      confirmLabel={t("Xoá ngôn ngữ")}
                      onConfirm={() => remove.mutateAsync(l)}
                    />
                  ) : null}
                </div>
              ),
            },
          ]}
        />
      )}
      <AddLanguageDialog open={adding} onOpenChange={setAdding} />
    </>
  )
}
