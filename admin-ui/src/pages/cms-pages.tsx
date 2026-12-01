import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, ExternalLinkIcon, LanguagesIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { formatDate, slugify } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Textarea } from "@/components/ui/textarea"
import { RichTextEditor } from "@/components/rich-text-editor"

type PageRow = { id: number; name: string; slug: string; createdOn: string; isPublished: boolean }
type PageForm = { id: number; name: string; slug: string; metaTitle: string | null; metaKeywords: string | null; metaDescription: string | null; body: string; isPublished: boolean }

export function PageListPage() {
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["pages"], queryFn: () => api<PageRow[]>("/api/pages") })
  const remove = useMutation({
    mutationFn: (p: PageRow) => api(`/api/pages/${p.id}`, { method: "DELETE" }),
    onSuccess: (_, p) => {
      toast.success(`Đã xoá trang “${p.name}”`)
      queryClient.invalidateQueries({ queryKey: ["pages"] })
    },
  })

  return (
    <>
      <PageHeader
        title="Trang nội dung"
        description="Các trang như Hỗ trợ, Giới thiệu, Điều khoản. Gắn vào menu chân trang trong quản trị cũ, mục Menu."
        actions={
          <Button render={<Link to="/pages/new" />}>
            <PlusIcon aria-hidden /> Thêm trang
          </Button>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Danh sách trang nội dung"
          rows={query.data}
          isLoading={query.isLoading}
          getRowKey={(p) => p.id}
          empty={<EmptyState title="Chưa có trang nào" action={<Button render={<Link to="/pages/new" />}>Thêm trang</Button>} />}
          columns={[
            { key: "name", header: "Tiêu đề", cell: (p) => <Link to={`/pages/${p.id}`} className="font-medium hover:text-primary hover:underline">{p.name}</Link> },
            {
              key: "slug",
              header: "Đường dẫn",
              cell: (p) => (
                <a href={`/${p.slug}`} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 text-muted-foreground hover:text-primary">
                  /{p.slug} <ExternalLinkIcon className="size-3" aria-hidden />
                </a>
              ),
            },
            { key: "status", header: "Trạng thái", cell: (p) => (p.isPublished ? <Badge>Đã đăng</Badge> : <Badge variant="outline">Bản nháp</Badge>) },
            { key: "created", header: "Ngày tạo", className: "text-muted-foreground", cell: (p) => formatDate(p.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">Thao tác</span>,
              className: "w-24 text-right",
              cell: (p) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={`Sửa ${p.name}`} render={<Link to={`/pages/${p.id}`} />}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={`Xoá ${p.name}`} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={`Xoá trang “${p.name}”?`}
                    description="Liên kết tới trang này trên cửa hàng sẽ không còn hoạt động."
                    confirmLabel="Xoá trang"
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
  const navigate = useNavigate()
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
      toast.success(isNew ? `Đã thêm trang “${form.name}”` : `Đã lưu trang “${form.name}”`)
      queryClient.invalidateQueries({ queryKey: ["pages"] })
      queryClient.invalidateQueries({ queryKey: ["page", id] })
      navigate("/pages")
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = "Nhập tiêu đề trang."
    if (!form.slug.trim()) next.slug = "Nhập đường dẫn (slug)."
    if (!form.body.trim()) next.body = "Nhập nội dung trang."
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }

  if (!isNew && detail.error) return <ErrorState error={detail.error} />
  if (!isNew && !detail.data) return <Skeleton className="h-64 w-full" />

  return (
    <form onSubmit={submit} noValidate>
      <PageHeader
        title={isNew ? "Thêm trang" : form.name}
        actions={
          <>
            <Button variant="outline" render={<Link to="/pages" />}>
              <ArrowLeftIcon aria-hidden /> Quay lại
            </Button>
            {!isNew ? (
              <Button variant="outline" render={<Link to={`/translations/page/${form.id}`} />}>
                <LanguagesIcon aria-hidden /> Bản dịch
              </Button>
            ) : null}
            <Button type="submit" disabled={save.isPending}>
              {save.isPending ? "Đang lưu…" : isNew ? "Thêm trang" : "Lưu thay đổi"}
            </Button>
          </>
        }
      />
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <Section title="Nội dung">
          <Field label="Tiêu đề" htmlFor="name" required error={errors.name}>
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
          <Field label="Đường dẫn (slug)" htmlFor="slug" required error={errors.slug} hint={`/${form.slug || "…"}`}>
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
          <Field label="Nội dung trang" htmlFor="body" required error={errors.body}>
            <RichTextEditor id="body" minHeight="22rem" value={form.body} aria-invalid={!!errors.body} onChange={(v) => set("body", v)} />
          </Field>
        </Section>
        <div className="grid content-start gap-6">
          <Section title="Xuất bản">
            <SwitchField id="published" label="Đăng trên cửa hàng" checked={form.isPublished} onCheckedChange={(v) => set("isPublished", v)} />
          </Section>
          <Section title="Tối ưu tìm kiếm (SEO)">
            <Field label="Tiêu đề trang" htmlFor="metaTitle">
              <Input id="metaTitle" value={form.metaTitle ?? ""} onChange={(e) => set("metaTitle", e.target.value || null)} />
            </Field>
            <Field label="Mô tả" htmlFor="metaDescription">
              <Textarea id="metaDescription" rows={3} value={form.metaDescription ?? ""} onChange={(e) => set("metaDescription", e.target.value || null)} />
            </Field>
          </Section>
        </div>
      </div>
    </form>
  )
}
