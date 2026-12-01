import type { RowData } from "@tanstack/react-table"
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, PencilIcon, PlusIcon, SearchIcon, Trash2Icon } from "lucide-react"
import { zodResolver } from "@hookform/resolvers/zod"
import { useEffect, useMemo, useRef, useState, type ReactNode } from "react"
import { useForm } from "react-hook-form"
import { z } from "zod"
import { Link, useNavigate, useParams, type Params } from "react-router"
import { toast } from "sonner"
import { api, ApiError, fetchGrid, type GridResult } from "@/lib/api"
import { slugify } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, type Column } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { RichTextEditor } from "@/components/rich-text-editor"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Textarea } from "@/components/ui/textarea"

/*
 * Config-driven list + form screens for the many small admin entities (tax classes, vendors,
 * countries, news categories…). Complex screens (products, orders, widgets…) have their own pages.
 */

export type Option = { value: string; label: string }
export type FormState = Record<string, unknown>

type BaseField = { name: string; label: string; required?: boolean; hint?: string; wide?: boolean; hidden?: (form: FormState) => boolean }

export type FieldDef =
  | (BaseField & { type: "text" | "email" | "url" | "textarea" | "number" | "date" | "datetime-local" | "password"; placeholder?: string; step?: string })
  | (BaseField & { type: "slug"; from: string })
  | (BaseField & { type: "switch"; description?: string })
  | (BaseField & {
      type: "select"
      options?: Option[]
      /** Loads options; re-runs when any field listed in `deps` changes. */
      load?: (form: FormState, params: Params) => Promise<Option[]>
      deps?: string[]
      numeric?: boolean
      emptyLabel?: string
    })
  | (BaseField & { type: "richtext"; minHeight?: string })
  | (BaseField & {
      type: "custom"
      render: (ctx: { value: unknown; set: (value: unknown) => void; form: FormState; setForm: (patch: FormState) => void; params: Params }) => ReactNode
    })

export type FieldGroup = { title: string; description?: string; fields: FieldDef[] }

export type ResourceConfig<Row = Record<string, unknown>> = {
  /** Route segment, e.g. "tax-classes". Detail routes are `${path}/new` and `${path}/:id`. */
  path: string
  title: string
  description?: string
  /** "nhóm khách hàng" — used in buttons and messages. */
  singular: string
  list: (params: Params) => string
  /** SmartTable grid endpoint (POST) instead of a plain GET list. */
  grid?: boolean
  /** Grid predicate used by the search box (e.g. "Name"). For plain lists, filters client side on `rowLabel`. */
  search?: string
  columns: Column<Row>[]
  rowId?: (row: Row) => string | number
  rowLabel: (row: Row) => string
  api: {
    get?: (id: string, params: Params) => string
    create?: (params: Params) => string
    update?: (id: string, params: Params) => string
    remove?: (id: string, params: Params) => string
  }
  groups: FieldGroup[]
  defaults: (params: Params) => FormState
  fromModel?: (model: Record<string, unknown>) => FormState
  toPayload?: (form: FormState, params: Params) => unknown
  validate?: (form: FormState) => Record<string, string>
  form: "dialog" | "page"
  /** Base path used for links (defaults to `/${path}`), for nested resources like /countries/VN/states. */
  basePath?: (params: Params) => string
  headerExtra?: (params: Params) => ReactNode
  rowActions?: (row: Row, params: Params) => ReactNode
  deleteDescription?: string
}

const lowerFirst = (s: string) => s.charAt(0).toLowerCase() + s.slice(1)

function mapFieldErrors(error: unknown): Record<string, string> {
  if (!(error instanceof ApiError)) return {}
  return Object.fromEntries(Object.entries(error.fieldErrors).map(([k, v]) => [lowerFirst(k.split(".").pop() ?? k), v[0]]))
}

function SelectField({ field, form, params, value, onChange, invalid }: { field: Extract<FieldDef, { type: "select" }>; form: FormState; params: Params; value: unknown; onChange: (v: unknown) => void; invalid: boolean }) {
  const depValues = (field.deps ?? []).map((d) => form[d])
  const query = useQuery({
    queryKey: ["options", field.name, ...depValues],
    queryFn: () => field.load!(form, params),
    enabled: !!field.load,
    staleTime: 60_000,
  })
  const options = field.options ?? query.data ?? []
  return (
    <NativeSelect
      className="w-full"
      id={`f-${field.name}`}
      value={value === null || value === undefined ? "" : String(value)}
      aria-invalid={invalid}
      onChange={(e) => {
        const raw = e.target.value
        onChange(raw === "" ? null : field.numeric ? Number(raw) : raw)
      }}
    >
      <NativeSelectOption value="">{query.isLoading ? "Đang tải…" : field.emptyLabel ?? "— Chọn —"}</NativeSelectOption>
      {options.map((o) => (
        <NativeSelectOption key={o.value} value={o.value}>
          {o.label}
        </NativeSelectOption>
      ))}
    </NativeSelect>
  )
}

export function FieldInput({ field, form, setForm, params, errors }: { field: FieldDef; form: FormState; setForm: (patch: FormState) => void; params: Params; errors: Record<string, string> }) {
  const id = `f-${field.name}`
  const value = form[field.name]
  const error = errors[field.name]
  const set = (v: unknown) => setForm({ [field.name]: v })

  if (field.type === "switch") {
    return <SwitchField id={id} label={field.label} description={field.description} checked={Boolean(value)} onCheckedChange={set} />
  }

  let control: ReactNode
  switch (field.type) {
    case "textarea":
      control = <Textarea id={id} value={(value as string) ?? ""} aria-invalid={!!error} placeholder={field.placeholder} onChange={(e) => set(e.target.value)} />
      break
    case "richtext":
      control = <RichTextEditor id={id} value={(value as string) ?? ""} onChange={set} minHeight={field.minHeight} aria-invalid={!!error} />
      break
    case "select":
      control = <SelectField field={field} form={form} params={params} value={value} onChange={set} invalid={!!error} />
      break
    case "slug":
      control = (
        <Input
          id={id}
          value={(value as string) ?? ""}
          aria-invalid={!!error}
          onChange={(e) => setForm({ [field.name]: e.target.value, __slugTouched: true })}
        />
      )
      break
    case "custom":
      control = field.render({ value, set, form, setForm, params })
      break
    case "number":
      control = (
        <Input
          id={id}
          type="number"
          inputMode="decimal"
          step={field.step ?? "any"}
          value={value === null || value === undefined ? "" : String(value)}
          aria-invalid={!!error}
          placeholder={field.placeholder}
          onChange={(e) => set(e.target.value === "" ? null : Number(e.target.value))}
        />
      )
      break
    default:
      control = (
        <Input
          id={id}
          type={field.type}
          value={(value as string) ?? ""}
          aria-invalid={!!error}
          placeholder={field.placeholder}
          autoComplete={field.type === "password" ? "new-password" : undefined}
          onChange={(e) => set(e.target.value)}
        />
      )
  }

  return (
    <Field label={field.label} htmlFor={field.type === "custom" ? undefined : id} required={field.required} error={error} hint={field.hint} className={field.wide ? "sm:col-span-2" : undefined}>
      {control}
    </Field>
  )
}

export function FieldGrid({ fields, form, setForm, params, errors }: { fields: FieldDef[]; form: FormState; setForm: (patch: FormState) => void; params: Params; errors: Record<string, string> }) {
  return (
    <div className="grid gap-4 sm:grid-cols-2">
      {fields
        .filter((f) => !f.hidden?.(form))
        .map((f) => (
          <div key={f.name} className={f.wide || f.type === "switch" || f.type === "richtext" || f.type === "textarea" ? "sm:col-span-2" : undefined}>
            <FieldInput field={f} form={form} setForm={setForm} params={params} errors={errors} />
          </div>
        ))}
    </div>
  )
}

/**
 * Zod schema built from the field definitions: required fields, email/url formats, then the
 * config's own `validate` rules. Hidden fields are skipped, so dependent fields work.
 */
function buildSchema(fields: FieldDef[], validate?: (form: FormState) => Record<string, string>) {
  return z.record(z.string(), z.unknown()).superRefine((values, ctx) => {
    for (const f of fields) {
      if (f.hidden?.(values)) continue
      const v = values[f.name]
      const empty = v === null || v === undefined || (typeof v === "string" && !v.trim())
      if (empty) {
        if (f.required) ctx.addIssue({ code: "custom", path: [f.name], message: `Nhập ${f.label.toLowerCase()}.` })
        continue
      }
      if (f.type === "email" && !z.email().safeParse(v).success) {
        ctx.addIssue({ code: "custom", path: [f.name], message: "Email không hợp lệ." })
      } else if (f.type === "url" && !z.url().safeParse(v).success) {
        ctx.addIssue({ code: "custom", path: [f.name], message: "Địa chỉ không hợp lệ." })
      } else if (f.type === "number" && typeof v === "number" && Number.isNaN(v)) {
        ctx.addIssue({ code: "custom", path: [f.name], message: `${f.label} phải là số.` })
      }
    }
    for (const [name, message] of Object.entries(validate?.(values) ?? {})) {
      ctx.addIssue({ code: "custom", path: [name], message })
    }
  })
}

function useResourceForm<Row>(config: ResourceConfig<Row>, id: string | undefined, params: Params, onSaved: () => void) {
  const queryClient = useQueryClient()
  const isNew = !id
  const detail = useQuery({
    queryKey: [config.path, "detail", id, params],
    queryFn: () => api<Record<string, unknown>>(config.api.get!(id!, params)),
    enabled: !isNew && !!config.api.get,
  })
  const allFields = config.groups.flatMap((g) => g.fields)
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const schema = useMemo(() => buildSchema(allFields, config.validate), [config])
  const rhf = useForm<FormState>({ resolver: zodResolver(schema), defaultValues: config.defaults(params) })
  const slugTouched = useRef(!isNew)

  useEffect(() => {
    if (detail.data) {
      rhf.reset({ ...config.defaults(params), ...(config.fromModel ? config.fromModel(detail.data) : detail.data) })
      slugTouched.current = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [detail.data])

  const form = rhf.watch()
  const setForm = (patch: FormState) => {
    for (const [name, value] of Object.entries(patch)) {
      if (name === "__slugTouched") {
        slugTouched.current = true
        continue
      }
      rhf.setValue(name, value, { shouldDirty: true, shouldValidate: rhf.formState.isSubmitted })
      // Keep slugs in sync with their source field until the user edits the slug.
      for (const f of allFields) {
        if (f.type === "slug" && f.from === name && !slugTouched.current) rhf.setValue(f.name, slugify(String(value ?? "")))
      }
    }
  }

  const save = useMutation({
    mutationFn: (values: FormState) => {
      const payload = config.toPayload ? config.toPayload(values, params) : values
      return isNew
        ? api(config.api.create!(params), { method: "POST", json: payload })
        : api(config.api.update!(id!, params), { method: "PUT", json: payload })
    },
    meta: { silent: true },
    onSuccess: () => {
      toast.success(isNew ? `Đã thêm ${config.singular}` : `Đã lưu ${config.singular}`)
      queryClient.invalidateQueries({ queryKey: [config.path] })
      queryClient.invalidateQueries({ queryKey: ["options"] })
      onSaved()
    },
    onError: (error) => {
      // ModelState errors from the API become field errors in the form.
      const fieldErrors = mapFieldErrors(error)
      for (const [name, message] of Object.entries(fieldErrors)) rhf.setError(name, { type: "server", message })
      if (!Object.keys(fieldErrors).length) toast.error(error instanceof Error ? error.message : "Không lưu được.")
    },
  })

  const errors = Object.fromEntries(
    Object.entries(rhf.formState.errors).map(([name, error]) => [name, String(error?.message ?? "")])
  ) as Record<string, string>
  const submit = rhf.handleSubmit((values) => save.mutate(values))

  return { isNew, detail, form, setForm, errors, save, submit }
}

export function ResourceFormPage<Row>({ config }: { config: ResourceConfig<Row> }) {
  const params = useParams()
  const navigate = useNavigate()
  const id = params.id === "new" ? undefined : params.id
  const base = config.basePath?.(params) ?? `/${config.path}`
  const { isNew, detail, form, setForm, errors, save, submit } = useResourceForm(config, id, params, () => navigate(base))

  if (!isNew && detail.error) return <ErrorState error={detail.error} />
  if (!isNew && !detail.data) return <Skeleton className="h-64 w-full" />

  const title = isNew ? `Thêm ${config.singular}` : String(form.name ?? form.title ?? config.title)
  return (
    <form onSubmit={submit} noValidate>
      <PageHeader
        title={title}
        description={config.title}
        actions={
          <>
            <Button variant="outline" render={<Link to={base} />}>
              <ArrowLeftIcon aria-hidden /> Quay lại
            </Button>
            <Button type="submit" disabled={save.isPending}>
              {save.isPending ? "Đang lưu…" : isNew ? "Thêm" : "Lưu thay đổi"}
            </Button>
          </>
        }
      />
      <div className="grid gap-6 xl:grid-cols-2">
        {config.groups.map((group) => (
          <Section key={group.title} title={group.title} description={group.description} className={config.groups.length === 1 ? "xl:col-span-2" : undefined}>
            <FieldGrid fields={group.fields} form={form} setForm={setForm} params={params} errors={errors} />
          </Section>
        ))}
      </div>
    </form>
  )
}

function ResourceDialog<Row>({ config, id, params, onClose }: { config: ResourceConfig<Row>; id: string | undefined; params: Params; onClose: () => void }) {
  const { isNew, detail, form, setForm, errors, save, submit } = useResourceForm(config, id, params, onClose)
  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <form onSubmit={submit} noValidate className="grid gap-4">
          <DialogHeader>
            <DialogTitle>{isNew ? `Thêm ${config.singular}` : `Sửa ${config.singular}`}</DialogTitle>
            {config.description ? <DialogDescription>{config.description}</DialogDescription> : null}
          </DialogHeader>
          {!isNew && !detail.data ? (
            detail.error ? <ErrorState error={detail.error} /> : <Skeleton className="h-32 w-full" />
          ) : (
            config.groups.map((g) => <FieldGrid key={g.title} fields={g.fields} form={form} setForm={setForm} params={params} errors={errors} />)
          )}
          <DialogFooter>
            <Button type="button" variant="outline" onClick={onClose}>
              Huỷ
            </Button>
            <Button type="submit" disabled={save.isPending || (!isNew && !detail.data)}>
              {save.isPending ? "Đang lưu…" : isNew ? "Thêm" : "Lưu thay đổi"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

const PAGE_SIZE = 20

export function ResourceListPage<Row extends RowData>({ config }: { config: ResourceConfig<Row> }) {
  const params = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [term, setTerm] = useState("")
  const [submitted, setSubmitted] = useState("")
  const [dialog, setDialog] = useState<{ id?: string } | null>(null)
  const base = config.basePath?.(params) ?? `/${config.path}`
  const rowId = (row: Row) => String(config.rowId ? config.rowId(row) : (row as Record<string, unknown>).id)

  const query = useQuery({
    queryKey: [config.path, "list", params, config.grid ? { page, submitted } : null],
    queryFn: async (): Promise<GridResult<Row>> => {
      if (config.grid) {
        return fetchGrid<Row>(config.list(params), { page, pageSize: PAGE_SIZE, search: config.search && submitted ? { [config.search]: submitted } : {} })
      }
      const items = await api<Row[]>(config.list(params))
      return { items, totalRecord: items.length, numberOfPages: 1 }
    },
    placeholderData: keepPreviousData,
  })

  const rows = useMemo(() => {
    const items = query.data?.items
    if (!items || config.grid || !submitted) return items
    const needle = submitted.toLowerCase()
    return items.filter((r) => config.rowLabel(r).toLowerCase().includes(needle))
  }, [query.data, submitted, config])

  const remove = useMutation({
    mutationFn: (row: Row) => api(config.api.remove!(rowId(row), params), { method: "DELETE" }),
    onSuccess: (_, row) => {
      toast.success(`Đã xoá “${config.rowLabel(row)}”`)
      queryClient.invalidateQueries({ queryKey: [config.path] })
      queryClient.invalidateQueries({ queryKey: ["options"] })
    },
  })

  const openCreate = () => (config.form === "dialog" ? setDialog({}) : navigate(`${base}/new`))
  const openEdit = (row: Row) => (config.form === "dialog" ? setDialog({ id: rowId(row) }) : navigate(`${base}/${rowId(row)}`))

  const columns: Column<Row>[] = [
    ...config.columns,
    {
      key: "actions",
      header: <span className="sr-only">Thao tác</span>,
      className: "w-px whitespace-nowrap text-right",
      cell: (row) => (
        <div className="flex justify-end gap-1">
          {config.rowActions?.(row, params)}
          {config.api.update ? (
            <Button variant="ghost" size="icon-sm" aria-label={`Sửa ${config.rowLabel(row)}`} onClick={() => openEdit(row)}>
              <PencilIcon />
            </Button>
          ) : null}
          {config.api.remove ? (
            <ConfirmAction
              trigger={
                <Button variant="ghost" size="icon-sm" aria-label={`Xoá ${config.rowLabel(row)}`} className="text-destructive hover:text-destructive">
                  <Trash2Icon />
                </Button>
              }
              title={`Xoá “${config.rowLabel(row)}”?`}
              description={config.deleteDescription ?? "Thao tác này không hoàn tác được."}
              confirmLabel="Xoá"
              onConfirm={() => remove.mutateAsync(row)}
            />
          ) : null}
        </div>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={config.title}
        description={config.description}
        actions={
          <>
            {config.headerExtra?.(params)}
            {config.api.create ? (
              <Button onClick={openCreate}>
                <PlusIcon aria-hidden /> Thêm {config.singular}
              </Button>
            ) : null}
          </>
        }
      />
      {config.search || !config.grid ? (
        <form
          className="mb-4 flex flex-wrap items-center gap-2"
          onSubmit={(e) => {
            e.preventDefault()
            setPage(1)
            setSubmitted(term.trim())
          }}
          role="search"
        >
          <div className="relative w-full max-w-sm">
            <SearchIcon className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" aria-hidden />
            <Input aria-label={`Tìm ${config.singular}`} placeholder="Tìm theo tên…" className="pl-8" value={term} onChange={(e) => setTerm(e.target.value)} />
          </div>
          <Button type="submit" variant="secondary">
            Tìm
          </Button>
        </form>
      ) : null}
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={config.title}
          rows={rows}
          isLoading={query.isLoading}
          getRowKey={rowId}
          columns={columns}
          empty={
            <EmptyState
              title={submitted ? "Không có kết quả phù hợp" : `Chưa có ${config.singular} nào`}
              action={config.api.create && !submitted ? <Button onClick={openCreate}>Thêm {config.singular}</Button> : undefined}
            />
          }
          page={config.grid ? page : undefined}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
        />
      )}
      {dialog ? <ResourceDialog key={dialog.id ?? "new"} config={config} id={dialog.id} params={params} onClose={() => setDialog(null)} /> : null}
    </>
  )
}

/** Option loaders shared by several resources. */
export const loaders = {
  list: (url: string, label = "name", value = "id") => async () =>
    (await api<Record<string, unknown>[]>(url)).map((r) => ({ value: String(r[value]), label: String(r[label]) })),
}
