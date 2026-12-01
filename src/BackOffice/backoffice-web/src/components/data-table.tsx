import {
  rowPaginationFeature,
  rowSortingFeature,
  tableFeatures,
  useTable,
  type ColumnDef,
  type PaginationState,
  type RowData,
  type SortingState,
} from "@tanstack/react-table"
import { ArrowDownIcon, ArrowUpDownIcon, ArrowUpIcon, ChevronLeftIcon, ChevronRightIcon } from "lucide-react"
import { useMemo, type ReactNode } from "react"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { cn } from "@/lib/utils"

/**
 * Every grid in the back office goes through this component, built on TanStack Table v9.
 * Data comes from TanStack Query (one page of a SmartTable endpoint), so pagination and sorting are
 * "manual": the table owns the state shape and the UI, the server does the work.
 */

const features = tableFeatures({ rowPaginationFeature, rowSortingFeature })
type Features = typeof features

export type Column<T> = {
  key: string
  header: ReactNode
  cell: (row: T) => ReactNode
  className?: string
  /** Server sort field (SmartTable predicate, e.g. "Name"); makes the header sortable. */
  sortKey?: string
}

export type SortValue = { predicate: string; reverse: boolean }

const emptyRows: never[] = []

export function DataTable<T extends RowData>({
  columns,
  rows,
  getRowKey,
  isLoading,
  empty,
  page,
  pageCount,
  total,
  pageSize = 20,
  onPageChange,
  sort,
  onSortChange,
  caption,
}: {
  columns: Column<T>[]
  rows: T[] | undefined
  getRowKey: (row: T) => string | number
  isLoading?: boolean
  empty: ReactNode
  /** 1-based page number. */
  page?: number
  pageCount?: number
  total?: number
  pageSize?: number
  onPageChange?: (page: number) => void
  sort?: SortValue
  onSortChange?: (sort: SortValue | undefined) => void
  caption: string
}) {
  const columnDefs = useMemo<ColumnDef<Features, T>[]>(
    () =>
      columns.map((column) => ({
        id: column.sortKey ?? column.key,
        // Sorting needs an accessor; the value itself is unused because sorting happens on the server.
        accessorFn: (row: T) => getRowKey(row),
        header: () => column.header,
        cell: ({ row }) => column.cell(row.original),
        enableSorting: Boolean(column.sortKey && onSortChange),
        sortDescFirst: false,
        meta: { className: column.className },
      })),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [columns, onSortChange]
  )

  const pagination: PaginationState = { pageIndex: Math.max((page ?? 1) - 1, 0), pageSize }
  const sorting: SortingState = sort ? [{ id: sort.predicate, desc: sort.reverse }] : []

  const table = useTable({
    features,
    columns: columnDefs,
    data: rows ?? (emptyRows as T[]),
    getRowId: (row) => String(getRowKey(row)),
    manualPagination: true,
    manualSorting: true,
    rowCount: total,
    pageCount: pageCount,
    state: { pagination, sorting },
    onPaginationChange: (updater) => {
      const next = typeof updater === "function" ? updater(pagination) : updater
      onPageChange?.(next.pageIndex + 1)
    },
    onSortingChange: (updater) => {
      const next = typeof updater === "function" ? updater(sorting) : updater
      onSortChange?.(next[0] ? { predicate: next[0].id, reverse: next[0].desc } : undefined)
    },
  })

  const showSkeleton = isLoading && !rows
  const visibleColumns = table.getAllLeafColumns()

  return (
    <div className="overflow-hidden rounded-xl border bg-card">
      <Table aria-label={caption}>
        <TableHeader>
          {table.getHeaderGroups().map((group) => (
            <TableRow key={group.id} className="bg-muted/50 hover:bg-muted/50">
              {group.headers.map((header) => {
                const className = (header.column.columnDef.meta as { className?: string } | undefined)?.className
                const sortState = header.column.getIsSorted()
                return (
                  <TableHead
                    key={header.id}
                    className={cn("h-10 px-4", className)}
                    aria-sort={sortState === "asc" ? "ascending" : sortState === "desc" ? "descending" : undefined}
                  >
                    {header.column.getCanSort() ? (
                      <button
                        type="button"
                        className="-mx-1 inline-flex items-center gap-1 rounded px-1 hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                        onClick={header.column.getToggleSortingHandler()}
                      >
                        <table.FlexRender header={header} />
                        {sortState === "asc" ? (
                          <ArrowUpIcon className="size-3.5" aria-hidden />
                        ) : sortState === "desc" ? (
                          <ArrowDownIcon className="size-3.5" aria-hidden />
                        ) : (
                          <ArrowUpDownIcon className="size-3.5 opacity-50" aria-hidden />
                        )}
                      </button>
                    ) : (
                      <table.FlexRender header={header} />
                    )}
                  </TableHead>
                )
              })}
            </TableRow>
          ))}
        </TableHeader>
        <TableBody>
          {showSkeleton
            ? Array.from({ length: 6 }).map((_, index) => (
                <TableRow key={index}>
                  {visibleColumns.map((column) => (
                    <TableCell key={column.id} className="px-4 py-3">
                      <Skeleton className="h-4 w-full max-w-40" />
                    </TableCell>
                  ))}
                </TableRow>
              ))
            : table.getRowModel().rows.map((row) => (
                <TableRow key={row.id}>
                  {row.getAllCells().map((cell) => (
                    <TableCell
                      key={cell.id}
                      className={cn("px-4 py-3", (cell.column.columnDef.meta as { className?: string } | undefined)?.className)}
                    >
                      <table.FlexRender cell={cell} />
                    </TableCell>
                  ))}
                </TableRow>
              ))}
          {!isLoading && rows && rows.length === 0 ? (
            <TableRow className="hover:bg-transparent">
              <TableCell colSpan={visibleColumns.length}>{empty}</TableCell>
            </TableRow>
          ) : null}
        </TableBody>
      </Table>

      {page && pageCount !== undefined && onPageChange ? (
        <div className="flex items-center justify-between gap-4 border-t px-4 py-3 text-sm text-muted-foreground">
          <span>{total !== undefined ? `${total.toLocaleString("vi-VN")} bản ghi` : null}</span>
          <div className="flex items-center gap-2">
            <span>
              Trang {page} / {Math.max(pageCount, 1)}
            </span>
            <Button variant="outline" size="icon-sm" aria-label="Trang trước" disabled={!table.getCanPreviousPage()} onClick={() => table.previousPage()}>
              <ChevronLeftIcon />
            </Button>
            <Button variant="outline" size="icon-sm" aria-label="Trang sau" disabled={!table.getCanNextPage()} onClick={() => table.nextPage()}>
              <ChevronRightIcon />
            </Button>
          </div>
        </div>
      ) : null}
    </div>
  )
}

/** "Name:asc" / "CreatedOn:desc" in the URL <-> SmartTable sort. */
export function parseSort(value: string | null, fallback: SortValue): SortValue {
  if (!value) return fallback
  const [predicate, direction] = value.split(":")
  return predicate ? { predicate, reverse: direction === "desc" } : fallback
}

export function formatSort(sort: SortValue | undefined): string | undefined {
  return sort ? `${sort.predicate}:${sort.reverse ? "desc" : "asc"}` : undefined
}
