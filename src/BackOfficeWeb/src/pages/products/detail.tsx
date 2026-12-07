import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { useVendorOptions } from "@/lib/vendors"
import { StatusChip, YesNo } from "@/components/status"
import { CopyIcon, ExternalLinkIcon, FileIcon, ImageIcon, LanguagesIcon, PackageIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useState, type ReactNode } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { useSession } from "@/lib/session"
import { ConfirmAction } from "@/components/confirm"
import { DetailBody, DetailList, DetailRow, DetailSection, SectionMenu } from "@/components/detail-section"
import { DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { DropdownMenuItem, DropdownMenuSeparator } from "@/components/ui/dropdown-menu"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import type { ProductVariation } from "./parts"
import { LinkedProductsPanel } from "./linked-products"
import { ProductComponentsSection, ProductStockSection } from "./stock"
import { PriceDiscountRows, ProductDiscountsSection } from "./product-discounts"
import { NO_FILES, fetchProduct, flattenTree, htmlText, productQueryKey, saveProduct, type Category, type NamedOption, type ProductVm } from "./model"

/*
  Product detail, laid out like the Medusa admin: read-only sections (main column: the product, its media,
  options, variants and content; side column: status, price, organisation, inventory). Each section's "…"
  menu opens that section's edit dialog as a nested route (/products/:id/edit/<section>).
*/

const yesNo = (value: boolean) => <YesNo value={value} />

/** "…" menu item that opens a nested route dialog. */
function EditItem({ to, children = t("Sửa") }: { to: string; children?: ReactNode }) {
  const navigate = useNavigate()
  return (
    <DropdownMenuItem onClick={() => navigate(to)}>
      <PencilIcon aria-hidden /> {children}
    </DropdownMenuItem>
  )
}

/** Clamped plain-text preview of stored rich text. */
function TextPreview({ html, lines = 3 }: { html: string | null; lines?: 3 | 6 }) {
  const text = htmlText(html)
  if (!text) return null
  return <p className={lines === 3 ? "line-clamp-3" : "line-clamp-6"}>{text}</p>
}

function stockLabel(product: ProductVm, quantity: number) {
  if (!product.stockTrackingIsEnabled) return <span className="text-muted-foreground">{t("Không theo dõi")}</span>
  if (quantity <= 0) return <span className="text-destructive">{t("Hết hàng")}</span>
  return t("Còn {0}", [quantity.toLocaleString()])
}

export default function ProductDetailPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const money = useMoney()
  const session = useSession()
  const product = useQuery({ queryKey: productQueryKey(id), queryFn: () => fetchProduct(id!) })
  const categories = useQuery({ queryKey: ["categories"], queryFn: () => api<Category[]>("/api/categories") })
  const brands = useQuery({ queryKey: ["brands"], queryFn: () => api<NamedOption[]>("/api/brands") })
  const taxClasses = useQuery({ queryKey: ["tax-classes"], queryFn: () => api<NamedOption[]>("/api/tax-classes") })
  const vendors = useVendorOptions()
  const [deletingVariant, setDeletingVariant] = useState<ProductVariation | null>(null)

  const removeVariant = useMutation({
    mutationFn: (variant: ProductVariation) =>
      saveProduct({ ...product.data!, deletedMediaIds: [], variations: product.data!.variations.filter((v) => v.id !== variant.id) }, NO_FILES),
    onSuccess: (_result, variant) => {
      toast.success(t("Đã xoá biến thể {0}", [variant.name]))
      void queryClient.invalidateQueries({ queryKey: productQueryKey(id) })
    },
  })

  // Related / cross-sell lists save right away (the PUT carries the whole product).
  const saveLinks = useMutation({
    mutationFn: (patch: Pick<Partial<ProductVm>, "relatedProducts" | "crossSellProducts">) => saveProduct({ ...product.data!, deletedMediaIds: [], ...patch }, NO_FILES),
    onSuccess: () => {
      toast.success(t("Đã lưu “{0}”", [product.data?.name ?? ""]))
      return queryClient.invalidateQueries({ queryKey: productQueryKey(id) })
    },
  })

  const removeProduct = useMutation({
    mutationFn: () => api(`/api/products/${id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá “{0}”", [product.data?.name ?? ""]))
      void queryClient.invalidateQueries({ queryKey: ["products"] })
      close()
    },
  })

  if (!product.data) return <DialogLoading title={t("Sản phẩm")} error={product.error} />
  const p = product.data
  const storefront = session.storefrontUrl.replace(/\/$/, "")
  const categoryNames = flattenTree(categories.data ?? []).filter(({ category }) => p.categoryIds.includes(category.id))
  const brand = brands.data?.find((b) => b.id === p.brandId)
  const taxClass = taxClasses.data?.find((tc) => tc.id === p.taxClassId)
  const vendor = vendors.data?.find((v) => v.id === p.vendorId)
  const images = p.productImages
  const hasVariants = p.options.length > 0
  const totalStock = hasVariants ? p.variations.reduce((sum, v) => sum + v.stockQuantity, 0) : p.stockQuantity
  const inventoryLink = `/inventory?q=${encodeURIComponent(p.name)}`

  return (
    <DialogView
      title={
        <span className="flex flex-wrap items-center gap-2">
          {p.name}
          <StatusChip tone={p.isPublished ? "green" : "grey"}>{p.isPublished ? t("Đang bán") : t("Đang ẩn")}</StatusChip>
        </span>
      }
      description={t("Mã sản phẩm #{0}", [p.id])}
      actions={
        <>
          <ConfirmAction
            trigger={
              <Button variant="outline" className="text-destructive hover:text-destructive">
                <Trash2Icon aria-hidden /> {t("Xoá sản phẩm")}
              </Button>
            }
            title={t("Xoá “{0}”?", [p.name])}
            description={t("Sản phẩm và các biến thể sẽ bị ẩn khỏi cửa hàng và danh sách quản trị.")}
            confirmLabel={t("Xoá sản phẩm")}
            onConfirm={() => removeProduct.mutateAsync()}
          />
          <Button variant="outline" render={<a href={`${storefront}/${p.slug}`} target="_blank" rel="noreferrer" />}>
            <ExternalLinkIcon aria-hidden /> {t("Xem trên cửa hàng")}
          </Button>
        </>
      }
    >
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem] 2xl:grid-cols-[minmax(0,1fr)_26rem]">
        <div className="grid min-w-0 content-start gap-4">
          <DetailSection
            title={t("Thông tin chung")}
            menu={
              <>
                <EditItem to="edit/general" />
                <DropdownMenuItem onClick={() => navigate(`/translations/product/${p.id}`)}>
                  <LanguagesIcon aria-hidden /> {t("Bản dịch")}
                </DropdownMenuItem>
                <DropdownMenuItem onClick={() => navigate("clone")}>
                  <CopyIcon aria-hidden /> {t("Nhân bản")}
                </DropdownMenuItem>
              </>
            }
          >
            <DetailList>
              <DetailRow label={t("Tên sản phẩm")}>{p.name}</DetailRow>
              <DetailRow label={t("Đường dẫn")}>
                <a className="text-primary underline-offset-4 hover:underline" href={`${storefront}/${p.slug}`} target="_blank" rel="noreferrer">
                  /{p.slug}
                </a>
              </DetailRow>
              <DetailRow label={t("Mô tả ngắn")}>
                <TextPreview html={p.shortDescription} />
              </DetailRow>
              <DetailRow label={t("Mô tả chi tiết")}>
                <TextPreview html={p.description} lines={6} />
              </DetailRow>
              <DetailRow label={t("Thông số")}>
                <TextPreview html={p.specification} />
              </DetailRow>
            </DetailList>
          </DetailSection>

          <DetailSection title={t("Hình ảnh")} menu={<EditItem to="edit/media" />}>
            <DetailBody>
              {p.thumbnailImageUrl || images.length ? (
                <ul className="grid grid-cols-3 gap-3 sm:grid-cols-5 xl:grid-cols-6" aria-label={t("Ảnh sản phẩm")}>
                  {p.thumbnailImageUrl ? (
                    <li className="relative aspect-square overflow-hidden rounded-lg border">
                      <img src={p.thumbnailImageUrl} alt={t("Ảnh đại diện")} className="size-full object-cover" />
                      <Badge variant="secondary" className="absolute bottom-1 left-1">
                        {t("Ảnh đại diện")}
                      </Badge>
                    </li>
                  ) : null}
                  {images.map((m) => (
                    <li key={m.id} className="aspect-square overflow-hidden rounded-lg border">
                      <img src={m.mediaUrl} alt="" className="size-full object-cover" />
                    </li>
                  ))}
                </ul>
              ) : (
                <EmptyLine icon={<ImageIcon aria-hidden />} text={t("Chưa có ảnh. Thêm ảnh để khách xem sản phẩm rõ hơn.")} />
              )}
            </DetailBody>
          </DetailSection>

          <DetailSection
            title={t("Tuỳ chọn")}
            description={hasVariants ? undefined : t("Thêm tuỳ chọn như Kích cỡ hoặc Màu sắc nếu khách cần chọn.")}
            menu={<EditItem to="edit/options">{hasVariants ? t("Sửa tuỳ chọn") : t("Thêm tuỳ chọn")}</EditItem>}
          >
            {hasVariants ? (
              <DetailList>
                {p.options.map((o) => (
                  <DetailRow key={o.id} label={o.name}>
                    <span className="flex flex-wrap gap-1">
                      {o.values.map((v) => (
                        <Badge key={v.key} variant="outline">
                          {v.key}
                        </Badge>
                      ))}
                    </span>
                  </DetailRow>
                ))}
              </DetailList>
            ) : null}
          </DetailSection>

          {hasVariants ? (
            <DetailSection
              title={t("Biến thể")}
              description={t("{0} biến thể", [p.variations.length])}
              actions={
                <Button variant="outline" size="sm" render={<Link to="variants/new" />}>
                  <PlusIcon aria-hidden /> {t("Thêm biến thể")}
                </Button>
              }
            >
              <Table aria-label={t("Biến thể")}>
                <TableHeader>
                  <TableRow className="bg-muted/50 hover:bg-muted/50">
                    <TableHead className="w-14 pl-4">
                      <span className="sr-only">{t("Ảnh")}</span>
                    </TableHead>
                    <TableHead>{t("Biến thể")}</TableHead>
                    <TableHead>SKU</TableHead>
                    {p.options.map((o) => (
                      <TableHead key={o.id}>{o.name}</TableHead>
                    ))}
                    <TableHead className="text-right">{t("Giá bán")}</TableHead>
                    <TableHead>{t("Tồn kho")}</TableHead>
                    <TableHead className="w-12 pr-4">
                      <span className="sr-only">{t("Thao tác")}</span>
                    </TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {p.variations.map((v) => (
                    <TableRow key={v.id}>
                      <TableCell className="pl-4">
                        <span className="grid size-9 place-items-center overflow-hidden rounded-md border bg-muted/40">
                          {v.thumbnailImageUrl ? <img src={v.thumbnailImageUrl} alt="" className="size-full object-cover" /> : <ImageIcon className="size-4 text-muted-foreground" aria-hidden />}
                        </span>
                      </TableCell>
                      <TableCell>
                        <Link className="font-medium hover:underline" to={`variants/${v.id}`}>
                          {v.optionCombinations.map((c) => c.value).join(" / ") || v.name}
                        </Link>
                      </TableCell>
                      <TableCell className="text-muted-foreground">{v.sku || "—"}</TableCell>
                      {p.options.map((o) => {
                        const value = v.optionCombinations.find((c) => c.optionId === o.id)?.value
                        return <TableCell key={o.id}>{value ? <Badge variant="outline">{value}</Badge> : "—"}</TableCell>
                      })}
                      <TableCell className="text-right tabular-nums">
                        {money(v.price)}
                        {v.oldPrice ? <div className="text-xs text-muted-foreground line-through">{money(v.oldPrice)}</div> : null}
                      </TableCell>
                      <TableCell className="tabular-nums">{stockLabel(p, v.stockQuantity)}</TableCell>
                      <TableCell className="pr-4">
                        <SectionMenu label={v.name}>
                          <EditItem to={`variants/${v.id}`} />
                          <DropdownMenuItem onClick={() => navigate(`/inventory?q=${encodeURIComponent(v.name)}`)}>
                            <PackageIcon aria-hidden /> {t("Xem tồn kho")}
                          </DropdownMenuItem>
                          <DropdownMenuSeparator />
                          <DropdownMenuItem variant="destructive" onClick={() => setDeletingVariant(v)}>
                            <Trash2Icon aria-hidden /> {t("Xoá")}
                          </DropdownMenuItem>
                        </SectionMenu>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
              {/* Opened from a row menu, so the confirmation lives outside the (closing) menu. */}
              <ConfirmAction
                open={deletingVariant !== null}
                onOpenChange={(open) => !open && setDeletingVariant(null)}
                title={t("Xoá biến thể {0}?", [deletingVariant?.name ?? ""])}
                description={t("Biến thể bị ẩn khỏi cửa hàng; đơn hàng cũ vẫn giữ nguyên.")}
                confirmLabel={t("Xoá biến thể")}
                onConfirm={() => removeVariant.mutateAsync(deletingVariant!)}
              />
            </DetailSection>
          ) : null}

          <ProductDiscountsSection productId={p.id} />

          <DetailSection title={t("Thuộc tính")} menu={<EditItem to="edit/attributes" />}>
            {p.attributes.length ? (
              <DetailList>
                {p.attributes.map((a) => (
                  <DetailRow key={a.id} label={a.name} hint={a.groupName}>
                    {a.value}
                  </DetailRow>
                ))}
              </DetailList>
            ) : (
              <DetailBody>
                <EmptyLine text={t("Chưa có thuộc tính. Thuộc tính hiện thành bảng thông số trên trang sản phẩm.")} />
              </DetailBody>
            )}
          </DetailSection>

          <LinkedProductsPanel
            title={t("Sản phẩm liên quan")}
            description={t("Hiện ở cuối trang sản phẩm, mục “Thường mua cùng”.")}
            items={p.relatedProducts}
            excludeId={p.id}
            saving={saveLinks.isPending}
            onChange={(next) => saveLinks.mutateAsync({ relatedProducts: next })}
          />

          <LinkedProductsPanel
            title={t("Gợi ý bán kèm")}
            description={t("Hiện ở cuối trang sản phẩm, bên dưới sản phẩm liên quan, để gợi ý mua thêm.")}
            items={p.crossSellProducts}
            excludeId={p.id}
            saving={saveLinks.isPending}
            onChange={(next) => saveLinks.mutateAsync({ crossSellProducts: next })}
          />

          <DetailSection title={t("Tài liệu đính kèm")} menu={<EditItem to="edit/documents" />}>
            <DetailBody>
              {p.productDocuments.length ? (
                <ul className="grid gap-2">
                  {p.productDocuments.map((m) => (
                    <li key={m.id} className="flex items-center gap-2 text-sm">
                      <FileIcon className="size-4 text-muted-foreground" aria-hidden />
                      <a className="text-primary underline-offset-4 hover:underline" href={m.mediaUrl} target="_blank" rel="noreferrer">
                        {m.caption || m.mediaUrl.split("/").at(-1)}
                      </a>
                    </li>
                  ))}
                </ul>
              ) : (
                <EmptyLine icon={<FileIcon aria-hidden />} text={t("Chưa có tài liệu.")} />
              )}
            </DetailBody>
          </DetailSection>

          <DetailSection title={t("Tối ưu tìm kiếm (SEO)")} menu={<EditItem to="edit/seo" />}>
            <DetailList>
              <DetailRow label={t("Tiêu đề trang")}>{p.metaTitle}</DetailRow>
              <DetailRow label={t("Từ khoá")}>{p.metaKeywords}</DetailRow>
              <DetailRow label={t("Mô tả")}>{p.metaDescription}</DetailRow>
            </DetailList>
          </DetailSection>
        </div>

        <div className="grid content-start gap-4">
          <DetailSection title={t("Trạng thái")} menu={<EditItem to="edit/status" />}>
            <DetailList>
              <DetailRow label={t("Hiển thị trên cửa hàng")}>{yesNo(p.isPublished)}</DetailRow>
              <DetailRow label={t("Sản phẩm nổi bật")}>{yesNo(p.isFeatured)}</DetailRow>
            </DetailList>
          </DetailSection>

          <DetailSection title={t("Giá bán")} menu={<EditItem to="edit/pricing" />}>
            <DetailList>
              <DetailRow label={t("Giá bán")} hint={hasVariants ? t("Giá mặc định cho biến thể mới") : undefined}>
                <span className="tabular-nums">{money(p.price)}</span>
              </DetailRow>
              <DetailRow label={t("Giá gốc")}>{p.oldPrice !== null ? <span className="tabular-nums line-through">{money(p.oldPrice)}</span> : null}</DetailRow>
              <DetailRow label={t("Giá khuyến mãi")}>
                {p.specialPrice !== null ? (
                  <>
                    <span className="tabular-nums">{money(p.specialPrice)}</span>
                    {p.specialPriceStart || p.specialPriceEnd ? (
                      <span className="block text-xs text-muted-foreground">
                        {formatDateTime(p.specialPriceStart)} – {formatDateTime(p.specialPriceEnd)}
                      </span>
                    ) : null}
                  </>
                ) : null}
              </DetailRow>
              <PriceDiscountRows productId={p.id} />
              <DetailRow label={t("Cho phép đặt hàng")}>{yesNo(p.isAllowToOrder)}</DetailRow>
              <DetailRow label={t("Liên hệ để báo giá")}>{yesNo(p.isCallForPricing)}</DetailRow>
              <DetailRow label={t("Thẻ quà tặng")}>{p.isGiftCard ? (p.giftCardType === 1 ? t("Vật lý") : t("Điện tử")) : yesNo(false)}</DetailRow>
            </DetailList>
          </DetailSection>

          <DetailSection title={t("Phân loại")} menu={<EditItem to="edit/organize" />}>
            <DetailList>
              <DetailRow label={t("Danh mục")}>
                {categoryNames.length ? (
                  <span className="flex flex-wrap gap-1">
                    {categoryNames.map(({ category }) => (
                      <Badge key={category.id} variant="outline">
                        {category.name.split(" >> ").at(-1)}
                      </Badge>
                    ))}
                  </span>
                ) : null}
              </DetailRow>
              <DetailRow label={t("Thương hiệu")}>{brand?.name}</DetailRow>
              <DetailRow label={t("Nhóm thuế")}>{taxClass?.name}</DetailRow>
              {p.vendorId ? <DetailRow label={t("Người bán")}>{vendor?.name ?? `#${p.vendorId}`}</DetailRow> : null}
            </DetailList>
          </DetailSection>

          <DetailSection
            title={t("Kho hàng")}
            menu={
              <>
                <EditItem to="edit/inventory" />
                <DropdownMenuItem onClick={() => navigate(inventoryLink)}>
                  <PackageIcon aria-hidden /> {t("Xem tồn kho")}
                </DropdownMenuItem>
              </>
            }
          >
            <DetailList>
              <DetailRow label={t("Mã SKU")}>{p.sku}</DetailRow>
              <DetailRow label={t("Mã vạch (GTIN)")}>{p.gtin}</DetailRow>
              <DetailRow label={t("Theo dõi tồn kho")}>{yesNo(p.stockTrackingIsEnabled)}</DetailRow>
              <DetailRow label={t("Khối lượng")}>{p.weight ? t("{0} g", [p.weight.toLocaleString()]) : null}</DetailRow>
              <DetailRow label={t("Có thể bán")} hint={hasVariants ? t("Tổng các biến thể") : undefined}>
                <span className="tabular-nums">{stockLabel(p, totalStock)}</span>
              </DetailRow>
            </DetailList>
          </DetailSection>
          {!hasVariants ? <ProductStockSection productId={p.id} /> : null}
          {!hasVariants ? <ProductComponentsSection productId={p.id} /> : null}
        </div>
      </div>
    </DialogView>
  )
}

function EmptyLine({ icon, text }: { icon?: ReactNode; text: string }) {
  return (
    <p className="flex items-center gap-2 text-sm text-muted-foreground [&_svg]:size-4">
      {icon}
      {text}
    </p>
  )
}
