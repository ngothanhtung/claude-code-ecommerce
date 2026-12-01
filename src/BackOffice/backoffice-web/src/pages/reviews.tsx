import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { CheckIcon, StarIcon, XIcon } from "lucide-react"
import { useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate } from "@/lib/format"
import { REVIEW_STATUS } from "@/lib/labels"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

type ReviewRow = {
  id: number
  reviewerName: string
  rating: number
  title: string
  comment: string
  entityName: string
  entitySlug: string
  status: string
  createdOn: string
}

function Stars({ rating }: { rating: number }) {
  return (
    <span className="inline-flex items-center gap-0.5" aria-label={t("{0} trên 5 sao", [rating])}>
      {Array.from({ length: 5 }).map((_, i) => (
        <StarIcon key={i} aria-hidden className={i < rating ? "size-3.5 fill-amber-400 text-amber-400" : "size-3.5 text-border"} />
      ))}
    </span>
  )
}

export default function ReviewsPage() {
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const status = params.get("status") ?? ""

  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["reviews", page, pageSize, sort, status],
    queryFn: () =>
      fetchGrid<ReviewRow>("/api/reviews/grid", {
        page,
        pageSize,
        search: { Status: status ? Number(status) : undefined },
        sort,
      }),
    placeholderData: keepPreviousData,
  })

  const change = useMutation({
    mutationFn: ({ review, statusId }: { review: ReviewRow; statusId: number }) =>
      api(`/api/reviews/change-status/${review.id}`, { method: "POST", json: statusId }),
    onSuccess: (_, { statusId }) => {
      toast.success(statusId === REVIEW_STATUS.Approved.id ? t("Đã duyệt đánh giá") : t("Đã từ chối đánh giá"))
      queryClient.invalidateQueries({ queryKey: ["reviews"] })
      queryClient.invalidateQueries({ queryKey: ["count"] })
    },
  })

  const setPage = (next: number) => {
    const merged = new URLSearchParams(params)
    if (next === 1) merged.delete("page")
    else merged.set("page", String(next))
    setParams(merged)
  }

  return (
    <>
      <PageHeader title={t("Đánh giá")} description={t("Đánh giá chỉ hiện trên cửa hàng sau khi được duyệt.")} />
      <div className="mb-4">
        <NativeSelect
          aria-label={t("Lọc theo trạng thái")}
          className="w-48"
          value={status}
          onChange={(e) => setParams(e.target.value ? new URLSearchParams({ status: e.target.value }) : new URLSearchParams())}
        >
          <NativeSelectOption value="">{t("Tất cả trạng thái")}</NativeSelectOption>
          {Object.values(REVIEW_STATUS).map((s) => (
            <NativeSelectOption key={s.id} value={s.id}>
              {s.label}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách đánh giá")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          empty={<EmptyState title={status ? t("Không có đánh giá ở trạng thái này") : t("Chưa có đánh giá nào")} />}
          columns={[
            {
              key: "review", sortKey: "Rating",
              header: t("Đánh giá"),
              className: "max-w-md whitespace-normal",
              cell: (r) => (
                <div className="grid gap-1">
                  <Stars rating={r.rating} />
                  <span className="font-medium">{r.title}</span>
                  <span className="text-sm text-muted-foreground">{r.comment}</span>
                </div>
              ),
            },
            {
              key: "product", sortKey: "EntityName",
              header: t("Sản phẩm"),
              className: "whitespace-normal",
              cell: (r) => (
                <a href={`/${r.entitySlug}`} target="_blank" rel="noreferrer" className="hover:text-primary hover:underline">
                  {r.entityName}
                </a>
              ),
            },
            {
              key: "by", sortKey: "ReviewerName",
              header: t("Người viết"),
              cell: (r) => (
                <div className="grid">
                  <span>{r.reviewerName}</span>
                  <span className="text-xs text-muted-foreground">{formatDate(r.createdOn)}</span>
                </div>
              ),
            },
            { key: "status", sortKey: "Status", header: t("Trạng thái"), cell: (r) => <Badge variant={REVIEW_STATUS[r.status]?.tone ?? "outline"}>{REVIEW_STATUS[r.status]?.label ?? r.status}</Badge> },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "text-right",
              cell: (r) => (
                <div className="flex justify-end gap-1">
                  <Button
                    variant="outline"
                    size="sm"
                    disabled={r.status === "Approved" || change.isPending}
                    onClick={() => change.mutate({ review: r, statusId: REVIEW_STATUS.Approved.id })}
                  >
                    <CheckIcon aria-hidden /> {t("Duyệt")}
                  </Button>
                  <Button
                    variant="ghost"
                    size="sm"
                    className="text-destructive hover:text-destructive"
                    disabled={r.status === "NotApproved" || change.isPending}
                    onClick={() => change.mutate({ review: r, statusId: REVIEW_STATUS.NotApproved.id })}
                  >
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
