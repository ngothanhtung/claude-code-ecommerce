import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { useEffect, useMemo, useState } from "react"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { ErrorState, Field, PageHeader, Section } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"

type Setting = { key: string; value: string }

// Labels for the settings this store uses. Unknown keys are still editable as plain text.
const KNOWN: Record<string, { label: string; hint?: string; type?: "bool" | "number" | "culture" }> = {
  "Global.CurrencyCulture": { label: "Định dạng tiền tệ", hint: "vi-VN hiển thị 35.000 ₫; en-US hiển thị $35.00.", type: "culture" },
  "Global.CurrencyDecimalPlace": { label: "Số chữ số thập phân của giá", type: "number" },
  "Global.DefaultCultureUI": { label: "Ngôn ngữ mặc định của cửa hàng", type: "culture" },
  "Global.DefaultCultureAdminUI": { label: "Ngôn ngữ mặc định của quản trị cũ", type: "culture" },
  "Global.AssetVersion": { label: "Phiên bản tài nguyên tĩnh", hint: "Tăng số này để trình duyệt tải lại CSS/JS." },
  "Global.AssetBundling": { label: "Gộp và nén CSS/JS", type: "bool" },
  "Catalog.ProductPageSize": { label: "Số sản phẩm mỗi trang danh mục", type: "number" },
  "Catalog.IsProductPriceIncludeTax": { label: "Giá sản phẩm đã gồm thuế", type: "bool" },
  "Catalog.IsCommentsRequireApproval": { label: "Bình luận cần duyệt trước khi hiện", type: "bool" },
  "Catalog.MinimumProductQuantityForHighlighting": { label: "Ngưỡng cảnh báo sắp hết hàng", type: "number" },
}

const GROUP_LABEL: Record<string, string> = { Global: "Chung", Catalog: "Sản phẩm", Tax: "Thuế", ShippingTableRate: "Vận chuyển", News: "Tin tức", Localization: "Ngôn ngữ" }

export default function SettingsPage() {
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["settings"], queryFn: () => api<Setting[]>("/api/appsettings") })
  const [values, setValues] = useState<Record<string, string>>({})

  useEffect(() => {
    if (query.data) setValues(Object.fromEntries(query.data.map((s) => [s.key, s.value])))
  }, [query.data])

  const groups = useMemo(() => {
    const map = new Map<string, Setting[]>()
    for (const s of query.data ?? []) {
      const group = s.key.split(".")[0]
      map.set(group, [...(map.get(group) ?? []), s])
    }
    return [...map.entries()]
  }, [query.data])

  const dirty = query.data?.filter((s) => values[s.key] !== s.value) ?? []

  const save = useMutation({
    mutationFn: () => api("/api/appsettings", { method: "PUT", json: Object.entries(values).map(([key, value]) => ({ key, value })) }),
    onSuccess: () => {
      toast.success("Đã lưu cài đặt")
      queryClient.invalidateQueries({ queryKey: ["settings"] })
      queryClient.invalidateQueries({ queryKey: ["session"] })
    },
  })

  if (query.error) return <ErrorState error={query.error} />

  return (
    <>
      <PageHeader
        title="Cài đặt"
        description="Thay đổi có hiệu lực ngay sau khi lưu."
        actions={
          <Button disabled={!dirty.length || save.isPending} onClick={() => save.mutate()}>
            {save.isPending ? "Đang lưu…" : dirty.length ? `Lưu ${dirty.length} thay đổi` : "Lưu cài đặt"}
          </Button>
        }
      />
      {!query.data ? (
        <Skeleton className="h-64 w-full" />
      ) : (
        <div className="grid gap-6 lg:grid-cols-2 2xl:grid-cols-3">
          {groups.map(([group, settings]) => (
            <Section key={group} title={GROUP_LABEL[group] ?? group}>
              {settings.map((s) => {
                const meta = KNOWN[s.key]
                const id = `setting-${s.key}`
                const value = values[s.key] ?? ""
                const onChange = (next: string) => setValues((v) => ({ ...v, [s.key]: next }))
                return (
                  <Field key={s.key} label={meta?.label ?? s.key} htmlFor={id} hint={meta?.hint ?? (meta ? s.key : undefined)}>
                    {meta?.type === "bool" ? (
                      <NativeSelect className="w-full" id={id} value={value.toLowerCase()} onChange={(e) => onChange(e.target.value)}>
                        <NativeSelectOption value="true">Bật</NativeSelectOption>
                        <NativeSelectOption value="false">Tắt</NativeSelectOption>
                      </NativeSelect>
                    ) : meta?.type === "culture" ? (
                      <NativeSelect className="w-full" id={id} value={value} onChange={(e) => onChange(e.target.value)}>
                        {[...new Set(["vi-VN", "en-US", value])].filter(Boolean).map((c) => (
                          <NativeSelectOption key={c} value={c}>
                            {c === "vi-VN" ? "Tiếng Việt (vi-VN)" : c === "en-US" ? "English (en-US)" : c}
                          </NativeSelectOption>
                        ))}
                      </NativeSelect>
                    ) : (
                      <Input id={id} type={meta?.type === "number" ? "number" : "text"} value={value} onChange={(e) => onChange(e.target.value)} />
                    )}
                  </Field>
                )
              })}
            </Section>
          ))}
        </div>
      )}
    </>
  )
}
