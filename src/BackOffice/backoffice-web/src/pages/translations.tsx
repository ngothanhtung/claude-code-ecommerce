import { useMutation, useQuery } from "@tanstack/react-query"
import { ArrowLeftIcon, LanguagesIcon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useParams } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { EmptyState, ErrorState, Field, PageHeader, Section } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { RichTextEditor } from "@/components/rich-text-editor"
import { SafeHtml } from "@/components/safe-html"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"

type Culture = { id: string; name: string }
type FieldSpec = { name: string; label: string; rich?: boolean }

const TYPES: Record<string, { title: string; api: string; source: (id: string) => string; back: (id: string) => string; fields: FieldSpec[] }> = {
  product: {
    title: "Bản dịch sản phẩm",
    api: "/api/product-translations",
    source: (id) => `/api/products/${id}`,
    back: (id) => `/products/${id}`,
    fields: [
      { name: "name", label: "Tên sản phẩm" },
      { name: "shortDescription", label: "Mô tả ngắn", rich: true },
      { name: "description", label: "Mô tả chi tiết", rich: true },
      { name: "specification", label: "Thông số", rich: true },
    ],
  },
  category: {
    title: "Bản dịch danh mục",
    api: "/api/category-translations",
    source: (id) => `/api/categories/${id}`,
    back: (id) => `/categories/${id}`,
    fields: [
      { name: "name", label: "Tên danh mục" },
      { name: "description", label: "Mô tả", rich: true },
    ],
  },
  page: {
    title: "Bản dịch trang nội dung",
    api: "/api/page-translations",
    source: (id) => `/api/pages/${id}`,
    back: (id) => `/pages/${id}`,
    fields: [
      { name: "name", label: "Tiêu đề" },
      { name: "body", label: "Nội dung", rich: true },
    ],
  },
  "contact-area": {
    title: "Bản dịch chủ đề liên hệ",
    api: "/api/contact-area-translations",
    source: (id) => `/api/contact-area/${id}`,
    back: () => "/contact-areas",
    fields: [{ name: "name", label: "Tên chủ đề" }],
  },
}

export default function TranslationPage() {
  const { type = "", id = "" } = useParams()
  const spec = TYPES[type]
  const cultures = useQuery({ queryKey: ["cultures"], queryFn: () => api<Culture[]>("/api/localization/get-cultures") })
  const source = useQuery({ queryKey: ["translation-source", type, id], queryFn: () => api<Record<string, unknown>>(spec.source(id)), enabled: !!spec })
  const [culture, setCulture] = useState("")
  const [values, setValues] = useState<Record<string, string>>({})

  useEffect(() => {
    if (!culture && cultures.data?.length) setCulture(cultures.data[0].id)
  }, [cultures.data, culture])

  const translation = useQuery({
    queryKey: ["translation", type, id, culture],
    queryFn: () => api<Record<string, string | null>>(`${spec.api}/${id}?culture=${encodeURIComponent(culture)}`),
    enabled: !!spec && !!culture,
  })

  useEffect(() => {
    if (translation.data) setValues(Object.fromEntries(spec.fields.map((f) => [f.name, translation.data[f.name] ?? ""])))
  }, [translation.data, spec])

  const save = useMutation({
    mutationFn: () => api(`${spec.api}/${id}?culture=${encodeURIComponent(culture)}`, { method: "PUT", json: values }),
    onSuccess: () => toast.success("Đã lưu bản dịch"),
  })

  if (!spec) return <ErrorState error={new Error("Loại nội dung không hỗ trợ dịch.")} />
  const sourceName = String((source.data?.product as Record<string, unknown> | undefined)?.name ?? source.data?.name ?? "")
  const sourceValue = (name: string) => String((source.data?.product as Record<string, unknown> | undefined)?.[name] ?? source.data?.[name] ?? "")

  return (
    <>
      <PageHeader
        title={spec.title}
        description={sourceName ? `Bản gốc: ${sourceName}` : undefined}
        actions={
          <>
            <Button variant="outline" render={<Link to={spec.back(id)} />}>
              <ArrowLeftIcon aria-hidden /> Quay lại
            </Button>
            <Button disabled={!culture || save.isPending || !translation.data} onClick={() => save.mutate()}>
              {save.isPending ? "Đang lưu…" : "Lưu bản dịch"}
            </Button>
          </>
        }
      />
      {cultures.isLoading ? (
        <Skeleton className="h-48 w-full" />
      ) : !cultures.data?.length ? (
        <div className="rounded-xl border bg-card">
          <EmptyState
            title="Chưa có ngôn ngữ nào để dịch"
            description="Cửa hàng mới chỉ có ngôn ngữ mặc định. Thêm ngôn ngữ (ví dụ vi-VN) vào bảng Localization_Culture rồi khởi động lại ứng dụng để bật bản dịch."
          />
        </div>
      ) : (
        <div className="grid gap-6">
          <div className="flex flex-wrap items-center gap-3">
            <LanguagesIcon className="size-4 text-muted-foreground" aria-hidden />
            <label htmlFor="culture" className="text-sm font-medium">
              Ngôn ngữ
            </label>
            <NativeSelect id="culture" className="w-56" value={culture} onChange={(e) => setCulture(e.target.value)}>
              {cultures.data.map((c) => (
                <NativeSelectOption key={c.id} value={c.id}>
                  {c.name} ({c.id})
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </div>
          {translation.error ? <ErrorState error={translation.error} /> : null}
          {!translation.data ? (
            <Skeleton className="h-64 w-full" />
          ) : (
            spec.fields.map((f) => (
              <Section key={f.name} title={f.label}>
                <div className="grid gap-4 xl:grid-cols-2">
                  <Field label={`Bản gốc (${translation.data.defaultCultureName ?? "mặc định"})`}>
                    {f.rich ? (
                      <SafeHtml html={sourceValue(f.name)} className="max-h-80 overflow-y-auto rounded-lg border bg-muted/30 px-4 py-3 text-sm" />
                    ) : (
                      <p className="rounded-lg border bg-muted/30 px-3 py-1.5 text-sm">{sourceValue(f.name) || "—"}</p>
                    )}
                  </Field>
                  <Field label={`Bản dịch (${culture})`} htmlFor={`tr-${f.name}`}>
                    {f.rich ? (
                      <RichTextEditor id={`tr-${f.name}`} value={values[f.name] ?? ""} onChange={(v) => setValues((all) => ({ ...all, [f.name]: v }))} />
                    ) : (
                      <Input id={`tr-${f.name}`} value={values[f.name] ?? ""} onChange={(e) => setValues((all) => ({ ...all, [f.name]: e.target.value }))} />
                    )}
                  </Field>
                </div>
              </Section>
            ))
          )}
        </div>
      )}
    </>
  )
}
