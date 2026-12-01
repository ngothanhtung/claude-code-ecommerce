import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useState, type FormEvent } from "react"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { slugify } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, SwitchField } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { dialogHeaderBar } from "@/lib/dialog"

type Brand = { id: number; name: string; slug: string; isPublished: boolean }

function BrandDialog({ brand, open, onOpenChange }: { brand: Brand | null; open: boolean; onOpenChange: (open: boolean) => void }) {
  const queryClient = useQueryClient()
  const [name, setName] = useState(brand?.name ?? "")
  const [slug, setSlug] = useState(brand?.slug ?? "")
  const [slugTouched, setSlugTouched] = useState(!!brand)
  const [isPublished, setIsPublished] = useState(brand?.isPublished ?? true)
  const [error, setError] = useState<string>()

  const save = useMutation({
    mutationFn: () => {
      const json = { name, slug, isPublished }
      return brand ? api(`/api/brands/${brand.id}`, { method: "PUT", json }) : api("/api/brands", { method: "POST", json })
    },
    onSuccess: () => {
      toast.success(brand ? `Đã lưu “${name}”` : `Đã thêm “${name}”`)
      queryClient.invalidateQueries({ queryKey: ["brands"] })
      onOpenChange(false)
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (!name.trim() || !slug.trim()) {
      setError("Nhập tên và đường dẫn.")
      return
    }
    save.mutate()
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent>
        <form onSubmit={submit} noValidate className="grid gap-4">
          <DialogHeader className={dialogHeaderBar}>
            <DialogTitle>{brand ? "Sửa nhà vườn / thương hiệu" : "Thêm nhà vườn / thương hiệu"}</DialogTitle>
            <DialogDescription>Khách có thể lọc sản phẩm theo nhà vườn trên trang danh mục.</DialogDescription>
          </DialogHeader>
          <Field label="Tên" htmlFor="brand-name" required error={error && !name.trim() ? error : undefined}>
            <Input
              id="brand-name"
              value={name}
              autoFocus
              onChange={(e) => {
                setName(e.target.value)
                if (!slugTouched) setSlug(slugify(e.target.value))
              }}
            />
          </Field>
          <Field label="Đường dẫn (slug)" htmlFor="brand-slug" required error={error && !slug.trim() ? error : undefined} hint={`/${slug || "…"}`}>
            <Input
              id="brand-slug"
              value={slug}
              onChange={(e) => {
                setSlugTouched(true)
                setSlug(e.target.value)
              }}
            />
          </Field>
          <SwitchField id="brand-published" label="Hiển thị trên cửa hàng" checked={isPublished} onCheckedChange={setIsPublished} />
          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
              Huỷ
            </Button>
            <Button type="submit" disabled={save.isPending}>
              {save.isPending ? "Đang lưu…" : brand ? "Lưu thay đổi" : "Thêm"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

export default function BrandsPage() {
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["brands"], queryFn: () => api<Brand[]>("/api/brands") })
  const [editing, setEditing] = useState<Brand | null>(null)
  const [open, setOpen] = useState(false)

  const remove = useMutation({
    mutationFn: (b: Brand) => api(`/api/brands/${b.id}`, { method: "DELETE" }),
    onSuccess: (_, b) => {
      toast.success(`Đã xoá “${b.name}”`)
      queryClient.invalidateQueries({ queryKey: ["brands"] })
    },
  })

  const openDialog = (brand: Brand | null) => {
    setEditing(brand)
    setOpen(true)
  }

  return (
    <>
      <PageHeader
        title="Nhà vườn / thương hiệu"
        description="Nguồn hàng của sản phẩm, dùng làm bộ lọc trên cửa hàng."
        actions={
          <Button onClick={() => openDialog(null)}>
            <PlusIcon aria-hidden /> Thêm mới
          </Button>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Danh sách nhà vườn và thương hiệu"
          rows={query.data}
          isLoading={query.isLoading}
          getRowKey={(b) => b.id}
          empty={<EmptyState title="Chưa có nhà vườn nào" action={<Button onClick={() => openDialog(null)}>Thêm mới</Button>} />}
          columns={[
            { key: "name", sortValue: (b) => b.name, header: "Tên", cell: (b) => <span className="font-medium">{b.name}</span> },
            { key: "slug", sortValue: (b) => b.slug, header: "Đường dẫn", className: "text-muted-foreground", cell: (b) => `/${b.slug}` },
            { key: "status", sortValue: (b) => b.isPublished, header: "Trạng thái", cell: (b) => (b.isPublished ? <Badge>Đang hiển thị</Badge> : <Badge variant="outline">Đang ẩn</Badge>) },
            {
              key: "actions",
              header: <span className="sr-only">Thao tác</span>,
              className: "w-24 text-right",
              cell: (b) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={`Sửa ${b.name}`} onClick={() => openDialog(b)}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={`Xoá ${b.name}`} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={`Xoá “${b.name}”?`}
                    description="Sản phẩm thuộc nhà vườn này sẽ không còn gắn nhà vườn."
                    confirmLabel="Xoá"
                    onConfirm={() => remove.mutateAsync(b)}
                  />
                </div>
              ),
            },
          ]}
        />
      )}
      {open ? <BrandDialog key={editing?.id ?? "new"} brand={editing} open={open} onOpenChange={setOpen} /> : null}
    </>
  )
}
