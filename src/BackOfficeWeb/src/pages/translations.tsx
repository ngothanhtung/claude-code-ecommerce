import { useMutation, useQuery } from "@tanstack/react-query"
import { ArrowLeftIcon, LanguagesIcon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput } from "@/components/common"
import { RichTextEditor } from "@/components/rich-text-editor"
import { SafeHtml } from "@/components/safe-html"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Label } from "@/components/ui/label"
import { Textarea } from "@/components/ui/textarea"
import { t } from "@/lib/i18n"

type Culture = { id: string; name: string }
type FieldSpec = { name: string; label: string; rich?: boolean }

const TYPES: Record<string, { title: string; api: string; source: (id: string) => string; back: (id: string) => string; fields: FieldSpec[] }> = {
  product: {
    title: t("Bản dịch sản phẩm"),
    api: "/api/product-translations",
    source: (id) => `/api/products/${id}`,
    back: (id) => `/products/${id}`,
    fields: [
      { name: "name", label: t("Tên sản phẩm") },
      { name: "shortDescription", label: t("Mô tả ngắn"), rich: true },
      { name: "description", label: t("Mô tả chi tiết"), rich: true },
      { name: "specification", label: t("Thông số"), rich: true },
    ],
  },
  category: {
    title: t("Bản dịch danh mục"),
    api: "/api/category-translations",
    source: (id) => `/api/categories/${id}`,
    back: (id) => `/categories/${id}`,
    fields: [
      { name: "name", label: t("Tên danh mục") },
      { name: "description", label: t("Mô tả"), rich: true },
    ],
  },
  page: {
    title: t("Bản dịch trang nội dung"),
    api: "/api/page-translations",
    source: (id) => `/api/pages/${id}`,
    back: (id) => `/pages/${id}`,
    fields: [
      { name: "name", label: t("Tiêu đề") },
      { name: "body", label: t("Nội dung"), rich: true },
    ],
  },
  "contact-area": {
    title: t("Bản dịch chủ đề liên hệ"),
    api: "/api/contact-area-translations",
    source: (id) => `/api/contact-area/${id}`,
    back: () => "/contact-areas",
    fields: [{ name: "name", label: t("Tên chủ đề") }],
  },
}

/** Types served by the shared /api/content-translations endpoint (it returns the originals too). */
const GENERIC: Record<string, { title: string; back: (id: string) => string; labels: Record<string, string> }> = {
  "news-item": { title: t("Bản dịch tin tức"), back: (id) => `/news/${id}`, labels: { Name: t("Tiêu đề"), ShortContent: t("Tóm tắt"), FullContent: t("Nội dung") } },
  "page-category": { title: t("Bản dịch chuyên mục trang"), back: () => "/page-categories", labels: { Name: t("Tên chuyên mục"), Description: t("Mô tả") } },
  "return-request-reason": { title: t("Bản dịch lý do trả hàng"), back: () => "/return-request-reasons", labels: { Name: t("Lý do") } },
  "return-request-action": { title: t("Bản dịch hướng xử lý trả hàng"), back: () => "/return-request-actions", labels: { Name: t("Hướng xử lý") } },
  "news-category": { title: t("Bản dịch chuyên mục tin"), back: () => "/news-categories", labels: { Name: t("Tên chuyên mục") } },
  brand: { title: t("Bản dịch nhà vườn / thương hiệu"), back: () => "/brands", labels: { Name: t("Tên") } },
  "menu-item": { title: t("Bản dịch mục menu"), back: () => "/menus", labels: { Name: t("Tên hiển thị") } },
  widget: { title: t("Bản dịch khối trang chủ"), back: () => "/widgets", labels: { Name: t("Tiêu đề khối"), HtmlData: t("Nội dung HTML") } },
  "product-attribute": { title: t("Bản dịch thuộc tính"), back: () => "/product-attributes", labels: { Name: t("Tên thuộc tính") } },
  "product-option": { title: t("Bản dịch tuỳ chọn"), back: () => "/product-options", labels: { Name: t("Tên tuỳ chọn") } },
}

type GenericField = { name: string; html: boolean; source: string | null; value: string | null }

/** Language picker shared by both translation forms. */
function CulturePicker({ cultures, culture, onChange }: { cultures: Culture[]; culture: string; onChange: (culture: string) => void }) {
  return (
    <div className="flex flex-wrap items-center gap-3">
      <LanguagesIcon className="size-4 text-muted-foreground" aria-hidden />
      <Label htmlFor="culture">{t("Ngôn ngữ")}</Label>
      <SelectInput id="culture" className="w-56" value={culture} onValueChange={onChange} options={cultures.map((c) => ({ value: c.id, label: `${c.name} (${c.id})` }))} />
    </div>
  )
}

function GenericTranslation({ type, id }: { type: string; id: string }) {
  const spec = GENERIC[type]
  const [params] = useSearchParams()
  const back = params.get("back") ?? spec.back(id)
  const cultures = useQuery({ queryKey: ["cultures"], queryFn: () => api<Culture[]>("/api/localization/get-cultures") })
  const [culture, setCulture] = useState("")
  const [values, setValues] = useState<Record<string, string>>({})
  const current = culture || cultures.data?.[0]?.id || ""

  const translation = useQuery({
    queryKey: ["content-translation", type, id, current],
    queryFn: () => api<{ fields: GenericField[] }>(`/api/content-translations/${type}/${id}?culture=${encodeURIComponent(current)}`),
    enabled: !!current,
  })
  const [loadedFor, setLoadedFor] = useState<unknown>(null)
  if (translation.data && loadedFor !== translation.data) {
    setLoadedFor(translation.data)
    setValues(Object.fromEntries(translation.data.fields.map((f) => [f.name, f.value ?? ""])))
  }
  // HTML fields only matter when the original has some (e.g. the HTML widget).
  const fields = (translation.data?.fields ?? []).filter((f) => !f.html || f.source)
  const sourceName = translation.data?.fields.find((f) => f.name === "Name")?.source ?? ""

  const save = useMutation({
    mutationFn: () => api(`/api/content-translations/${type}/${id}?culture=${encodeURIComponent(current)}`, { method: "PUT", json: values }),
    onSuccess: () => toast.success(t("Đã lưu bản dịch")),
  })

  return (
    <>
      <PageHeader
        title={spec.title}
        description={sourceName ? t("Bản gốc: {0}", [sourceName]) : undefined}
        actions={
          <>
            <Button variant="outline" render={<Link to={back} />}>
              <ArrowLeftIcon aria-hidden /> {t("Quay lại")}
            </Button>
            <Button disabled={!current || save.isPending || !translation.data} onClick={() => save.mutate()}>
              {save.isPending ? t("Đang lưu…") : t("Lưu bản dịch")}
            </Button>
          </>
        }
      />
      {cultures.isLoading ? (
        <Skeleton className="h-48 w-full" />
      ) : !cultures.data?.length ? (
        <EmptyState
          className="border border-dashed"
          title={t("Chưa có ngôn ngữ nào để dịch")}
          description={t("Cửa hàng mới chỉ có ngôn ngữ mặc định. Thêm ngôn ngữ ở trang Ngôn ngữ (ví dụ English) rồi quay lại đây để dịch.")}
          action={<Button variant="outline" render={<Link to="/languages" />}>{t("Mở trang Ngôn ngữ")}</Button>}
        />
      ) : (
        <div className="grid gap-6">
          <CulturePicker cultures={cultures.data} culture={current} onChange={setCulture} />
          {translation.error ? <ErrorState error={translation.error} /> : null}
          {!translation.data ? (
            <Skeleton className="h-64 w-full" />
          ) : (
            fields.map((f) => (
              <Section key={f.name} title={spec.labels[f.name] ?? f.name}>
                <div className="grid gap-4 xl:grid-cols-2">
                  <Field label={t("Bản gốc")}>
                    {f.html ? (
                      <SafeHtml html={f.source ?? ""} className="max-h-80 overflow-y-auto rounded-lg border bg-muted/30 px-4 py-3 text-sm" />
                    ) : (
                      <p className="rounded-lg border bg-muted/30 px-3 py-1.5 text-sm whitespace-pre-line">{f.source || "—"}</p>
                    )}
                  </Field>
                  <Field label={t("Bản dịch ({0})", [current])} htmlFor={`tr-${f.name}`} hint={t("Để trống để dùng bản gốc.")}>
                    {f.html ? (
                      <RichTextEditor id={`tr-${f.name}`} value={values[f.name] ?? ""} onChange={(v) => setValues((all) => ({ ...all, [f.name]: v }))} />
                    ) : (f.source ?? "").length > 120 ? (
                      <Textarea id={`tr-${f.name}`} value={values[f.name] ?? ""} onChange={(e) => setValues((all) => ({ ...all, [f.name]: e.target.value }))} />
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

export default function TranslationPage() {
  const { type = "", id = "" } = useParams()
  if (GENERIC[type]) return <GenericTranslation key={`${type}-${id}`} type={type} id={id} />
  return <EntityTranslation type={type} id={id} />
}

function EntityTranslation({ type, id }: { type: string; id: string }) {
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
    onSuccess: () => toast.success(t("Đã lưu bản dịch")),
  })

  if (!spec) return <ErrorState error={new Error(t("Loại nội dung không hỗ trợ dịch."))} />
  const sourceName = String((source.data?.product as Record<string, unknown> | undefined)?.name ?? source.data?.name ?? "")
  const sourceValue = (name: string) => String((source.data?.product as Record<string, unknown> | undefined)?.[name] ?? source.data?.[name] ?? "")

  return (
    <>
      <PageHeader
        title={spec.title}
        description={sourceName ? t("Bản gốc: {0}", [sourceName]) : undefined}
        actions={
          <>
            <Button variant="outline" render={<Link to={spec.back(id)} />}>
              <ArrowLeftIcon aria-hidden /> {t("Quay lại")}
            </Button>
            <Button disabled={!culture || save.isPending || !translation.data} onClick={() => save.mutate()}>
              {save.isPending ? t("Đang lưu…") : t("Lưu bản dịch")}
            </Button>
          </>
        }
      />
      {cultures.isLoading ? (
        <Skeleton className="h-48 w-full" />
      ) : !cultures.data?.length ? (
        <EmptyState
          className="border border-dashed"
            title={t("Chưa có ngôn ngữ nào để dịch")}
          description={t("Cửa hàng mới chỉ có ngôn ngữ mặc định. Thêm ngôn ngữ ở trang Ngôn ngữ (ví dụ English) rồi quay lại đây để dịch.")}
          action={<Button variant="outline" render={<Link to="/languages" />}>{t("Mở trang Ngôn ngữ")}</Button>}
        />
      ) : (
        <div className="grid gap-6">
          <div className="flex flex-wrap items-center gap-3">
            <LanguagesIcon className="size-4 text-muted-foreground" aria-hidden />
            <Label htmlFor="culture">{t("Ngôn ngữ")}</Label>
            <SelectInput id="culture" className="w-56" value={culture} onValueChange={setCulture} options={cultures.data.map((c) => ({ value: c.id, label: `${c.name} (${c.id})` }))} />
          </div>
          {translation.error ? <ErrorState error={translation.error} /> : null}
          {!translation.data ? (
            <Skeleton className="h-64 w-full" />
          ) : (
            spec.fields.map((f) => (
              <Section key={f.name} title={f.label}>
                <div className="grid gap-4 xl:grid-cols-2">
                  <Field label={t("Bản gốc ({0})", [translation.data.defaultCultureName ?? "mặc định"])}>
                    {f.rich ? (
                      <SafeHtml html={sourceValue(f.name)} className="max-h-80 overflow-y-auto rounded-lg border bg-muted/30 px-4 py-3 text-sm" />
                    ) : (
                      <p className="rounded-lg border bg-muted/30 px-3 py-1.5 text-sm">{sourceValue(f.name) || "—"}</p>
                    )}
                  </Field>
                  <Field label={t("Bản dịch ({0})", [culture])} htmlFor={`tr-${f.name}`}>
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
