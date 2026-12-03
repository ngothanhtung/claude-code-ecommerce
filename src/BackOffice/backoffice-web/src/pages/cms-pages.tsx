import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { FlagDot } from "@/components/status"
import { ExternalLinkIcon, LanguagesIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useParams } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { formatDate, slugify } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Textarea } from "@/components/ui/textarea"
import { RichTextEditor } from "@/components/rich-text-editor"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { t } from "@/lib/i18n"

type PageRow = { id: number; name: string; slug: string; createdOn: string; isPublished: boolean }
type PageForm = { id: number; name: string; slug: string; metaTitle: string | null; metaKeywords: string | null; metaDescription: string | null; body: string; isPublished: boolean }

export function PageListPage() {
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["pages"], queryFn: () => api<PageRow[]>("/api/pages") })
  const remove = useMutation({
    mutationFn: (p: PageRow) => api(`/api/pages/${p.id}`, { method: "DELETE" }),
    onSuccess: (_, p) => {
      toast.success(t("Đã xoá trang “{0}”", [p.name]))
      queryClient.invalidateQueries({ queryKey: ["pages"] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Trang nội dung")}
        description={t("Các trang như Hỗ trợ, Giới thiệu, Điều khoản. Gắn vào menu chân trang trong quản trị cũ, mục Menu.")}
        actions={
          <Button render={<Link to="/pages/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm trang")}
          </Button>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách trang nội dung")}
          rows={query.data}
          isLoading={query.isLoading}
          getRowKey={(p) => p.id}
          rowHref={(p) => `/pages/${p.id}`}
          empty={<EmptyState title={t("Chưa có trang nào")} action={<Button render={<Link to="/pages/new" />}>{t("Thêm trang")}</Button>} />}
          columns={[
            { key: "name", sortValue: (p) => p.name, header: t("Tiêu đề"), cell: (p) => <Link to={`/pages/${p.id}`} className="font-medium hover:text-primary hover:underline">{p.name}</Link> },
            {
              key: "slug", sortValue: (p) => p.slug,
              header: t("Đường dẫn"),
              cell: (p) => (
                <a href={`/${p.slug}`} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 text-muted-foreground hover:text-primary">
                  /{p.slug} <ExternalLinkIcon className="size-3" aria-hidden />
                </a>
              ),
            },
            { key: "status", sortValue: (p) => p.isPublished, header: t("Trạng thái"), cell: (p) => <FlagDot on={p.isPublished} onLabel={t("Đã đăng")} offLabel={t("Bản nháp")} /> },
            { key: "created", sortValue: (p) => p.createdOn, header: t("Ngày tạo"), className: "text-muted-foreground", cell: (p) => formatDate(p.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (p) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [p.name])} render={<Link to={`/pages/${p.id}`} />}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [p.name])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá trang “{0}”?", [p.name])}
                    description={t("Liên kết tới trang này trên cửa hàng sẽ không còn hoạt động.")}
                    confirmLabel={t("Xoá trang")}
                    onConfirm={() => remove.mutateAsync(p)}
                  />
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

const EMPTY: PageForm = { id: 0, name: "", slug: "", metaTitle: null, metaKeywords: null, metaDescription: null, body: "", isPublished: true }

export function PageFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["page", id], queryFn: () => api<PageForm>(`/api/pages/${id}`), enabled: !isNew })
  const [form, setForm] = useState<PageForm>(EMPTY)
  const [slugTouched, setSlugTouched] = useState(!isNew)
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY, ...detail.data, body: detail.data.body ?? "" })
  }, [detail.data])

  const set = <K extends keyof PageForm>(key: K, value: PageForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => (isNew ? api("/api/pages", { method: "POST", json: form }) : api(`/api/pages/${form.id}`, { method: "PUT", json: form })),
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm trang “{0}”", [form.name]) : t("Đã lưu trang “{0}”", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["pages"] })
      queryClient.invalidateQueries({ queryKey: ["page", id] })
      close()
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tiêu đề trang.")
    if (!form.slug.trim()) next.slug = t("Nhập đường dẫn (slug).")
    if (!form.body.trim()) next.body = t("Nhập nội dung trang.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa trang")} error={detail.error} />

  return (
    <DialogForm
      title={isNew ? t("Thêm trang") : form.name}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Thêm trang") : t("Lưu thay đổi")}
      extra={
          <>
            {!isNew ? (
              <Button variant="outline" render={<Link to={`/translations/page/${form.id}`} />}>
                <LanguagesIcon aria-hidden /> {t("Bản dịch")}
              </Button>
            ) : null}
          </>
        }
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <Section title={t("Nội dung")}>
          <Field label={t("Tiêu đề")} htmlFor="name" required error={errors.name}>
            <Input
              id="name"
              value={form.name}
              aria-invalid={!!errors.name}
              onChange={(e) => {
                const name = e.target.value
                setForm((f) => ({ ...f, name, slug: slugTouched ? f.slug : slugify(name) }))
              }}
            />
          </Field>
          <Field label={t("Đường dẫn (slug)")} htmlFor="slug" required error={errors.slug} hint={`/${form.slug || "…"}`}>
            <Input
              id="slug"
              value={form.slug}
              aria-invalid={!!errors.slug}
              onChange={(e) => {
                setSlugTouched(true)
                set("slug", e.target.value)
              }}
            />
          </Field>
          <Field label={t("Nội dung trang")} htmlFor="body" required error={errors.body}>
            <RichTextEditor id="body" minHeight="22rem" value={form.body} aria-invalid={!!errors.body} onChange={(v) => set("body", v)} />
          </Field>
        </Section>
        <div className="grid content-start gap-6">
          <Section title={t("Xuất bản")}>
            <SwitchField id="published" label={t("Đăng trên cửa hàng")} checked={form.isPublished} onCheckedChange={(v) => set("isPublished", v)} />
          </Section>
          <Section title={t("Tối ưu tìm kiếm (SEO)")}>
            <Field label={t("Tiêu đề trang")} htmlFor="metaTitle">
              <Input id="metaTitle" value={form.metaTitle ?? ""} onChange={(e) => set("metaTitle", e.target.value || null)} />
            </Field>
            <Field label={t("Mô tả")} htmlFor="metaDescription">
              <Textarea id="metaDescription" rows={3} value={form.metaDescription ?? ""} onChange={(e) => set("metaDescription", e.target.value || null)} />
            </Field>
          </Section>
        </div>
      </div>
    </DialogForm>
  )
}
