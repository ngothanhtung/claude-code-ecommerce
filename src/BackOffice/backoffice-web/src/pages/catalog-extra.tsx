import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PencilIcon, PlusIcon, SearchIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { slugify, useMoney } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { FieldGroup } from "@/components/ui/field"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Item, ItemActions, ItemContent, ItemDescription, ItemGroup, ItemTitle } from "@/components/ui/item"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

/* ---------- Clone ---------- */

export function ProductClonePage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const source = useQuery({ queryKey: ["product-clone", id], queryFn: () => api<{ id: number; name: string }>(`/api/product-clone/${id}`) })
  const [name, setName] = useState("")
  const [slug, setSlug] = useState("")
  const [touched, setTouched] = useState(false)

  useEffect(() => {
    if (source.data) {
      const n = t("{0} (bản sao)", [source.data.name])
      setName(n)
      setSlug(slugify(n))
    }
  }, [source.data])

  const clone = useMutation({
    mutationFn: () => api<{ id: number }>("/api/product-clone", { method: "POST", json: { id: Number(id), name, slug } }),
    onSuccess: (result) => {
      toast.success(t("Đã tạo bản sao “{0}”", [name]))
      // Continue in the new product's edit dialog; Back then returns to where the clone was started.
      navigate(`/products/${result.id}`, { replace: true })
    },
  })

  if (!source.data) return <DialogLoading title={t("Nhân bản sản phẩm")} error={source.error} />

  return (
    <DialogForm
      title={t("Nhân bản sản phẩm")}
      description={t("Tạo sản phẩm mới từ “{0}”, giữ nguyên giá, mô tả, danh mục, thuộc tính và biến thể. Ảnh không được sao chép.", [source.data.name])}
      onSubmit={(e) => {
        e.preventDefault()
        if (name.trim() && slug.trim()) clone.mutate()
      }}
      submitting={clone.isPending}
      submitLabel={t("Tạo bản sao")}
      submitDisabled={!name.trim() || !slug.trim()}
    >
      <FieldGroup>
        <Field label={t("Tên")} htmlFor="clone-name" required>
          <Input
            id="clone-name"
            value={name}
            onChange={(e) => {
              setName(e.target.value)
              if (!touched) setSlug(slugify(e.target.value))
            }}
          />
        </Field>
        <Field label={t("Đường dẫn (slug)")} htmlFor="clone-slug" required hint={`/${slug}`}>
          <Input
            id="clone-slug"
            value={slug}
            onChange={(e) => {
              setTouched(true)
              setSlug(e.target.value)
            }}
          />
        </Field>
      </FieldGroup>
    </DialogForm>
  )
}

/* ---------- Bulk prices ---------- */

type PriceRow = { id: number; name: string; sku: string | null; price: number; oldPrice: number | null; specialPrice: number | null }
type PriceEdit = { newPrice?: number | null; newOldPrice?: number | null }

export function ProductPricesPage() {
  const money = useMoney()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [edits, setEdits] = useState<Record<number, PriceEdit>>({})
  const [sort, setSort] = useUrlSort(undefined, () => setPage(1))
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["product-prices", page, pageSize, sort, search],
    queryFn: () => fetchGrid<PriceRow>("/api/product-prices/grid", { page, pageSize, sort, search: { ProductName: search } }),
    placeholderData: keepPreviousData,
  })
  const changed = Object.entries(edits).filter(([, e]) => e.newPrice !== undefined || e.newOldPrice !== undefined)

  const save = useMutation({
    mutationFn: () =>
      api("/api/product-prices", {
        method: "PUT",
        json: changed.map(([id, e]) => ({ id: Number(id), newPrice: e.newPrice ?? null, newOldPrice: e.newOldPrice ?? null })),
      }),
    onSuccess: () => {
      toast.success(t("Đã cập nhật giá {0} sản phẩm", [changed.length]))
      setEdits({})
      queryClient.invalidateQueries({ queryKey: ["product-prices"] })
      queryClient.invalidateQueries({ queryKey: ["products"] })
    },
  })

  const edit = (id: number, patch: PriceEdit) => setEdits((all) => ({ ...all, [id]: { ...all[id], ...patch } }))
  const num = (v: string) => (v === "" ? undefined : Number(v))

  return (
    <>
      <PageHeader
        title={t("Cập nhật giá hàng loạt")}
        description={t("Nhập giá mới cho nhiều sản phẩm rồi lưu một lần. Ô để trống giữ nguyên giá cũ.")}
        actions={
          <Button disabled={!changed.length || save.isPending} onClick={() => save.mutate()}>
            {save.isPending ? t("Đang lưu…") : changed.length ? t("Lưu {0} thay đổi", [changed.length]) : t("Lưu giá")}
          </Button>
        }
      />
      <form
        className="mb-4 flex flex-wrap items-center gap-2"
        role="search"
        onSubmit={(e: FormEvent) => {
          e.preventDefault()
          setPage(1)
          setSearch(term.trim())
        }}
      >
        <InputGroup className="w-full max-w-sm">
          <InputGroupInput aria-label={t("Tìm sản phẩm")} placeholder={t("Tìm theo tên…")} value={term} onChange={(e) => setTerm(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <Button type="submit" variant="secondary">
          {t("Tìm")}
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Giá sản phẩm")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={t("Không có sản phẩm")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            {
              key: "name", sortKey: "Name",
              header: t("Sản phẩm"),
              cell: (r) => (
                <div>
                  <Link to={`/products/${r.id}`} className="font-medium hover:underline">
                    {r.name}
                  </Link>
                  <div className="text-xs text-muted-foreground">{r.sku ?? `#${r.id}`}</div>
                </div>
              ),
            },
            { key: "price", sortKey: "Price", header: t("Giá hiện tại"), cell: (r) => money(r.price) },
            {
              key: "newPrice",
              header: t("Giá mới"),
              cell: (r) => (
                <Input
                  className="w-36"
                  type="number"
                  min={0}
                  step="any"
                  aria-label={t("Giá mới của {0}", [r.name])}
                  value={edits[r.id]?.newPrice ?? ""}
                  onChange={(e) => edit(r.id, { newPrice: num(e.target.value) })}
                />
              ),
            },
            { key: "old", sortKey: "OldPrice", header: t("Giá gốc hiện tại"), cell: (r) => money(r.oldPrice) },
            {
              key: "newOld",
              header: t("Giá gốc mới"),
              cell: (r) => (
                <Input
                  className="w-36"
                  type="number"
                  min={0}
                  step="any"
                  aria-label={t("Giá gốc mới của {0}", [r.name])}
                  value={edits[r.id]?.newOldPrice ?? ""}
                  onChange={(e) => edit(r.id, { newOldPrice: num(e.target.value) })}
                />
              ),
            },
          ]}
        />
      )}
    </>
  )
}

/* ---------- Product templates ---------- */

type Named = { id: number; name: string }
type Attr = { id: number; name: string; groupName: string }

export function ProductTemplateListPage() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const query = useQuery({ queryKey: ["product-templates"], queryFn: () => api<Named[]>("/api/product-templates") })
  const remove = useMutation({
    mutationFn: (tpl: Named) => api(`/api/product-templates/${tpl.id}`, { method: "DELETE" }),
    onSuccess: (_, tpl) => {
      toast.success(t("Đã xoá “{0}”", [tpl.name]))
      queryClient.invalidateQueries({ queryKey: ["product-templates"] })
    },
  })
  return (
    <>
      <PageHeader
        title={t("Mẫu sản phẩm")}
        description={t("Bộ thuộc tính dùng chung cho một loại sản phẩm. Áp dụng mẫu trong form sản phẩm để thêm nhanh các thuộc tính.")}
        actions={
          <Button render={<Link to="/product-templates/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm mẫu")}
          </Button>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Mẫu sản phẩm")}
          rows={query.data}
          isLoading={query.isLoading}
          getRowKey={(tpl) => tpl.id}
          empty={<EmptyState title={t("Chưa có mẫu nào")} action={<Button render={<Link to="/product-templates/new" />}>{t("Thêm mẫu")}</Button>} />}
          columns={[
            { key: "name", sortValue: (tpl) => tpl.name, header: t("Tên mẫu"), cell: (tpl) => <span className="font-medium">{tpl.name}</span> },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (tpl) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [tpl.name])} onClick={() => navigate(`/product-templates/${tpl.id}`)}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [tpl.name])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá “{0}”?", [tpl.name])}
                    description={t("Sản phẩm đã áp dụng mẫu vẫn giữ các thuộc tính.")}
                    confirmLabel={t("Xoá")}
                    onConfirm={() => remove.mutateAsync(tpl)}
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

export function ProductTemplateFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["product-templates", id], queryFn: () => api<{ id: number; name: string; attributes: Attr[] }>(`/api/product-templates/${id}`), enabled: !isNew })
  const attrs = useQuery({ queryKey: ["product-attributes"], queryFn: () => api<Attr[]>("/api/product-attributes") })
  const [name, setName] = useState("")
  const [selected, setSelected] = useState<Attr[]>([])
  const [adding, setAdding] = useState("")
  const [error, setError] = useState("")

  useEffect(() => {
    if (detail.data) {
      setName(detail.data.name)
      setSelected(detail.data.attributes)
    }
  }, [detail.data])

  const save = useMutation({
    mutationFn: () => {
      const json = { id: isNew ? 0 : Number(id), name, attributes: selected.map((a) => ({ id: a.id })) }
      return isNew ? api("/api/product-templates", { method: "POST", json }) : api(`/api/product-templates/${id}`, { method: "PUT", json })
    },
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm mẫu “{0}”", [name]) : t("Đã lưu mẫu “{0}”", [name]))
      queryClient.invalidateQueries({ queryKey: ["product-templates"] })
      close()
    },
  })
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa mẫu sản phẩm")} error={detail.error} />
  const available = (attrs.data ?? []).filter((a) => !selected.some((s) => s.id === a.id))

  return (
    <DialogForm
      title={isNew ? t("Thêm mẫu sản phẩm") : name}
      onSubmit={(e) => {
        e.preventDefault()
        if (!name.trim()) return setError(t("Nhập tên mẫu."))
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={isNew ? t("Thêm") : t("Lưu thay đổi")}
    >
      <Section title={t("Mẫu")}>
        <Field label={t("Tên mẫu")} htmlFor="tpl-name" required error={error}>
          <Input id="tpl-name" value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field label={t("Thuộc tính trong mẫu")}>
          <ItemGroup>
            {selected.map((a) => (
              <Item key={a.id} variant="outline" size="sm" role="listitem">
                <ItemContent>
                  <ItemTitle>{a.name}</ItemTitle>
                  <ItemDescription>{a.groupName}</ItemDescription>
                </ItemContent>
                <ItemActions>
                  <Button type="button" variant="ghost" size="icon-xs" aria-label={t("Bỏ {0}", [a.name])} onClick={() => setSelected(selected.filter((s) => s.id !== a.id))}>
                  <Trash2Icon />
                </Button>
                </ItemActions>
              </Item>
            ))}
            {selected.length === 0 ? <li className="text-sm text-muted-foreground">{t("Chưa có thuộc tính.")}</li> : null}
          </ItemGroup>
          <div className="mt-2 flex gap-2">
            <NativeSelect aria-label={t("Chọn thuộc tính")} className="w-64" value={adding} onChange={(e) => setAdding(e.target.value)}>
              <NativeSelectOption value="">{attrs.data?.length === 0 ? t("Chưa tạo thuộc tính nào") : t("— Chọn thuộc tính —")}</NativeSelectOption>
              {available.map((a) => (
                <NativeSelectOption key={a.id} value={a.id}>
                  {a.name} ({a.groupName})
                </NativeSelectOption>
              ))}
            </NativeSelect>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={!adding}
              onClick={() => {
                const a = available.find((x) => String(x.id) === adding)
                if (a) setSelected([...selected, a])
                setAdding("")
              }}
            >
              <PlusIcon aria-hidden /> {t("Thêm")}
            </Button>
          </div>
        </Field>
      </Section>
    </DialogForm>
  )
}
