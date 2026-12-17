import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { FlagDot } from "@/components/status"
import { ImagePlusIcon, LanguagesIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useEffect, useMemo, useState, type FormEvent } from "react"
import { Link, useParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid, toFormData } from "@/lib/api"
import { slugify } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, type SortValue } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Textarea } from "@/components/ui/textarea"
import { RichTextEditor } from "@/components/rich-text-editor"
import { Checkbox } from "@/components/ui/checkbox"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { NumberInput } from "@/components/number-input"
import { Can } from "@/lib/session"

type CategoryRow = { id: number; name: string; displayOrder: number; includeInMenu: boolean; isPublished: boolean; parentId: number | null }
type CategoryForm = {
  id: number
  name: string
  slug: string
  description: string | null
  metaTitle: string | null
  metaKeywords: string | null
  metaDescription: string | null
  displayOrder: number
  parentId: number | null
  includeInMenu: boolean
  isPublished: boolean
  thumbnailImageUrl: string | null
}

/** The categories API returns child names as "Parent >> Child"; the tree already shows nesting. */
export function shortName(name: string) {
  return name.split(" >> ").at(-1) ?? name
}

export function treeRows(rows: CategoryRow[]) {
  const byParent = new Map<number | null, CategoryRow[]>()
  rows.forEach((r) => byParent.set(r.parentId ?? null, [...(byParent.get(r.parentId ?? null) ?? []), r]))
  const out: (CategoryRow & { depth: number })[] = []
  const walk = (parent: number | null, depth: number) =>
    (byParent.get(parent) ?? [])
      // Storefront menu shows higher DisplayOrder first (CategoryMenuViewComponent).
      .sort((a, b) => b.displayOrder - a.displayOrder || a.name.localeCompare(b.name))
      .forEach((r) => {
        out.push({ ...r, depth })
        walk(r.id, depth + 1)
      })
  walk(null, 0)
  return out
}

export function CategoryListPage() {
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["categories"], queryFn: () => api<CategoryRow[]>("/api/categories") })
  const rows = useMemo(() => (query.data ? treeRows(query.data) : undefined), [query.data])

  const remove = useMutation({
    mutationFn: (c: CategoryRow) => api(`/api/categories/${c.id}`, { method: "DELETE" }),
    onSuccess: (_, c) => {
      toast.success(t("Đã xoá danh mục “{0}”", [c.name]))
      queryClient.invalidateQueries({ queryKey: ["categories"] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Danh mục")}
        description={t("Danh mục hiện trên menu cửa hàng theo thứ tự hiển thị, số lớn đứng trước.")}
        actions={
          <Can permission="catalog.categories.manage"><Button render={<Link to="/categories/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm danh mục")}
          </Button></Can>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách danh mục")}
          rows={rows}
          isLoading={query.isLoading}
          getRowKey={(c) => c.id}
          rowHref={(c) => `/categories/${c.id}`}
          empty={<EmptyState title={t("Chưa có danh mục")} action={<Can permission="catalog.categories.manage"><Button render={<Link to="/categories/new" />}>{t("Thêm danh mục")}</Button></Can>} />}
          columns={[
            {
              key: "name", sortValue: (c) => c.name,
              header: t("Tên danh mục"),
              cell: (c) => (
                <Link to={`/categories/${c.id}`} className="font-medium hover:text-primary hover:underline" style={{ paddingLeft: c.depth * 20 }}>
                  {c.depth > 0 ? <span className="mr-1 text-muted-foreground" aria-hidden>└</span> : null}
                  {shortName(c.name)}
                </Link>
              ),
            },
            { key: "order", header: t("Thứ tự"), className: "tabular-nums", cell: (c) => c.displayOrder },
            { key: "menu", header: t("Trên menu"), cell: (c) => <FlagDot on={c.includeInMenu} onLabel={t("Có")} offLabel={t("Không")} /> },
            { key: "status", header: t("Trạng thái"), cell: (c) => <FlagDot on={c.isPublished} onLabel={t("Đang hiển thị")} offLabel={t("Đang ẩn")} /> },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (c) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [c.name])} render={<Link to={`/categories/${c.id}`} />}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [c.name])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá danh mục “{0}”?", [c.name])}
                    description={t("Chỉ xoá được danh mục không còn danh mục con. Sản phẩm trong danh mục không bị xoá.")}
                    confirmLabel={t("Xoá danh mục")}
                    onConfirm={() => remove.mutateAsync(c)}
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

const EMPTY: CategoryForm = {
  id: 0,
  name: "",
  slug: "",
  description: null,
  metaTitle: null,
  metaKeywords: null,
  metaDescription: null,
  displayOrder: 0,
  parentId: null,
  includeInMenu: true,
  isPublished: true,
  thumbnailImageUrl: null,
}

export function CategoryFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["category", id], queryFn: () => api<CategoryForm>(`/api/categories/${id}`), enabled: !isNew })
  const all = useQuery({ queryKey: ["categories"], queryFn: () => api<CategoryRow[]>("/api/categories") })
  const [form, setForm] = useState<CategoryForm>(EMPTY)
  const [slugTouched, setSlugTouched] = useState(!isNew)
  const [thumbnail, setThumbnail] = useState<File | null>(null)
  const [errors, setErrors] = useState<Record<string, string>>({})
  const preview = useMemo(() => (thumbnail ? URL.createObjectURL(thumbnail) : null), [thumbnail])

  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY, ...detail.data })
  }, [detail.data])

  const set = <K extends keyof CategoryForm>(key: K, value: CategoryForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => {
      const { thumbnailImageUrl: _ignored, ...fields } = form
      void _ignored
      const payload = toFormData({ ...fields, thumbnailImage: thumbnail })
      return isNew ? api("/api/categories", { method: "POST", form: payload }) : api(`/api/categories/${form.id}`, { method: "PUT", form: payload })
    },
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm danh mục “{0}”", [form.name]) : t("Đã lưu danh mục “{0}”", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["categories"] })
      queryClient.invalidateQueries({ queryKey: ["category", id] })
      close()
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tên danh mục.")
    if (!form.slug.trim()) next.slug = t("Nhập đường dẫn (slug).")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa danh mục")} error={detail.error} />

  const parents = treeRows(all.data ?? []).filter((c) => c.id !== form.id)

  return (
    <DialogForm
      title={isNew ? t("Thêm danh mục") : form.name}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Thêm danh mục") : t("Lưu thay đổi")}
      extra={
          <>
            {!isNew ? (
              <Button variant="outline" render={<Link to={`/translations/category/${form.id}`} />}>
                <LanguagesIcon aria-hidden /> {t("Bản dịch")}
              </Button>
            ) : null}
          </>
        }
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title={t("Thông tin chung")}>
            <Field label={t("Tên danh mục")} htmlFor="name" required error={errors.name}>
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
            <Field label={t("Đường dẫn (slug)")} htmlFor="slug" required error={errors.slug} hint={t("Trang danh mục: /{0}", [form.slug || "…"])}>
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
            <Field label={t("Danh mục cha")} htmlFor="parent">
              <SelectInput
                id="parent"
                className="w-full"
                value={form.parentId}
                onValueChange={(value) => set("parentId", value ? Number(value) : null)}
                clearLabel={t("Không có (danh mục gốc)")}
                options={parents.map((c) => ({
                  value: c.id,
                  label: <span style={{ paddingLeft: c.depth * 16 }}>{shortName(c.name)}</span>,
                  selectedLabel: shortName(c.name),
                }))}
              />
            </Field>
            <Field label={t("Mô tả")} htmlFor="description" hint={t("Hiện ở đầu trang danh mục.")}>
              <RichTextEditor id="description" mediaSource="categories" minHeight="8rem" value={form.description ?? ""} onChange={(v) => set("description", v || null)} />
            </Field>
          </Section>
          {!isNew ? <CategoryProducts categoryId={form.id} /> : null}
          <Section title={t("Tối ưu tìm kiếm (SEO)")}>
            <Field label={t("Tiêu đề trang")} htmlFor="metaTitle">
              <Input id="metaTitle" value={form.metaTitle ?? ""} onChange={(e) => set("metaTitle", e.target.value || null)} />
            </Field>
            <Field label={t("Từ khoá")} htmlFor="metaKeywords">
              <Input id="metaKeywords" value={form.metaKeywords ?? ""} onChange={(e) => set("metaKeywords", e.target.value || null)} />
            </Field>
            <Field label={t("Mô tả")} htmlFor="metaDescription">
              <Textarea id="metaDescription" rows={2} value={form.metaDescription ?? ""} onChange={(e) => set("metaDescription", e.target.value || null)} />
            </Field>
          </Section>
        </div>
        <div className="grid content-start gap-6">
          <Section title={t("Hiển thị")}>
            <SwitchField id="published" label={t("Hiển thị trên cửa hàng")} checked={form.isPublished} onCheckedChange={(v) => set("isPublished", v)} />
            <SwitchField id="menu" label={t("Đưa vào menu")} checked={form.includeInMenu} onCheckedChange={(v) => set("includeInMenu", v)} />
            <Field label={t("Thứ tự hiển thị")} htmlFor="order" hint={t("Số lớn hiện trước trên menu.")}>
              <NumberInput id="order" decimals={0} allowNegative value={form.displayOrder} onValueChange={(v) => set("displayOrder", v ?? 0)} />
            </Field>
          </Section>
          <Section title={t("Ảnh đại diện")}>
            <label htmlFor="thumb" className="grid aspect-video cursor-pointer place-items-center overflow-hidden rounded-lg border border-dashed bg-muted/40 hover:border-primary">
              {preview || (form.thumbnailImageUrl && !form.thumbnailImageUrl.endsWith("no-image.png")) ? (
                <img src={preview ?? form.thumbnailImageUrl ?? ""} alt={t("Ảnh danh mục")} className="size-full object-cover" />
              ) : (
                <span className="flex flex-col items-center gap-1 text-xs text-muted-foreground">
                  <ImagePlusIcon className="size-5" aria-hidden /> {t("Chọn ảnh")}
                </span>
              )}
              <input id="thumb" type="file" accept="image/*" className="sr-only" onChange={(e) => setThumbnail(e.target.files?.[0] ?? null)} />
            </label>
          </Section>
        </div>
      </div>
    </DialogForm>
  )
}

type CategoryProduct = { id: number; productName: string; isFeaturedProduct: boolean; displayOrder: number; isProductPublished: boolean }

/** Products assigned to a category: feature them in this category and set their order. */
function CategoryProducts({ categoryId }: { categoryId: number }) {
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  // Inside the category dialog: sort lives in state, not in the URL of the dialog route.
  const [sort, setSort] = useState<SortValue>()
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["category-products", categoryId, page, pageSize, sort],
    queryFn: () => fetchGrid<CategoryProduct>(`/api/categories/${categoryId}/products`, { page, pageSize, sort }),
  })
  const update = useMutation({
    mutationFn: (row: CategoryProduct) => api(`/api/categories/update-product/${row.id}`, { method: "PUT", json: { isFeaturedProduct: row.isFeaturedProduct, displayOrder: row.displayOrder } }),
    onSuccess: (_, row) => {
      toast.success(t("Đã lưu “{0}”", [row.productName]))
      queryClient.invalidateQueries({ queryKey: ["category-products", categoryId] })
    },
  })

  return (
    <Section title={t("Sản phẩm trong danh mục")} description={t("Đánh dấu nổi bật và sắp xếp sản phẩm trong riêng danh mục này. Thêm sản phẩm vào danh mục từ form sản phẩm.")}>
      <DataTable
        caption={t("Sản phẩm trong danh mục")}
        sort={sort}
        onSortChange={(next) => {
          setSort(next)
          setPage(1)
        }}
        rows={query.data?.items}
        isLoading={query.isLoading}
        getRowKey={(r) => r.id}
        empty={<EmptyState title={t("Danh mục chưa có sản phẩm")} />}
        page={page}
        pageCount={query.data?.numberOfPages}
        total={query.data?.totalRecord}
        onPageChange={setPage}
        columns={[
          {
            key: "name", sortKey: "Product.Name",
            header: t("Sản phẩm"),
            cell: (r) => (
              <span className={r.isProductPublished ? "font-medium" : "text-muted-foreground"}>
                {r.productName}
                {r.isProductPublished ? null : t(" (đang ẩn)")}
              </span>
            ),
          },
          {
            key: "featured", sortKey: "IsFeaturedProduct",
            header: t("Nổi bật"),
            cell: (r) => (
              <Checkbox
                aria-label={t("Nổi bật {0} trong danh mục", [r.productName])}
                checked={r.isFeaturedProduct}
                onCheckedChange={(v) => update.mutate({ ...r, isFeaturedProduct: Boolean(v) })}
              />
            ),
          },
          {
            key: "order", sortKey: "DisplayOrder",
            header: t("Thứ tự"),
            cell: (r) => (
              <NumberInput
                className="w-20"
                decimals={0}
                allowNegative
                aria-label={t("Thứ tự của {0}", [r.productName])}
                value={r.displayOrder}
                onValueCommit={(value) => {
                  if (value !== null && value !== r.displayOrder) update.mutate({ ...r, displayOrder: value })
                }}
              />
            ),
          },
        ]}
      />
    </Section>
  )
}
