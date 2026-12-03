import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { CheckIcon, ImagePlusIcon, LanguagesIcon, MailIcon, PencilIcon, PlusIcon, SearchIcon, Trash2Icon, XIcon } from "lucide-react"
import { useEffect, useMemo, useState, type FormEvent, type ReactNode } from "react"
import { Link, useNavigate, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid, toFormData } from "@/lib/api"
import { formatDateTime, slugify } from "@/lib/format"
import { REVIEW_STATUS } from "@/lib/labels"
import { FlagDot, StatusDot } from "@/components/status"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort, type SortValue } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField, CheckboxField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { RichTextEditor } from "@/components/rich-text-editor"
import { ProductPicker, type ProductLink } from "@/pages/products/parts"
import { Button } from "@/components/ui/button"
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Textarea } from "@/components/ui/textarea"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { FieldError } from "@/components/ui/field"
import { Item, ItemContent, ItemDescription, ItemTitle } from "@/components/ui/item"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { dialogHeaderBar } from "@/lib/dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

type Named = { id: number; name: string }

function toLocalInput(value: string | null | undefined) {
  if (!value) return ""
  const date = new Date(value)
  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 16)
}
const fromLocalInput = (value: string) => (value ? new Date(value).toISOString() : null)

function SearchBox({ placeholder, onSearch }: { placeholder: string; onSearch: (term: string) => void }) {
  const [term, setTerm] = useState("")
  return (
    <form
      className="mb-4 flex flex-wrap items-center gap-2"
      role="search"
      onSubmit={(e) => {
        e.preventDefault()
        onSearch(term.trim())
      }}
    >
      <InputGroup className="w-full max-w-sm">
        <InputGroupInput aria-label={placeholder} placeholder={placeholder} value={term} onChange={(e) => setTerm(e.target.value)} />
        <InputGroupAddon>
          <SearchIcon />
        </InputGroupAddon>
      </InputGroup>
      <Button type="submit" variant="secondary">
        {t("Tìm")}
      </Button>
    </form>
  )
}

/* =====================================================================
 * Moderation: product comments (Q&A) and replies to reviews
 * ===================================================================== */

type ModerationRow = { id: number; status: string; createdOn: string; entityName: string; entitySlug: string; name: string; text: string; context?: string }

const MODERATION = {
  comments: {
    title: t("Hỏi đáp sản phẩm"),
    description: t("Câu hỏi và trả lời khách gửi ở trang sản phẩm. Chỉ nội dung đã duyệt mới hiện trên cửa hàng."),
    grid: "/api/comments/grid",
    change: (id: number) => `/api/comments/change-status/${id}`,
    map: (r: Record<string, unknown>): ModerationRow => ({
      id: Number(r.id),
      status: String(r.status),
      createdOn: String(r.createdOn),
      entityName: String(r.entityName ?? ""),
      entitySlug: String(r.entitySlug ?? ""),
      name: String(r.commenterName ?? ""),
      text: String(r.commentText ?? ""),
      context: r.type === "Reply" ? t("Trả lời") : t("Câu hỏi"),
    }),
  },
  replies: {
    title: t("Trả lời đánh giá"),
    description: t("Phản hồi khách viết dưới các đánh giá sản phẩm."),
    grid: "/api/review-replies/grid",
    change: (id: number) => `/api/review-replies/change-status/${id}`,
    map: (r: Record<string, unknown>): ModerationRow => ({
      id: Number(r.id),
      status: String(r.status),
      createdOn: String(r.createdOn),
      entityName: String(r.entityName ?? ""),
      entitySlug: String(r.entitySlug ?? ""),
      name: String(r.replierName ?? ""),
      text: String(r.comment ?? ""),
      context: r.reviewTitle ? t("Về đánh giá “{0}”", [r.reviewTitle]) : undefined,
    }),
  },
}

/** Filters of the moderation lists (server-side, see ModerationGridFilter). */
const MODERATION_FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Statuses",
    label: t("Trạng thái"),
    type: "multi",
    numeric: true,
    options: Object.values(REVIEW_STATUS).map((s) => ({ value: String(s.id), label: s.label })),
  },
  { key: "created", field: "Created", label: t("Ngày gửi"), type: "date" },
]

export function ModerationPage({ kind }: { kind: keyof typeof MODERATION }) {
  const spec = MODERATION[kind]
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(MODERATION_FILTERS)
  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true })
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: [kind, page, pageSize, sort, q, filters.search],
    queryFn: async () => {
      const result = await fetchGrid<Record<string, unknown>>(spec.grid, { page, pageSize, search: { Search: q || undefined, ...filters.search }, sort })
      return { ...result, items: result.items.map(spec.map) }
    },
    placeholderData: keepPreviousData,
  })
  const change = useMutation({
    mutationFn: ({ row, statusId }: { row: ModerationRow; statusId: number }) => api(spec.change(row.id), { method: "POST", json: statusId }),
    onSuccess: (_, { statusId }) => {
      toast.success(statusId === REVIEW_STATUS.Approved.id ? t("Đã duyệt") : t("Đã từ chối"))
      queryClient.invalidateQueries({ queryKey: [kind] })
    },
  })
  const setFilter = (next: Record<string, string>) => {
    const merged = new URLSearchParams(params)
    for (const [k, v] of Object.entries(next)) {
      if (v) merged.set(k, v)
      else merged.delete(k)
    }
    setParams(merged)
  }

  return (
    <>
      <PageHeader title={spec.title} description={spec.description} />
      <div className="mb-4">
        <FilterBar defs={MODERATION_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo người viết hoặc sản phẩm")} placeholder={t("Người viết hoặc sản phẩm…")} value={q} onChange={(value) => setFilter({ q: value, page: "" })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={spec.title}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={q || Object.keys(filters.values).length ? t("Không có nội dung khớp bộ lọc") : t("Chưa có nội dung nào")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={(p) => setFilter({ page: p > 1 ? String(p) : "" })}
          columns={[
            {
              key: "text",
              header: t("Nội dung"),
              className: "max-w-xl whitespace-normal",
              cell: (r) => (
                <div className="grid gap-1">
                  <span className="text-sm">{r.text}</span>
                  <span className="text-xs text-muted-foreground">
                    {r.name}
                    {r.context ? `, ${r.context}` : ""}
                  </span>
                </div>
              ),
            },
            {
              key: "entity", sortKey: "EntityName",
              header: t("Sản phẩm"),
              cell: (r) => (
                <a className="hover:underline" href={`/${r.entitySlug}`} target="_blank" rel="noreferrer">
                  {r.entityName}
                </a>
              ),
            },
            {
              key: "status", sortKey: "Status",
              header: t("Trạng thái"),
              cell: (r) => {
                const meta = REVIEW_STATUS[r.status]
                return <StatusDot tone={meta?.tone ?? "grey"}>{meta?.label ?? r.status}</StatusDot>
              },
            },
            { key: "created", sortKey: "CreatedOn", header: t("Gửi lúc"), className: "text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-px whitespace-nowrap text-right",
              cell: (r) => (
                <div className="flex justify-end gap-1">
                  <Button variant="outline" size="sm" disabled={r.status === "Approved" || change.isPending} onClick={() => change.mutate({ row: r, statusId: REVIEW_STATUS.Approved.id })}>
                    <CheckIcon aria-hidden /> {t("Duyệt")}
                  </Button>
                  <Button variant="ghost" size="sm" disabled={r.status === "NotApproved" || change.isPending} onClick={() => change.mutate({ row: r, statusId: REVIEW_STATUS.NotApproved.id })}>
                    <XIcon aria-hidden /> {t("Từ chối")}
                  </Button>
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

/* =====================================================================
 * Contact messages
 * ===================================================================== */

type ContactRow = { id: number; fullName: string; contactArea: string | null; createdOn: string; content: string }
type ContactDetail = { fullName: string; phoneNumber: string | null; emailAddress: string | null; address: string | null; content: string; contactArea: string | null; createdOn: string }

export function ContactListPage() {
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState("")
  const [open, setOpen] = useState<number | null>(null)
  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true }, () => setPage(1))
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["contacts", page, pageSize, sort, search],
    queryFn: () => fetchGrid<ContactRow>("/api/contacts/grid", { page, pageSize, search: { FullName: search }, sort }),
    placeholderData: keepPreviousData,
  })
  const detail = useQuery({ queryKey: ["contacts", "detail", open], queryFn: () => api<ContactDetail>(`/api/contacts/${open}`), enabled: open !== null })
  const remove = useMutation({
    mutationFn: (r: ContactRow) => api(`/api/contacts/${r.id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá liên hệ"))
      queryClient.invalidateQueries({ queryKey: ["contacts"] })
    },
  })
  const d = detail.data
  return (
    <>
      <PageHeader
        title={t("Liên hệ từ khách")}
        description={t("Tin nhắn gửi qua form liên hệ trên cửa hàng.")}
        actions={
          <Button variant="outline" render={<Link to="/contact-areas" />}>
            {t("Chủ đề liên hệ")}
          </Button>
        }
      />
      <SearchBox
        placeholder={t("Tìm theo tên người gửi…")}
        onSearch={(term) => {
          setPage(1)
          setSearch(term)
        }}
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Liên hệ")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={t("Chưa có liên hệ nào")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            {
              key: "name", sortKey: "FullName",
              header: t("Người gửi"),
              cell: (r) => (
                <Button variant="link" onClick={() => setOpen(r.id)}>
                  {r.fullName}
                </Button>
              ),
            },
            { key: "area", sortKey: "ContactArea.Name", header: t("Chủ đề"), cell: (r) => r.contactArea ?? "—" },
            { key: "content", header: t("Nội dung"), className: "max-w-md truncate text-muted-foreground", cell: (r) => r.content },
            { key: "created", sortKey: "CreatedOn", header: t("Gửi lúc"), className: "text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-px text-right",
              cell: (r) => (
                <ConfirmAction
                  trigger={
                    <Button variant="ghost" size="icon-sm" aria-label={t("Xoá liên hệ của {0}", [r.fullName])} className="text-destructive hover:text-destructive">
                      <Trash2Icon />
                    </Button>
                  }
                  title={t("Xoá liên hệ này?")}
                  description={t("Tin nhắn sẽ bị xoá vĩnh viễn.")}
                  confirmLabel={t("Xoá")}
                  onConfirm={() => remove.mutateAsync(r)}
                />
              ),
            },
          ]}
        />
      )}
      <Dialog open={open !== null} onOpenChange={(o) => !o && setOpen(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader className={dialogHeaderBar}>
            <DialogTitle>{d?.fullName ?? t("Liên hệ")}</DialogTitle>
            <DialogDescription>{d ? t("{0}, gửi lúc {1}", [d.contactArea ?? "Không chủ đề", formatDateTime(d.createdOn)]) : t("Đang tải…")}</DialogDescription>
          </DialogHeader>
          {d ? (
            <div className="grid gap-3 text-sm">
              <dl className="grid gap-1">
                {d.emailAddress ? (
                  <div className="flex gap-2">
                    <dt className="w-24 text-muted-foreground">Email</dt>
                    <dd>
                      <a className="text-primary hover:underline" href={`mailto:${d.emailAddress}`}>
                        {d.emailAddress}
                      </a>
                    </dd>
                  </div>
                ) : null}
                {d.phoneNumber ? (
                  <div className="flex gap-2">
                    <dt className="w-24 text-muted-foreground">{t("Điện thoại")}</dt>
                    <dd>{d.phoneNumber}</dd>
                  </div>
                ) : null}
                {d.address ? (
                  <div className="flex gap-2">
                    <dt className="w-24 text-muted-foreground">{t("Địa chỉ")}</dt>
                    <dd>{d.address}</dd>
                  </div>
                ) : null}
              </dl>
              <p className="whitespace-pre-line rounded-lg bg-muted p-3">{d.content}</p>
            </div>
          ) : (
            <Skeleton className="h-32 w-full" />
          )}
          <DialogFooter>
            <DialogClose render={<Button variant="outline" />}>{t("Đóng")}</DialogClose>
            {d?.emailAddress ? (
              <Button render={<a href={`mailto:${d.emailAddress}`} />}>
                <MailIcon aria-hidden /> {t("Trả lời qua email")}
              </Button>
            ) : null}
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  )
}

/* =====================================================================
 * Widgets (home page blocks)
 * ===================================================================== */

type WidgetRow = { id: number; name: string; widgetType: string; widgetZone: string; editUrl: string; publishStart: string | null; publishEnd: string | null; displayOrder: number }

/** Widget type id (from /api/widgets) -> API path and Vietnamese label. */
const WIDGET_TYPES: Record<string, { api: string; label: string; description: string; legacyEdit: string; multipart?: boolean }> = {
  HeroWidget: { api: "/api/hero-widgets", label: t("Banner đầu trang (hero)"), description: t("Tiêu đề lớn, mô tả, ảnh và nút ở đầu trang chủ, thay cho hero có sẵn của giao diện."), legacyEdit: "widget-hero-edit", multipart: true },
  CarouselWidget: { api: "/api/carousel-widgets", label: t("Băng ảnh quảng cáo"), description: t("Nhiều ảnh lớn có tiêu đề và nút bấm."), legacyEdit: "widget-carousel-edit", multipart: true },
  ProductWidget: { api: "/api/product-widgets", label: t("Danh sách sản phẩm tự động"), description: t("Sản phẩm mới, bán chạy hoặc đang giảm giá, có thể lọc theo danh mục."), legacyEdit: "widget-product-edit" },
  SimpleProductWidget: { api: "/api/simple-product-widgets", label: t("Sản phẩm chọn tay"), description: t("Danh sách sản phẩm bạn tự chọn."), legacyEdit: "widget-simple-product-edit" },
  CategoryWidget: { api: "/api/category-widgets", label: t("Danh mục nổi bật"), description: t("Ảnh lớn dẫn tới một danh mục."), legacyEdit: "widget-category-edit" },
  HtmlWidget: { api: "/api/html-widgets", label: t("Khối nội dung"), description: t("Nội dung tự soạn bằng trình soạn thảo."), legacyEdit: "widget-html-edit" },
  RecentlyViewedWidget: { api: "/api/recently-viewed-widgets", label: t("Sản phẩm vừa xem"), description: t("Các sản phẩm khách vừa xem."), legacyEdit: "widget-recently-viewed-edit" },
  SpaceBarWidget: { api: "/api/spacebar-widgets", label: t("Dải cam kết"), description: t("Hàng biểu tượng kèm tiêu đề ngắn, ví dụ giao nhanh, đổi trả."), legacyEdit: "widget-spacebar-edit", multipart: true },
}
const typeFromEditUrl = (url: string) => Object.entries(WIDGET_TYPES).find(([, t]) => t.legacyEdit === url)?.[0]

const ZONE_LABEL: Record<string, string> = { "Home Featured": t("Đầu trang chủ"), "Home Main Content": t("Giữa trang chủ"), "Home After Main Content": t("Cuối trang chủ") }

export function WidgetListPage() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [picking, setPicking] = useState(false)
  const query = useQuery({ queryKey: ["widgets"], queryFn: () => api<WidgetRow[]>("/api/widget-instances") })
  const remove = useMutation({
    mutationFn: (w: WidgetRow) => api(`/api/widget-instances/${w.id}`, { method: "DELETE" }),
    onSuccess: (_, w) => {
      toast.success(t("Đã xoá “{0}”", [w.name]))
      queryClient.invalidateQueries({ queryKey: ["widgets"] })
    },
  })
  const zoneRank = (zone: string) => Object.keys(ZONE_LABEL).indexOf(zone) + 1 || 99
  const rows = useMemo(() => [...(query.data ?? [])].sort((a, b) => zoneRank(a.widgetZone) - zoneRank(b.widgetZone) || a.displayOrder - b.displayOrder), [query.data])
  return (
    <>
      <PageHeader
        title={t("Khối trang chủ (widget)")}
        description={t("Các khối hiển thị trên trang chủ cửa hàng, sắp theo vị trí và thứ tự.")}
        actions={
          <Button onClick={() => setPicking(true)}>
            <PlusIcon aria-hidden /> {t("Thêm khối")}
          </Button>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Widget"
          rows={rows}
          isLoading={query.isLoading}
          getRowKey={(w) => w.id}
          rowHref={(w) => {
            const type = typeFromEditUrl(w.editUrl)
            return type ? `/widgets/${type}/${w.id}` : undefined
          }}
          empty={<EmptyState title={t("Trang chủ chưa có khối nào")} action={<Button onClick={() => setPicking(true)}>{t("Thêm khối")}</Button>} />}
          columns={[
            {
              key: "name", sortValue: (w) => w.name,
              header: t("Tên"),
              cell: (w) => {
                const type = typeFromEditUrl(w.editUrl)
                return type ? (
                  <Link className="font-medium hover:underline" to={`/widgets/${type}/${w.id}`}>
                    {w.name}
                  </Link>
                ) : (
                  <span className="font-medium">{w.name}</span>
                )
              },
            },
            { key: "type", sortValue: (w) => WIDGET_TYPES[typeFromEditUrl(w.editUrl) ?? ""]?.label ?? w.widgetType, header: t("Loại"), cell: (w) => WIDGET_TYPES[typeFromEditUrl(w.editUrl) ?? ""]?.label ?? w.widgetType },
            { key: "zone", sortValue: (w) => ZONE_LABEL[w.widgetZone] ?? w.widgetZone, header: t("Vị trí"), cell: (w) => ZONE_LABEL[w.widgetZone] ?? w.widgetZone },
            { key: "order", sortValue: (w) => w.displayOrder, header: t("Thứ tự"), className: "text-right", cell: (w) => w.displayOrder },
            {
              key: "publish",
              header: t("Hiển thị"),
              cell: (w) => {
                const now = Date.now()
                const live = w.publishStart && new Date(w.publishStart).getTime() <= now && (!w.publishEnd || new Date(w.publishEnd).getTime() > now)
                return live ? <StatusDot tone="green">{t("Đang hiện")}</StatusDot> : w.publishStart ? <StatusDot tone="amber">{t("Hết hạn hoặc chưa tới giờ")}</StatusDot> : <StatusDot tone="grey">{t("Bản nháp")}</StatusDot>
              },
            },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (w) => {
                const type = typeFromEditUrl(w.editUrl)
                return (
                  <div className="flex justify-end gap-1">
                    {type ? (
                      <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [w.name])} onClick={() => navigate(`/widgets/${type}/${w.id}`)}>
                        <PencilIcon />
                      </Button>
                    ) : null}
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [w.name])} className="text-destructive hover:text-destructive">
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá “{0}”?", [w.name])}
                      description={t("Khối sẽ biến mất khỏi trang chủ.")}
                      confirmLabel={t("Xoá")}
                      onConfirm={() => remove.mutateAsync(w)}
                    />
                  </div>
                )
              },
            },
          ]}
        />
      )}
      <Dialog open={picking} onOpenChange={setPicking}>
        <DialogContent className="sm:max-w-xl">
          <DialogHeader className={dialogHeaderBar}>
            <DialogTitle>{t("Chọn loại khối")}</DialogTitle>
            <DialogDescription>{t("Mỗi loại hiển thị một kiểu nội dung trên trang chủ.")}</DialogDescription>
          </DialogHeader>
          <ul className="grid gap-2 sm:grid-cols-2">
            {Object.entries(WIDGET_TYPES).map(([id, t]) => (
              <li key={id}>
                <Item variant="outline" className="h-full" render={<Link to={`/widgets/${id}/new`} />}>
                  <ItemContent>
                    <ItemTitle>{t.label}</ItemTitle>
                    <ItemDescription>{t.description}</ItemDescription>
                  </ItemContent>
                </Item>
              </li>
            ))}
          </ul>
          <DialogFooter>
            <DialogClose render={<Button variant="outline" />}>{t("Đóng")}</DialogClose>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  )
}

type CarouselItem = { image: string | null; imageUrl: string | null; caption: string; subCaption: string; linkText: string; targetUrl: string; uploadImage?: File | null }
type SpaceBarItem = { iconHtml: string; title: string; description: string; image: string | null; imageUrl: string | null; uploadImage?: File | null }
type HeroButton = { text: string; url: string }

type WidgetForm = {
  id: number
  name: string
  widgetZoneId: number | null
  publishStart: string | null
  publishEnd: string | null
  displayOrder: number
  // per type
  items?: (CarouselItem | SpaceBarItem)[]
  htmlContent?: string
  itemCount?: number
  setting?: { numberOfProducts?: number; categoryId?: number | null; orderBy?: string; featuredOnly?: boolean; products?: ProductLink[] }
  settings?: { categoryId: number | null }
  // HeroWidget
  kicker?: string | null
  title?: string | null
  description?: string | null
  image?: string | null
  imageUrl?: string | null
  uploadImage?: File | null
  removeImage?: boolean
  buttons?: HeroButton[]
}

function defaultsFor(type: string): WidgetForm {
  const base: WidgetForm = { id: 0, name: "", widgetZoneId: null, publishStart: new Date().toISOString(), publishEnd: null, displayOrder: 0 }
  switch (type) {
    case "HeroWidget":
      return { ...base, kicker: "", title: "", description: "", image: null, imageUrl: null, removeImage: false, buttons: [{ text: "", url: "" }] }
    case "CarouselWidget":
      return { ...base, items: [] }
    case "SpaceBarWidget":
      return { ...base, items: [] }
    case "HtmlWidget":
      return { ...base, htmlContent: "" }
    case "RecentlyViewedWidget":
      return { ...base, itemCount: 4 }
    case "ProductWidget":
      return { ...base, setting: { numberOfProducts: 8, categoryId: null, orderBy: "Newest", featuredOnly: false } }
    case "SimpleProductWidget":
      return { ...base, setting: { products: [] } }
    case "CategoryWidget":
      return { ...base, settings: { categoryId: null } }
    default:
      return base
  }
}

function ImageSlot({ url, file, onPick, label }: { url: string | null; file?: File | null; onPick: (f: File) => void; label: string }) {
  const preview = useMemo(() => (file ? URL.createObjectURL(file) : null), [file])
  useEffect(() => () => {
    if (preview) URL.revokeObjectURL(preview)
  }, [preview])
  const id = useMemo(() => `img-${Math.random().toString(36).slice(2)}`, [])
  const src = preview ?? url
  return (
    <label htmlFor={id} className="grid aspect-video w-40 shrink-0 cursor-pointer place-items-center overflow-hidden rounded-lg border border-dashed bg-muted/40 hover:border-primary">
      {src ? <img src={src} alt="" className="size-full object-cover" /> : <span className="flex flex-col items-center gap-1 text-xs text-muted-foreground"><ImagePlusIcon className="size-5" aria-hidden /> {t("Chọn ảnh")}</span>}
      <span className="sr-only">{label}</span>
      <input id={id} type="file" accept="image/png,image/jpeg,image/gif,image/webp" className="sr-only" onChange={(e) => e.target.files?.[0] && onPick(e.target.files[0])} />
    </label>
  )
}

export function WidgetFormPage() {
  const { type = "", id } = useParams()
  const spec = WIDGET_TYPES[type]
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const zones = useQuery({ queryKey: ["widget-zones"], queryFn: () => api<{ id: number; name: string }[]>("/api/widget-zones") })
  const categories = useQuery({ queryKey: ["categories"], queryFn: () => api<{ id: number; name: string }[]>("/api/categories"), enabled: type === "ProductWidget" || type === "CategoryWidget" })
  const orderBys = useQuery({ queryKey: ["widget-orderby"], queryFn: () => api<{ id: string; name: string }[]>("/api/product-widgets/available-orderby"), enabled: type === "ProductWidget" })
  const detail = useQuery({ queryKey: ["widgets", type, id], queryFn: () => api<WidgetForm>(`${spec.api}/${id}`), enabled: !!spec && !isNew })
  const [form, setForm] = useState<WidgetForm>(() => defaultsFor(type))
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) setForm({ ...defaultsFor(type), ...detail.data })
  }, [detail.data, type])
  useEffect(() => {
    if (isNew && form.widgetZoneId === null && zones.data?.length) setForm((f) => ({ ...f, widgetZoneId: zones.data![type === "CarouselWidget" || type === "HeroWidget" ? 0 : Math.min(1, zones.data!.length - 1)].id }))
  }, [zones.data, isNew, form.widgetZoneId, type])

  const set = <K extends keyof WidgetForm>(key: K, value: WidgetForm[K]) => setForm((f) => ({ ...f, [key]: value }))
  const setItem = (index: number, patch: Partial<CarouselItem & SpaceBarItem>) => set("items", (form.items ?? []).map((it, i) => (i === index ? { ...it, ...patch } : it)) as WidgetForm["items"])

  const save = useMutation({
    mutationFn: () => {
      const body = { ...form, numberOfItems: form.items?.length ?? 0 }
      const url = isNew ? spec.api : `${spec.api}/${id}`
      const method = isNew ? "POST" : "PUT"
      return spec.multipart ? api(url, { method, form: toFormData(body as Record<string, unknown>) }) : api(url, { method, json: body })
    },
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm khối “{0}”", [form.name]) : t("Đã lưu khối “{0}”", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["widgets"] })
      close()
    },
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tên khối.")
    if (!form.widgetZoneId) next.widgetZoneId = t("Chọn vị trí.")
    if (type === "CarouselWidget") {
      if (!form.items?.length) next.items = t("Thêm ít nhất một ảnh.")
      else if ((form.items as CarouselItem[]).some((it) => !it.image && !it.uploadImage)) next.items = t("Mỗi mục cần có ảnh.")
    }
    if (type === "HeroWidget") {
      if (!form.title?.trim()) next.title = t("Nhập tiêu đề.")
      if ((form.buttons ?? []).some((b) => !!b.text.trim() !== !!b.url.trim())) next.buttons = t("Mỗi nút cần cả chữ và đường dẫn.")
    }
    if (type === "CategoryWidget" && !form.settings?.categoryId) next.category = t("Chọn danh mục.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }

  if (!spec) return <DialogLoading title={t("Không tìm thấy khối")} error={new Error(t("Loại khối không tồn tại."))} />
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa khối trang chủ")} error={detail.error} />

  let body: ReactNode = null
  if (type === "HeroWidget") {
    const buttons = form.buttons ?? []
    const setButton = (index: number, patch: Partial<HeroButton>) => set("buttons", buttons.map((b, i) => (i === index ? { ...b, ...patch } : b)))
    body = (
      <>
        <Section title={t("Nội dung")} description={t("Chữ hiển thị trên trang chủ. Dịch sang ngôn ngữ khác trong “Dịch giao diện”.")}>
          <Field label={t("Dòng nhỏ phía trên")} htmlFor="h-kicker" hint={t("Ví dụ tên cửa hàng hoặc mùa. Có thể để trống.")}>
            <Input id="h-kicker" value={form.kicker ?? ""} onChange={(e) => set("kicker", e.target.value)} />
          </Field>
          <Field label={t("Tiêu đề")} htmlFor="h-title" required error={errors.title}>
            <Input id="h-title" value={form.title ?? ""} onChange={(e) => set("title", e.target.value)} />
          </Field>
          <Field label={t("Mô tả")} htmlFor="h-desc">
            <Textarea id="h-desc" rows={3} value={form.description ?? ""} onChange={(e) => set("description", e.target.value)} />
          </Field>
        </Section>
        <Section title={t("Ảnh")} description={t("Ảnh ngang tỉ lệ khoảng 4:3 hiển thị đẹp nhất. Không có ảnh thì phần chữ chiếm cả chiều ngang.")}>
          <div className="flex flex-wrap items-end gap-3">
            <ImageSlot
              url={form.removeImage ? null : form.imageUrl ?? null}
              file={form.uploadImage}
              label={t("Ảnh banner")}
              onPick={(f) => setForm((prev) => ({ ...prev, uploadImage: f, removeImage: false }))}
            />
            {form.uploadImage || (form.imageUrl && !form.removeImage) ? (
              <Button type="button" variant="outline" size="sm" onClick={() => setForm((prev) => ({ ...prev, uploadImage: null, removeImage: !!prev.imageUrl }))}>
                <Trash2Icon aria-hidden /> {t("Bỏ ảnh")}
              </Button>
            ) : null}
          </div>
        </Section>
        <Section title={t("Nút bấm")} description={t("Nút đầu tiên là nút chính. Đường dẫn trong cửa hàng viết dạng /thoi-trang-nu hoặc /search?query=.")}>
          {buttons.map((b, index) => (
            <div key={index} className="flex flex-wrap items-start gap-3 rounded-lg border p-3">
              <div className="grid min-w-64 flex-1 gap-3 sm:grid-cols-2">
                <Field label={t("Chữ trên nút")} htmlFor={`h-btn-text-${index}`}>
                  <Input id={`h-btn-text-${index}`} value={b.text} onChange={(e) => setButton(index, { text: e.target.value })} />
                </Field>
                <Field label={t("Đường dẫn khi bấm")} htmlFor={`h-btn-url-${index}`}>
                  <Input id={`h-btn-url-${index}`} placeholder="/search?query=" value={b.url} onChange={(e) => setButton(index, { url: e.target.value })} />
                </Field>
              </div>
              <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive" aria-label={t("Xoá nút {0}", [index + 1])} onClick={() => set("buttons", buttons.filter((_, i) => i !== index))}>
                <Trash2Icon />
              </Button>
            </div>
          ))}
          {errors.buttons ? <FieldError>{errors.buttons}</FieldError> : null}
          {buttons.length < 3 ? (
            <div>
              <Button type="button" variant="outline" size="sm" onClick={() => set("buttons", [...buttons, { text: "", url: "" }])}>
                <PlusIcon aria-hidden /> {t("Thêm nút")}
              </Button>
            </div>
          ) : null}
        </Section>
      </>
    )
  } else if (type === "CarouselWidget") {
    const items = (form.items ?? []) as CarouselItem[]
    body = (
      <Section title={t("Ảnh trong băng")} description={t("Ảnh ngang tỉ lệ khoảng 16:9 hiển thị đẹp nhất.")}>
        {items.map((it, index) => (
          <div key={index} className="flex flex-wrap gap-4 rounded-lg border p-3">
            <ImageSlot url={it.imageUrl} file={it.uploadImage} label={t("Ảnh mục {0}", [index + 1])} onPick={(f) => setItem(index, { uploadImage: f })} />
            <div className="grid min-w-64 flex-1 gap-3 sm:grid-cols-2">
              <Field label={t("Tiêu đề")} htmlFor={`c-cap-${index}`}>
                <Input id={`c-cap-${index}`} value={it.caption ?? ""} onChange={(e) => setItem(index, { caption: e.target.value })} />
              </Field>
              <Field label={t("Dòng phụ")} htmlFor={`c-sub-${index}`}>
                <Input id={`c-sub-${index}`} value={it.subCaption ?? ""} onChange={(e) => setItem(index, { subCaption: e.target.value })} />
              </Field>
              <Field label={t("Chữ trên nút")} htmlFor={`c-link-${index}`}>
                <Input id={`c-link-${index}`} value={it.linkText ?? ""} onChange={(e) => setItem(index, { linkText: e.target.value })} />
              </Field>
              <Field label={t("Đường dẫn khi bấm")} htmlFor={`c-url-${index}`}>
                <Input id={`c-url-${index}`} placeholder="/trai-cay" value={it.targetUrl ?? ""} onChange={(e) => setItem(index, { targetUrl: e.target.value })} />
              </Field>
            </div>
            <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive" aria-label={t("Xoá mục {0}", [index + 1])} onClick={() => set("items", items.filter((_, i) => i !== index))}>
              <Trash2Icon />
            </Button>
          </div>
        ))}
        {errors.items ? <FieldError>{errors.items}</FieldError> : null}
        <div>
          <Button type="button" variant="outline" size="sm" onClick={() => set("items", [...items, { image: null, imageUrl: null, caption: "", subCaption: "", linkText: "", targetUrl: "" }])}>
            <PlusIcon aria-hidden /> {t("Thêm ảnh")}
          </Button>
        </div>
      </Section>
    )
  } else if (type === "SpaceBarWidget") {
    const items = (form.items ?? []) as SpaceBarItem[]
    body = (
      <Section title={t("Các mục")} description={t("Mỗi mục gồm biểu tượng (ảnh nhỏ hoặc mã biểu tượng), tiêu đề và mô tả ngắn.")}>
        {items.map((it, index) => (
          <div key={index} className="flex flex-wrap gap-4 rounded-lg border p-3">
            <ImageSlot url={it.imageUrl} file={it.uploadImage} label={t("Ảnh mục {0}", [index + 1])} onPick={(f) => setItem(index, { uploadImage: f })} />
            <div className="grid min-w-64 flex-1 gap-3 sm:grid-cols-2">
              <Field label={t("Tiêu đề")} htmlFor={`s-title-${index}`}>
                <Input id={`s-title-${index}`} value={it.title ?? ""} onChange={(e) => setItem(index, { title: e.target.value })} />
              </Field>
              <Field label={t("Mã biểu tượng (HTML)")} htmlFor={`s-icon-${index}`} hint={t("Ví dụ <i class=\"fa fa-truck\"></i>")}>
                <Input id={`s-icon-${index}`} className="font-mono text-xs" value={it.iconHtml ?? ""} onChange={(e) => setItem(index, { iconHtml: e.target.value })} />
              </Field>
              <Field label={t("Mô tả")} htmlFor={`s-desc-${index}`} className="sm:col-span-2">
                <Input id={`s-desc-${index}`} value={it.description ?? ""} onChange={(e) => setItem(index, { description: e.target.value })} />
              </Field>
            </div>
            <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive" aria-label={t("Xoá mục {0}", [index + 1])} onClick={() => set("items", items.filter((_, i) => i !== index))}>
              <Trash2Icon />
            </Button>
          </div>
        ))}
        <div>
          <Button type="button" variant="outline" size="sm" onClick={() => set("items", [...items, { iconHtml: "", title: "", description: "", image: null, imageUrl: null }])}>
            <PlusIcon aria-hidden /> {t("Thêm mục")}
          </Button>
        </div>
      </Section>
    )
  } else if (type === "HtmlWidget") {
    body = (
      <Section title={t("Nội dung")}>
        <RichTextEditor id="w-html" minHeight="16rem" value={form.htmlContent ?? ""} onChange={(v) => set("htmlContent", v)} />
      </Section>
    )
  } else if (type === "RecentlyViewedWidget") {
    body = (
      <Section title={t("Cài đặt")}>
        <Field label={t("Số sản phẩm hiển thị")} htmlFor="w-count">
          <Input id="w-count" type="number" min={1} max={24} className="w-32" value={form.itemCount ?? 4} onChange={(e) => set("itemCount", Number(e.target.value))} />
        </Field>
      </Section>
    )
  } else if (type === "ProductWidget") {
    const s = form.setting ?? {}
    body = (
      <Section title={t("Cách chọn sản phẩm")}>
        <Field label={t("Số sản phẩm")} htmlFor="w-num">
          <Input id="w-num" type="number" min={1} max={48} value={s.numberOfProducts ?? 8} onChange={(e) => set("setting", { ...s, numberOfProducts: Number(e.target.value) })} />
        </Field>
        <Field label={t("Sắp xếp theo")} htmlFor="w-order">
          <SelectInput
            id="w-order"
            className="w-full"
            value={s.orderBy ?? "Newest"}
            onValueChange={(value) => set("setting", { ...s, orderBy: value })}
            options={(orderBys.data ?? [{ id: "Newest", name: "Newest" }]).map((o) => ({
              value: o.id,
              label: { Newest: t("Mới nhất"), BestSelling: t("Bán chạy"), Discount: t("Đang giảm giá") }[o.id] ?? o.name,
            }))}
          />
        </Field>
        <Field label={t("Chỉ trong danh mục")} htmlFor="w-cat">
          <SelectInput
            id="w-cat"
            className="w-full"
            value={s.categoryId}
            onValueChange={(value) => set("setting", { ...s, categoryId: value ? Number(value) : null })}
            clearLabel={t("Tất cả danh mục")}
            options={(categories.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
          />
        </Field>
        <SwitchField id="w-featured" label={t("Chỉ sản phẩm nổi bật")} checked={!!s.featuredOnly} onCheckedChange={(v) => set("setting", { ...s, featuredOnly: v })} />
      </Section>
    )
  } else if (type === "SimpleProductWidget") {
    const s = form.setting ?? {}
    body = (
      <Section title={t("Sản phẩm")}>
        <ProductPicker label={t("Tìm sản phẩm cho khối")} value={s.products ?? []} onChange={(products) => set("setting", { ...s, products })} />
      </Section>
    )
  } else if (type === "CategoryWidget") {
    body = (
      <Section title={t("Danh mục")}>
        <Field label={t("Danh mục hiển thị")} htmlFor="w-category" required error={errors.category}>
          <SelectInput
            id="w-category"
            className="w-full"
            value={form.settings?.categoryId}
            onValueChange={(value) => set("settings", { categoryId: value ? Number(value) : null })}
            placeholder={t("— Chọn danh mục —")}
            options={(categories.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
          />
        </Field>
      </Section>
    )
  }

  return (
    <DialogForm
      title={isNew ? t("Thêm {0}", [spec.label.toLowerCase()]) : form.name}
      description={spec.description}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Thêm khối") : t("Lưu thay đổi")}
      extra={
        isNew ? undefined : (
          <Button variant="outline" render={<Link to={`/translations/widget/${id}?back=${encodeURIComponent(`/widgets/${type}/${id}`)}`} />}>
            <LanguagesIcon aria-hidden /> {t("Bản dịch")}
          </Button>
        )
      }
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="grid min-w-0 content-start gap-6">{body}</div>
        <Section title={t("Hiển thị")} className="content-start">
          <Field label={t("Tên khối")} htmlFor="w-name" required error={errors.name} hint={t("Hiện làm tiêu đề với khối sản phẩm và danh mục.")}>
            <Input id="w-name" value={form.name} onChange={(e) => set("name", e.target.value)} />
          </Field>
          <Field label={t("Vị trí")} htmlFor="w-zone" required error={errors.widgetZoneId}>
            <SelectInput
              id="w-zone"
              className="w-full"
              value={form.widgetZoneId}
              onValueChange={(value) => set("widgetZoneId", value ? Number(value) : null)}
              placeholder={t("— Chọn vị trí —")}
              options={(zones.data ?? []).map((z) => ({ value: z.id, label: ZONE_LABEL[z.name] ?? z.name }))}
            />
          </Field>
          <Field label={t("Thứ tự")} htmlFor="w-order-n" hint={t("Số nhỏ hiện trước trong cùng vị trí.")}>
            <Input id="w-order-n" type="number" value={form.displayOrder} onChange={(e) => set("displayOrder", Number(e.target.value))} />
          </Field>
          <Field label={t("Bắt đầu hiện")} htmlFor="w-start" hint={t("Để trống để lưu nháp.")}>
            <Input id="w-start" type="datetime-local" value={toLocalInput(form.publishStart)} onChange={(e) => set("publishStart", fromLocalInput(e.target.value))} />
          </Field>
          <Field label={t("Ngừng hiện")} htmlFor="w-end">
            <Input id="w-end" type="datetime-local" value={toLocalInput(form.publishEnd)} onChange={(e) => set("publishEnd", fromLocalInput(e.target.value))} />
          </Field>
        </Section>
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * Menus (storefront footer menus)
 * ===================================================================== */

type MenuItem = { id: number; parentId: number | null; entityId: number | null; name: string; customLink: string | null; displayOrder: number }
type Menu = { id: number; name: string; isPublished: boolean; isSystem?: boolean; items: MenuItem[] }
type Entity = { id: number; name: string; slug: string; entityTypeId: string }

const ENTITY_LABEL: Record<string, string> = { Category: t("Danh mục"), Page: t("Trang nội dung"), Brand: t("Thương hiệu"), NewsCategory: t("Chuyên mục tin") }

export function MenuListPage() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const query = useQuery({ queryKey: ["menus"], queryFn: () => api<Menu[]>("/api/menus") })
  const [name, setName] = useState("")
  const create = useMutation({
    mutationFn: () => api<{ id: number }>("/api/menus", { method: "POST", json: { name, isPublished: true, items: [] } }),
    onSuccess: () => {
      toast.success(t("Đã tạo menu “{0}”", [name]))
      setName("")
      queryClient.invalidateQueries({ queryKey: ["menus"] })
    },
  })
  const remove = useMutation({
    mutationFn: (m: Menu) => api(`/api/menus/${m.id}`, { method: "DELETE" }),
    onSuccess: (_, m) => {
      toast.success(t("Đã xoá menu “{0}”", [m.name]))
      queryClient.invalidateQueries({ queryKey: ["menus"] })
    },
  })
  return (
    <>
      <PageHeader title="Menu" description={t("Menu ở chân trang cửa hàng. Menu hệ thống không xoá được nhưng sửa được các mục.")} />
      <form
        className="mb-4 flex flex-wrap gap-2"
        onSubmit={(e) => {
          e.preventDefault()
          if (name.trim()) create.mutate()
        }}
      >
        <Input aria-label={t("Tên menu mới")} placeholder={t("Tên menu mới…")} className="max-w-xs" value={name} onChange={(e) => setName(e.target.value)} />
        <Button type="submit" disabled={!name.trim() || create.isPending}>
          <PlusIcon aria-hidden /> {t("Tạo menu")}
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Menu"
          rows={query.data}
          isLoading={query.isLoading}
          getRowKey={(m) => m.id}
          rowHref={(m) => `/menus/${m.id}`}
          empty={<EmptyState title={t("Chưa có menu nào")} />}
          columns={[
            { key: "name", sortValue: (m) => m.name, header: t("Tên"), cell: (m) => <Link className="font-medium hover:underline" to={`/menus/${m.id}`}>{m.name}</Link> },
            { key: "pub", sortValue: (m) => m.isPublished, header: t("Trạng thái"), cell: (m) => <FlagDot on={m.isPublished} onLabel={t("Đang hiện")} offLabel={t("Đang ẩn")} /> },
            { key: "sys", sortValue: (m) => m.isSystem, header: t("Loại"), cell: (m) => (m.isSystem ? t("Hệ thống") : t("Tự tạo")) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (m) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [m.name])} onClick={() => navigate(`/menus/${m.id}`)}>
                    <PencilIcon />
                  </Button>
                  {m.isSystem ? null : (
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [m.name])} className="text-destructive hover:text-destructive">
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá menu “{0}”?", [m.name])}
                      description={t("Mọi mục trong menu cũng bị xoá.")}
                      confirmLabel={t("Xoá")}
                      onConfirm={() => remove.mutateAsync(m)}
                    />
                  )}
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

export function MenuFormPage() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["menus", id], queryFn: () => api<Menu>(`/api/menus/${id}`) })
  const entityTypes = useQuery({ queryKey: ["entity-types-menuable"], queryFn: () => api<{ id: string; name: string }[]>("/api/entity-types/menuable") })
  const [menu, setMenu] = useState<Menu | null>(null)
  const [addType, setAddType] = useState("Category")
  const [picked, setPicked] = useState<number[]>([])
  const [custom, setCustom] = useState({ name: "", link: "" })
  const entities = useQuery({
    queryKey: ["entities", addType],
    queryFn: () => api<Entity[]>(`/api/entities?entityTypeId=${addType}`),
    enabled: addType !== "custom",
  })
  const allEntities = useQuery({ queryKey: ["entities", "all"], queryFn: () => api<Entity[]>("/api/entities") })
  useEffect(() => {
    if (detail.data) setMenu(detail.data)
  }, [detail.data])

  const save = useMutation({
    mutationFn: () => api(`/api/menus/${id}`, { method: "PUT", json: menu }),
    onSuccess: () => {
      toast.success(t("Đã lưu menu"))
      queryClient.invalidateQueries({ queryKey: ["menus"] })
      close()
    },
  })
  const addItems = useMutation({
    mutationFn: (items: Omit<MenuItem, "id">[]) => api<MenuItem[]>(`/api/menus/${id}/add-items`, { method: "POST", json: items }),
    onSuccess: (added) => {
      setMenu((m) => (m ? { ...m, items: [...m.items, ...added.map((a, i) => ({ ...a, parentId: null, displayOrder: m.items.length + i }))] } : m))
      setPicked([])
      setCustom({ name: "", link: "" })
      toast.success(t("Đã thêm {0} mục", [added.length]))
    },
  })

  if (!menu) return <DialogLoading title={t("Sửa menu")} error={detail.error} />

  const updateItem = (itemId: number, patch: Partial<MenuItem>) => setMenu({ ...menu, items: menu.items.map((i) => (i.id === itemId ? { ...i, ...patch } : i)) })
  const roots = menu.items.filter((i) => !i.parentId).sort((a, b) => a.displayOrder - b.displayOrder)
  const childrenOf = (pid: number) => menu.items.filter((i) => i.parentId === pid).sort((a, b) => a.displayOrder - b.displayOrder)
  const entityName = (entityId: number | null) => {
    const e = allEntities.data?.find((x) => x.id === entityId)
    return e ? `${ENTITY_LABEL[e.entityTypeId] ?? e.entityTypeId}: ${e.name} (/${e.slug})` : t("Mục đã liên kết")
  }

  const row = (item: MenuItem, depth: number) => (
    <li key={item.id} className="grid gap-2 rounded-lg border p-3 sm:grid-cols-[minmax(0,1fr)_12rem_6rem_auto]" style={{ marginLeft: depth * 24 }}>
      <div className="grid gap-1">
        {/* Linked items always show the linked category/page name on the storefront, so only custom links are renamable. */}
        <Input
          aria-label={t("Tên hiển thị")}
          value={item.name}
          readOnly={!!item.entityId}
          title={item.entityId ? t("Tên lấy theo mục được liên kết. Đổi tên ở danh mục hoặc trang đó.") : undefined}
          className={item.entityId ? "bg-muted/50" : undefined}
          onChange={(e) => updateItem(item.id, { name: e.target.value })}
        />
        {item.entityId ? (
          <span className="text-xs text-muted-foreground">{entityName(item.entityId)}{t(". Tên đổi theo mục này.")}</span>
        ) : (
          <Input aria-label={t("Đường dẫn")} placeholder={t("https://… hoặc /duong-dan")} value={item.customLink ?? ""} onChange={(e) => updateItem(item.id, { customLink: e.target.value })} />
        )}
      </div>
      <SelectInput
        className="w-full"
        aria-label={t("Mục cha")}
        value={item.parentId}
        onValueChange={(value) => updateItem(item.id, { parentId: value ? Number(value) : null })}
        clearLabel={t("Cấp đầu")}
        options={roots.filter((r) => r.id !== item.id).map((r) => ({ value: r.id, label: `${t("Nằm trong:")} ${r.name}` }))}
      />
      <Input aria-label={t("Thứ tự")} type="number" value={item.displayOrder} onChange={(e) => updateItem(item.id, { displayOrder: Number(e.target.value) })} />
      {item.entityId === null && item.id > 0 ? (
        // Custom links are translated per menu item; linked items use their page/category translation.
        <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Dịch mục {0}", [item.name])} render={<Link to={`/translations/menu-item/${item.id}?back=${encodeURIComponent(`/menus/${id}`)}`} />}>
          <LanguagesIcon />
        </Button>
      ) : null}
      <Button
        type="button"
        variant="ghost"
        size="icon-sm"
        className="text-destructive hover:text-destructive"
        aria-label={t("Xoá mục {0}", [item.name])}
        onClick={() => setMenu({ ...menu, items: menu.items.filter((i) => i.id !== item.id && i.parentId !== item.id) })}
      >
        <Trash2Icon />
      </Button>
    </li>
  )

  return (
    <DialogForm
      title={menu.name}
      description={t("Sửa tên, thứ tự, mục cha rồi bấm lưu. Mục mới được thêm ngay vào menu.")}
      onSubmit={(e) => {
        e.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu menu")}
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title="Menu">
            <Field label={t("Tên menu")} htmlFor="m-name">
              <Input id="m-name" value={menu.name} onChange={(e) => setMenu({ ...menu, name: e.target.value })} />
            </Field>
            <SwitchField id="m-pub" label={t("Hiện trên cửa hàng")} checked={menu.isPublished} onCheckedChange={(v) => setMenu({ ...menu, isPublished: v })} />
          </Section>
          <Section title={t("Các mục")}>
            {menu.items.length ? (
              <ul className="grid gap-2">{roots.flatMap((r) => [row(r, 0), ...childrenOf(r.id).map((c) => row(c, 1))])}</ul>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Menu chưa có mục nào. Thêm ở khung bên phải.")}</p>
            )}
          </Section>
        </div>
        <Section title={t("Thêm mục")} className="content-start">
          <Field label={t("Loại")} htmlFor="m-type">
            <SelectInput
              id="m-type"
              className="w-full"
              value={addType}
              onValueChange={(value) => {
                setAddType(value)
                setPicked([])
              }}
              options={[...(entityTypes.data ?? []).map((et) => ({ value: et.id, label: ENTITY_LABEL[et.id] ?? et.name })), { value: "custom", label: t("Liên kết tuỳ chỉnh") }]}
            />
          </Field>
          {addType === "custom" ? (
            <>
              <Field label={t("Tên hiển thị")} htmlFor="m-cname">
                <Input id="m-cname" value={custom.name} onChange={(e) => setCustom({ ...custom, name: e.target.value })} />
              </Field>
              <Field label={t("Đường dẫn")} htmlFor="m-clink">
                <Input id="m-clink" placeholder={t("https://… hoặc /duong-dan")} value={custom.link} onChange={(e) => setCustom({ ...custom, link: e.target.value })} />
              </Field>
              <Button
                type="button"
                variant="outline"
                disabled={!custom.name || !custom.link || addItems.isPending}
                onClick={() => addItems.mutate([{ name: custom.name, customLink: custom.link, entityId: null, parentId: null, displayOrder: menu.items.length }])}
              >
                {t("Thêm vào menu")}
              </Button>
            </>
          ) : (
            <>
              <div className="grid max-h-72 gap-1.5 overflow-y-auto rounded-lg border p-3">
                {entities.isLoading ? <p className="text-sm text-muted-foreground">{t("Đang tải…")}</p> : null}
                {entities.data?.length === 0 ? <p className="text-sm text-muted-foreground">{t("Không có mục nào.")}</p> : null}
                {entities.data?.map((e) => (
                  <CheckboxField key={e.id} label={e.name} checked={picked.includes(e.id)} onCheckedChange={(v) => setPicked(v ? [...picked, e.id] : picked.filter((x) => x !== e.id))} />
                ))}
              </div>
              <Button
                type="button"
                variant="outline"
                disabled={!picked.length || addItems.isPending}
                onClick={() =>
                  addItems.mutate(
                    picked.map((pid, i) => {
                      const e = entities.data!.find((x) => x.id === pid)!
                      return { name: e.name, entityId: e.id, customLink: null, parentId: null, displayOrder: menu.items.length + i }
                    })
                  )
                }
              >
                {t("Thêm")}{" "}{picked.length || ""}{" "}{t("mục đã chọn")}
              </Button>
            </>
          )}
        </Section>
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * News
 * ===================================================================== */

type NewsRow = { id: number; name: string; slug: string; isPublished: boolean; createdOn: string }
type NewsForm = {
  id: number
  name: string
  slug: string
  metaTitle: string | null
  metaKeywords: string | null
  metaDescription: string | null
  shortContent: string
  fullContent: string
  isPublished: boolean
  thumbnailImageUrl: string | null
  newsCategoryIds: number[]
}

/** Filters of the news list (server-side, see NewsItemGridFilter). */
const NEWS_FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Status",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "published", label: t("Đã đăng") },
      { value: "draft", label: t("Bản nháp") },
    ],
  },
  {
    key: "category",
    field: "CategoryIds",
    label: t("Chuyên mục"),
    type: "multi",
    numeric: true,
    load: async () => (await api<Named[]>("/api/news-categories")).map((c) => ({ value: String(c.id), label: c.name })),
  },
  { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
]

export function NewsListPage() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(NEWS_FILTERS)
  const setParam = (key: string, value: string) => {
    const merged = new URLSearchParams(params)
    if (value && !(key === "page" && value === "1")) merged.set(key, value)
    else merged.delete(key)
    if (key !== "page") merged.delete("page")
    setParams(merged)
  }
  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true })
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["news-items", page, pageSize, sort, q, filters.search],
    queryFn: () => fetchGrid<NewsRow>("/api/news-items/grid", { page, pageSize, search: { Name: q || undefined, ...filters.search }, sort }),
    placeholderData: keepPreviousData,
  })
  const remove = useMutation({
    mutationFn: (n: NewsRow) => api(`/api/news-items/${n.id}`, { method: "DELETE" }),
    onSuccess: (_, n) => {
      toast.success(t("Đã xoá “{0}”", [n.name]))
      queryClient.invalidateQueries({ queryKey: ["news-items"] })
    },
  })
  return (
    <>
      <PageHeader
        title={t("Tin tức")}
        description={t("Bài viết hiển thị ở mục tin tức của cửa hàng.")}
        actions={
          <>
            <Button variant="outline" render={<Link to="/news-categories" />}>
              {t("Chuyên mục")}
            </Button>
            <Button render={<Link to="/news/new" />}>
              <PlusIcon aria-hidden /> {t("Viết bài")}
            </Button>
          </>
        }
      />
      <div className="mb-4">
        <FilterBar defs={NEWS_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo tiêu đề")} placeholder={t("Tìm theo tiêu đề…")} value={q} onChange={(value) => setParam("q", value)} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Tin tức")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(n) => n.id}
          rowHref={(n) => `/news/${n.id}`}
          empty={
            q || Object.keys(filters.values).length ? (
              <EmptyState title={t("Không có bài viết khớp bộ lọc")} />
            ) : (
              <EmptyState title={t("Chưa có bài viết nào")} action={<Button render={<Link to="/news/new" />}>{t("Viết bài")}</Button>} />
            )
          }
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={(next) => setParam("page", String(next))}
          columns={[
            { key: "name", sortKey: "Name", header: t("Tiêu đề"), cell: (n) => <Link className="font-medium hover:underline" to={`/news/${n.id}`}>{n.name}</Link> },
            { key: "pub", sortKey: "IsPublished", header: t("Trạng thái"), cell: (n) => <FlagDot on={n.isPublished} onLabel={t("Đã đăng")} offLabel={t("Bản nháp")} /> },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (n) => formatDateTime(n.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (n) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [n.name])} onClick={() => navigate(`/news/${n.id}`)}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [n.name])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá “{0}”?", [n.name])}
                    description={t("Bài viết sẽ bị xoá khỏi cửa hàng.")}
                    confirmLabel={t("Xoá")}
                    onConfirm={() => remove.mutateAsync(n)}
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

const EMPTY_NEWS: NewsForm = { id: 0, name: "", slug: "", metaTitle: null, metaKeywords: null, metaDescription: null, shortContent: "", fullContent: "", isPublished: true, thumbnailImageUrl: null, newsCategoryIds: [] }

export function NewsFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["news-items", "detail", id], queryFn: () => api<NewsForm>(`/api/news-items/${id}`), enabled: !isNew })
  const categories = useQuery({ queryKey: ["news-categories"], queryFn: () => api<Named[]>("/api/news-categories") })
  const [form, setForm] = useState<NewsForm>(EMPTY_NEWS)
  const [slugTouched, setSlugTouched] = useState(!isNew)
  const [thumb, setThumb] = useState<File | null>(null)
  const [errors, setErrors] = useState<Record<string, string>>({})
  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY_NEWS, ...detail.data, newsCategoryIds: detail.data.newsCategoryIds ?? [] })
  }, [detail.data])
  const set = <K extends keyof NewsForm>(k: K, v: NewsForm[K]) => setForm((f) => ({ ...f, [k]: v }))

  const save = useMutation({
    mutationFn: () => {
      const payload = toFormData({ ...form, thumbnailImage: thumb } as Record<string, unknown>)
      return isNew ? api("/api/news-items", { method: "POST", form: payload }) : api(`/api/news-items/${id}`, { method: "PUT", form: payload })
    },
    onSuccess: () => {
      toast.success(isNew ? t("Đã đăng “{0}”", [form.name]) : t("Đã lưu “{0}”", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["news-items"] })
      close()
    },
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tiêu đề.")
    if (!form.slug.trim()) next.slug = t("Nhập đường dẫn.")
    if (!form.shortContent.trim()) next.shortContent = t("Nhập tóm tắt.")
    if (!form.fullContent.trim()) next.fullContent = t("Nhập nội dung.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa bài viết")} error={detail.error} />
  const thumbUrl = thumb ? URL.createObjectURL(thumb) : form.thumbnailImageUrl

  return (
    <DialogForm
      title={isNew ? t("Viết bài mới") : form.name}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Đăng bài") : t("Lưu thay đổi")}
      extra={
        isNew ? undefined : (
          <Button variant="outline" render={<Link to={`/translations/news-item/${id}`} />}>
            <LanguagesIcon aria-hidden /> {t("Bản dịch")}
          </Button>
        )
      }
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title={t("Bài viết")}>
            <Field label={t("Tiêu đề")} htmlFor="n-name" required error={errors.name}>
              <Input
                id="n-name"
                value={form.name}
                onChange={(e) => {
                  const name = e.target.value
                  setForm((f) => ({ ...f, name, slug: slugTouched ? f.slug : slugify(name) }))
                }}
              />
            </Field>
            <Field label={t("Đường dẫn (slug)")} htmlFor="n-slug" required error={errors.slug} hint={`/${form.slug || "…"}`}>
              <Input
                id="n-slug"
                value={form.slug}
                onChange={(e) => {
                  setSlugTouched(true)
                  set("slug", e.target.value)
                }}
              />
            </Field>
            <Field label={t("Tóm tắt")} htmlFor="n-short" required error={errors.shortContent}>
              <RichTextEditor id="n-short" minHeight="6rem" value={form.shortContent} onChange={(v) => set("shortContent", v)} />
            </Field>
            <Field label={t("Nội dung")} htmlFor="n-full" required error={errors.fullContent}>
              <RichTextEditor id="n-full" minHeight="20rem" value={form.fullContent} onChange={(v) => set("fullContent", v)} />
            </Field>
          </Section>
        </div>
        <div className="grid content-start gap-6">
          <Section title={t("Xuất bản")}>
            <SwitchField id="n-pub" label={t("Đăng trên cửa hàng")} checked={form.isPublished} onCheckedChange={(v) => set("isPublished", v)} />
            <Field label={t("Ảnh đại diện")}>
              <label htmlFor="n-thumb" className="grid aspect-video cursor-pointer place-items-center overflow-hidden rounded-lg border border-dashed bg-muted/40 hover:border-primary">
                {thumbUrl ? <img src={thumbUrl} alt="" className="size-full object-cover" /> : <span className="flex flex-col items-center gap-1 text-xs text-muted-foreground"><ImagePlusIcon className="size-5" aria-hidden /> {t("Chọn ảnh")}</span>}
              </label>
              <input id="n-thumb" type="file" accept="image/png,image/jpeg,image/gif,image/webp" className="sr-only" onChange={(e) => setThumb(e.target.files?.[0] ?? null)} />
            </Field>
          </Section>
          <Section title={t("Chuyên mục")}>
            {categories.data?.length ? (
              <div className="grid gap-1.5">
                {categories.data.map((c) => (
                  <CheckboxField key={c.id} label={c.name} checked={form.newsCategoryIds.includes(c.id)}
                      onCheckedChange={(v) => set("newsCategoryIds", v ? [...form.newsCategoryIds, c.id] : form.newsCategoryIds.filter((x) => x !== c.id))} />
                ))}
              </div>
            ) : (
              <p className="text-sm text-muted-foreground">
                {t("Chưa có chuyên mục.")}{" "}<Link className="text-primary hover:underline" to="/news-categories">{t("Tạo chuyên mục")}</Link>
              </p>
            )}
          </Section>
          <Section title="SEO">
            <Field label={t("Tiêu đề SEO")} htmlFor="n-mt">
              <Input id="n-mt" value={form.metaTitle ?? ""} onChange={(e) => set("metaTitle", e.target.value || null)} />
            </Field>
            <Field label={t("Từ khoá")} htmlFor="n-mk">
              <Input id="n-mk" value={form.metaKeywords ?? ""} onChange={(e) => set("metaKeywords", e.target.value || null)} />
            </Field>
            <Field label={t("Mô tả")} htmlFor="n-md">
              <Textarea id="n-md" rows={2} value={form.metaDescription ?? ""} onChange={(e) => set("metaDescription", e.target.value || null)} />
            </Field>
          </Section>
        </div>
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * Localization (UI string translations)
 * ===================================================================== */

type Resource = { key: string; value: string; cultureId: string; isTranslated: boolean }

export function LocalizationPage() {
  const queryClient = useQueryClient()
  // Every language, the default one included (UI strings are keyed in English and translated for each language).
  const cultures = useQuery({ queryKey: ["languages"], queryFn: () => api<{ id: string; name: string; isDefault: boolean }[]>("/api/languages") })
  const [params, setParams] = useSearchParams()
  const culture = params.get("culture") ?? cultures.data?.find((c) => c.isDefault)?.id ?? cultures.data?.[0]?.id ?? ""
  const setCulture = (next: string) => setParams((current) => {
    const merged = new URLSearchParams(current)
    merged.set("culture", next)
    return merged
  }, { replace: true })
  const [filter, setFilter] = useState("")
  const [onlyMissing, setOnlyMissing] = useState(false)
  const [edits, setEdits] = useState<Record<string, string>>({})
  // Paged on the server: typing waits 300 ms before it filters; edits survive paging until "Lưu".
  const [search, setSearch] = useState("")
  useEffect(() => {
    const timer = setTimeout(() => setSearch(filter.trim()), 300)
    return () => clearTimeout(timer)
  }, [filter])
  const [page, setPage] = useState(1)
  const [sort, setSort] = useState<SortValue | undefined>({ predicate: "Key", reverse: false })
  const pageSize = usePageSize()
  useEffect(() => setPage(1), [culture, search, onlyMissing])
  const resources = useQuery({
    queryKey: ["resources", culture, page, pageSize, sort, search, onlyMissing],
    queryFn: () =>
      fetchGrid<Resource>(`/api/localization/resources/grid?cultureId=${encodeURIComponent(culture)}`, {
        page,
        pageSize,
        sort,
        search: { Text: search || undefined, OnlyMissing: onlyMissing || undefined },
      }),
    enabled: !!culture,
    placeholderData: keepPreviousData,
  })
  useEffect(() => setEdits({}), [culture])
  const changed = Object.keys(edits)

  const save = useMutation({
    mutationFn: () => api(`/api/localization/update-resources?cultureId=${encodeURIComponent(culture)}`, { method: "POST", json: changed.map((key) => ({ key, value: edits[key], cultureId: culture })) }),
    onSuccess: () => {
      toast.success(t("Đã lưu {0} bản dịch", [changed.length]))
      setEdits({})
      queryClient.invalidateQueries({ queryKey: ["resources", culture] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Dịch giao diện")}
        description={t("Dịch các chuỗi chữ cố định của cửa hàng (nút, nhãn, thông báo) sang ngôn ngữ khác.")}
        actions={
          <Button disabled={!changed.length || save.isPending} onClick={() => save.mutate()}>
            {save.isPending ? t("Đang lưu…") : changed.length ? t("Lưu {0} thay đổi", [changed.length]) : t("Lưu")}
          </Button>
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
        <>
          <div className="mb-4 flex flex-wrap items-center gap-3">
            <SelectInput aria-label={t("Ngôn ngữ")} className="w-56" value={culture} onValueChange={setCulture} options={cultures.data.map((c) => ({ value: c.id, label: `${c.name} (${c.id})` }))} />
            <Input aria-label={t("Lọc chuỗi")} placeholder={t("Lọc theo nội dung…")} className="max-w-xs" value={filter} onChange={(e) => setFilter(e.target.value)} />
            <CheckboxField className="w-auto" label={t("Chỉ chuỗi chưa dịch")} checked={onlyMissing} onCheckedChange={(v) => setOnlyMissing(Boolean(v))} />
          </div>
          {resources.error ? (
            <ErrorState error={resources.error} />
          ) : (
            <DataTable
              caption={t("Chuỗi giao diện")}
              rows={resources.data?.items}
              isLoading={resources.isLoading}
              page={page}
              pageCount={resources.data?.numberOfPages}
              total={resources.data?.totalRecord}
              onPageChange={setPage}
              sort={sort}
              onSortChange={(next) => {
                setSort(next)
                setPage(1)
              }}
              getRowKey={(r) => r.key}
              empty={search || onlyMissing ? <EmptyState title={t("Không có chuỗi phù hợp")} /> : <EmptyState title={t("Không có chuỗi nào")} description={t("Chuỗi được tạo khi giao diện dùng tới lần đầu.")} />}
              columns={[
                { key: "key", sortKey: "Key", header: t("Chuỗi gốc"), className: "max-w-sm whitespace-normal text-sm", cell: (r) => r.key },
                {
                  key: "value",
                  // Sorting this column puts the untranslated strings first.
                  sortKey: "IsTranslated",
                  header: t("Bản dịch ({0})", [culture]),
                  cell: (r) => (
                    <Input
                      aria-label={t("Bản dịch của {0}", [r.key])}
                      value={edits[r.key] ?? (r.isTranslated ? r.value : "")}
                      placeholder={r.isTranslated ? "" : t("Chưa dịch")}
                      onChange={(e) => setEdits({ ...edits, [r.key]: e.target.value })}
                    />
                  ),
                },
              ]}
            />
          )}
        </>
      )}
    </>
  )
}
