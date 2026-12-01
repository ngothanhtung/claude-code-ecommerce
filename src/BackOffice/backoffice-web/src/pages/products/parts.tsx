import { useQuery } from "@tanstack/react-query"
import { ImagePlusIcon, PlusIcon, SearchIcon, SparklesIcon, Trash2Icon, XIcon } from "lucide-react"
import { useEffect, useMemo, useRef, useState, type KeyboardEvent } from "react"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"

/* ---------- Types mirroring the Catalog view models ---------- */

export type OptionValue = { key: string; display: string | null }
export type ProductOption = { id: number; name: string; displayType: "text" | "color" | string; values: OptionValue[] }
export type OptionCombination = { optionId: number; optionName: string; value: string; sortIndex: number }
export type ProductVariation = {
  id: number
  name: string
  normalizedName: string
  sku: string | null
  gtin: string | null
  price: number
  oldPrice: number | null
  thumbnailImageUrl: string | null
  imageUrls: string[]
  optionCombinations: OptionCombination[]
  /** New thumbnail picked in this session; sent as product[variations][i][thumbnailImage]. */
  thumbnailImage?: File | null
}
export type ProductAttribute = { id: number; attributeValueId: number; name: string; value: string | null; groupName: string | null }
export type ProductLink = { id: number; name: string; isPublished: boolean }

type Named = { id: number; name: string }

const confirmReset = (hasVariations: boolean) =>
  !hasVariations || window.confirm("Thêm hoặc bỏ tuỳ chọn sẽ xoá toàn bộ biến thể hiện có. Tiếp tục?")

/* ---------- Options and variations ---------- */

function ValueChips({ option, onChange }: { option: ProductOption; onChange: (values: OptionValue[]) => void }) {
  const [draft, setDraft] = useState("")
  const [color, setColor] = useState("#1f2937")
  const isColor = option.displayType === "color"

  const add = () => {
    const key = draft.trim()
    if (!key) return
    if (option.values.some((v) => v.key.toLowerCase() === key.toLowerCase())) {
      toast.error(`“${key}” đã có trong ${option.name}.`)
      return
    }
    onChange([...option.values, { key, display: isColor ? color : key }])
    setDraft("")
  }

  return (
    <div className="grid gap-2">
      <ul className="flex flex-wrap gap-1.5" aria-label={`Giá trị của ${option.name}`}>
        {option.values.map((v) => (
          <li key={v.key}>
            <Badge variant="secondary" className="gap-1.5 py-1 pr-1 pl-2 text-sm">
              {isColor ? <span className="size-3.5 rounded-full border" style={{ background: v.display ?? undefined }} aria-hidden /> : null}
              {v.key}
              <button
                type="button"
                className="grid size-4 place-items-center rounded-full hover:bg-foreground/10"
                aria-label={`Bỏ ${v.key}`}
                onClick={() => onChange(option.values.filter((x) => x.key !== v.key))}
              >
                <XIcon className="size-3" />
              </button>
            </Badge>
          </li>
        ))}
        {option.values.length === 0 ? <li className="text-sm text-muted-foreground">Chưa có giá trị.</li> : null}
      </ul>
      <div className="flex flex-wrap gap-2">
        <Input
          className="w-48"
          aria-label={`Thêm giá trị cho ${option.name}`}
          placeholder={isColor ? "Tên màu, ví dụ Đen" : "Ví dụ S, M, L"}
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          onKeyDown={(e: KeyboardEvent<HTMLInputElement>) => {
            if (e.key === "Enter") {
              e.preventDefault()
              add()
            }
          }}
        />
        {isColor ? <input type="color" aria-label="Mã màu" value={color} onChange={(e) => setColor(e.target.value)} className="h-8 w-10 cursor-pointer rounded border bg-transparent" /> : null}
        <Button type="button" variant="outline" size="sm" onClick={add}>
          Thêm
        </Button>
      </div>
    </div>
  )
}

function buildVariation(productName: string, base: { price: number; oldPrice: number | null }, combos: OptionCombination[]): ProductVariation {
  const values = combos.map((c) => c.value)
  return {
    id: 0,
    name: `${productName} ${values.join(" ")}`.trim(),
    normalizedName: values.join("-"),
    sku: null,
    gtin: null,
    price: base.price,
    oldPrice: base.oldPrice,
    thumbnailImageUrl: null,
    imageUrls: [],
    optionCombinations: combos,
  }
}

function VariationThumb({ variation, onPick }: { variation: ProductVariation; onPick: (file: File) => void }) {
  const preview = useMemo(() => (variation.thumbnailImage ? URL.createObjectURL(variation.thumbnailImage) : null), [variation.thumbnailImage])
  useEffect(() => () => {
    if (preview) URL.revokeObjectURL(preview)
  }, [preview])
  const id = `vthumb-${variation.normalizedName}`
  const src = preview ?? variation.thumbnailImageUrl
  return (
    <label htmlFor={id} className="grid size-10 cursor-pointer place-items-center overflow-hidden rounded-md border border-dashed bg-muted/40 hover:border-primary" title="Ảnh biến thể">
      {src ? <img src={src} alt="" className="size-full object-cover" /> : <ImagePlusIcon className="size-4 text-muted-foreground" aria-hidden />}
      <span className="sr-only">Chọn ảnh cho {variation.name}</span>
      <input id={id} type="file" accept="image/png,image/jpeg,image/gif,image/webp" className="sr-only" onChange={(e) => e.target.files?.[0] && onPick(e.target.files[0])} />
    </label>
  )
}

export function VariationsEditor({
  productName,
  basePrice,
  baseOldPrice,
  options,
  variations,
  onChange,
}: {
  productName: string
  basePrice: number
  baseOldPrice: number | null
  options: ProductOption[]
  variations: ProductVariation[]
  onChange: (next: { options?: ProductOption[]; variations?: ProductVariation[] }) => void
}) {
  const money = useMoney()
  const allOptions = useQuery({ queryKey: ["product-options"], queryFn: () => api<Named[]>("/api/product-options") })
  const available = (allOptions.data ?? []).filter((o) => !options.some((p) => p.id === o.id))
  const [adding, setAdding] = useState("")
  const [manual, setManual] = useState<Record<string, string>>({})

  const addOption = () => {
    const option = available.find((o) => String(o.id) === adding)
    if (!option || !confirmReset(variations.length > 0)) return
    onChange({ options: [...options, { id: option.id, name: option.name, displayType: "text", values: [] }], variations: [] })
    setAdding("")
  }

  const updateOption = (id: number, patch: Partial<ProductOption>) => onChange({ options: options.map((o) => (o.id === id ? { ...o, ...patch } : o)) })

  const removeOption = (id: number) => {
    if (!confirmReset(variations.length > 0)) return
    onChange({ options: options.filter((o) => o.id !== id), variations: [] })
  }

  const generate = () => {
    if (options.some((o) => o.values.length === 0)) {
      toast.error("Mỗi tuỳ chọn cần ít nhất một giá trị.")
      return
    }
    if (variations.length && !window.confirm("Tạo lại sẽ thay thế toàn bộ biến thể hiện có. Tiếp tục?")) return
    const out: ProductVariation[] = []
    const walk = (index: number, acc: OptionCombination[]) => {
      if (index === options.length) {
        out.push(buildVariation(productName, { price: basePrice, oldPrice: baseOldPrice }, acc))
        return
      }
      for (const v of options[index].values) walk(index + 1, [...acc, { optionId: options[index].id, optionName: options[index].name, value: v.key, sortIndex: index }])
    }
    walk(0, [])
    onChange({ variations: out })
    toast.success(`Đã tạo ${out.length} biến thể`)
  }

  const addManual = () => {
    if (options.some((o) => !manual[o.name])) {
      toast.error("Chọn đủ giá trị cho mọi tuỳ chọn.")
      return
    }
    const v = buildVariation(
      productName,
      { price: basePrice, oldPrice: baseOldPrice },
      options.map((o, i) => ({ optionId: o.id, optionName: o.name, value: manual[o.name], sortIndex: i }))
    )
    if (variations.some((x) => x.normalizedName === v.normalizedName)) {
      toast.error(`Biến thể ${v.normalizedName} đã có.`)
      return
    }
    onChange({ variations: [...variations, v] })
    setManual({})
  }

  const updateVariation = (index: number, patch: Partial<ProductVariation>) => onChange({ variations: variations.map((v, i) => (i === index ? { ...v, ...patch } : v)) })

  return (
    <div className="grid gap-5">
      <div className="grid gap-3">
        {options.map((o) => (
          <div key={o.id} className="grid gap-3 rounded-lg border p-3 sm:grid-cols-[10rem_minmax(0,1fr)_auto]">
            <div className="grid content-start gap-1.5">
              <span className="font-medium">{o.name}</span>
              <NativeSelect className="w-full" aria-label={`Kiểu hiển thị của ${o.name}`} value={o.displayType} onChange={(e) => updateOption(o.id, { displayType: e.target.value })}>
                <NativeSelectOption value="text">Chữ</NativeSelectOption>
                <NativeSelectOption value="color">Ô màu</NativeSelectOption>
              </NativeSelect>
            </div>
            <ValueChips option={o} onChange={(values) => updateOption(o.id, { values })} />
            <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive" aria-label={`Bỏ tuỳ chọn ${o.name}`} onClick={() => removeOption(o.id)}>
              <Trash2Icon />
            </Button>
          </div>
        ))}
        <div className="flex flex-wrap items-center gap-2">
          <NativeSelect aria-label="Chọn tuỳ chọn để thêm" className="w-56" value={adding} onChange={(e) => setAdding(e.target.value)}>
            <NativeSelectOption value="">{available.length ? "— Chọn tuỳ chọn —" : "Đã thêm hết tuỳ chọn"}</NativeSelectOption>
            {available.map((o) => (
              <NativeSelectOption key={o.id} value={o.id}>
                {o.name}
              </NativeSelectOption>
            ))}
          </NativeSelect>
          <Button type="button" variant="outline" size="sm" disabled={!adding} onClick={addOption}>
            <PlusIcon aria-hidden /> Thêm tuỳ chọn
          </Button>
          {options.length ? (
            <Button type="button" size="sm" onClick={generate}>
              <SparklesIcon aria-hidden /> Tạo tất cả biến thể
            </Button>
          ) : null}
        </div>
      </div>

      {options.length ? (
        <div className="grid gap-3">
          <div className="flex flex-wrap items-end gap-2 rounded-lg bg-muted/40 p-3">
            {options.map((o) => (
              <label key={o.id} className="grid gap-1 text-sm">
                <span className="text-muted-foreground">{o.name}</span>
                <NativeSelect className="w-36" value={manual[o.name] ?? ""} onChange={(e) => setManual({ ...manual, [o.name]: e.target.value })}>
                  <NativeSelectOption value="">— Chọn —</NativeSelectOption>
                  {o.values.map((v) => (
                    <NativeSelectOption key={v.key} value={v.key}>
                      {v.key}
                    </NativeSelectOption>
                  ))}
                </NativeSelect>
              </label>
            ))}
            <Button type="button" variant="outline" size="sm" onClick={addManual}>
              Thêm biến thể này
            </Button>
          </div>

          {variations.length ? (
            <div className="overflow-x-auto rounded-lg border">
              <Table aria-label="Biến thể">
                <TableHeader>
                  <TableRow className="bg-muted/50 hover:bg-muted/50">
                    <TableHead className="w-12 px-3">Ảnh</TableHead>
                    <TableHead className="px-3">Biến thể</TableHead>
                    <TableHead className="px-3">SKU</TableHead>
                    <TableHead className="px-3">Giá bán</TableHead>
                    <TableHead className="px-3">Giá gốc</TableHead>
                    <TableHead className="w-10 px-3">
                      <span className="sr-only">Xoá</span>
                    </TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {variations.map((v, index) => (
                    <TableRow key={v.normalizedName}>
                      <TableCell className="px-3 py-2">
                        <VariationThumb variation={v} onPick={(file) => updateVariation(index, { thumbnailImage: file })} />
                      </TableCell>
                      <TableCell className="px-3 py-2">
                        <div className="font-medium">{v.optionCombinations.map((c) => c.value).join(" / ")}</div>
                        <div className="text-xs text-muted-foreground">{v.id ? `#${v.id}` : "Mới"}</div>
                      </TableCell>
                      <TableCell className="px-3 py-2">
                        <Input className="w-32" aria-label={`SKU của ${v.name}`} value={v.sku ?? ""} onChange={(e) => updateVariation(index, { sku: e.target.value || null })} />
                      </TableCell>
                      <TableCell className="px-3 py-2">
                        <Input
                          className="w-32"
                          type="number"
                          min={0}
                          step="any"
                          aria-label={`Giá của ${v.name}`}
                          value={v.price}
                          onChange={(e) => updateVariation(index, { price: Number(e.target.value) })}
                        />
                        <div className="mt-0.5 text-xs text-muted-foreground">{money(v.price)}</div>
                      </TableCell>
                      <TableCell className="px-3 py-2">
                        <Input
                          className="w-32"
                          type="number"
                          min={0}
                          step="any"
                          aria-label={`Giá gốc của ${v.name}`}
                          value={v.oldPrice ?? ""}
                          onChange={(e) => updateVariation(index, { oldPrice: e.target.value === "" ? null : Number(e.target.value) })}
                        />
                      </TableCell>
                      <TableCell className="px-3 py-2">
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon-sm"
                          className="text-destructive hover:text-destructive"
                          aria-label={`Xoá biến thể ${v.name}`}
                          onClick={() => onChange({ variations: variations.filter((_, i) => i !== index) })}
                        >
                          <Trash2Icon />
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">Chưa có biến thể. Bấm “Tạo tất cả biến thể” hoặc thêm từng biến thể ở trên.</p>
          )}
        </div>
      ) : (
        <p className="text-sm text-muted-foreground">Sản phẩm không có biến thể. Thêm tuỳ chọn như Kích cỡ hoặc Màu sắc nếu khách cần chọn.</p>
      )}
    </div>
  )
}

/* ---------- Attributes ---------- */

type AttributeRow = { id: number; name: string; groupName: string }

export function AttributesEditor({ attributes, onChange }: { attributes: ProductAttribute[]; onChange: (next: ProductAttribute[]) => void }) {
  const all = useQuery({ queryKey: ["product-attributes"], queryFn: () => api<AttributeRow[]>("/api/product-attributes") })
  const templates = useQuery({ queryKey: ["product-templates"], queryFn: () => api<Named[]>("/api/product-templates") })
  const [adding, setAdding] = useState("")
  const [template, setTemplate] = useState("")
  const available = (all.data ?? []).filter((a) => !attributes.some((x) => x.id === a.id))
  const groups = [...new Set(available.map((a) => a.groupName))]

  const add = () => {
    const a = available.find((x) => String(x.id) === adding)
    if (!a) return
    onChange([...attributes, { id: a.id, attributeValueId: 0, name: a.name, groupName: a.groupName, value: "" }])
    setAdding("")
  }

  const applyTemplate = async () => {
    if (!template) return
    const t = await api<{ attributes: ProductAttribute[] }>(`/api/product-templates/${template}`)
    const toAdd = t.attributes.filter((a) => !attributes.some((x) => x.id === a.id)).map((a) => ({ ...a, attributeValueId: 0, value: "" }))
    onChange([...attributes, ...toAdd])
    toast.success(toAdd.length ? `Đã thêm ${toAdd.length} thuộc tính từ mẫu` : "Sản phẩm đã có đủ thuộc tính của mẫu này")
    setTemplate("")
  }

  return (
    <div className="grid gap-3">
      {attributes.length ? (
        <ul className="grid gap-2">
          {attributes.map((a, index) => (
            <li key={a.id} className="grid items-center gap-2 sm:grid-cols-[12rem_minmax(0,1fr)_auto]">
              <label htmlFor={`attr-${a.id}`} className="text-sm">
                <span className="font-medium">{a.name}</span>
                {a.groupName ? <span className="block text-xs text-muted-foreground">{a.groupName}</span> : null}
              </label>
              <Input id={`attr-${a.id}`} value={a.value ?? ""} placeholder="Giá trị" onChange={(e) => onChange(attributes.map((x, i) => (i === index ? { ...x, value: e.target.value } : x)))} />
              <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive" aria-label={`Bỏ thuộc tính ${a.name}`} onClick={() => onChange(attributes.filter((_, i) => i !== index))}>
                <Trash2Icon />
              </Button>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">Chưa có thuộc tính. Thuộc tính hiện thành bảng thông số trên trang sản phẩm.</p>
      )}
      <div className="flex flex-wrap items-center gap-2">
        <NativeSelect aria-label="Chọn thuộc tính" className="w-56" value={adding} onChange={(e) => setAdding(e.target.value)}>
          <NativeSelectOption value="">{all.data?.length === 0 ? "Chưa tạo thuộc tính nào" : "— Chọn thuộc tính —"}</NativeSelectOption>
          {groups.map((g) => (
            <optgroup key={g} label={g}>
              {available
                .filter((a) => a.groupName === g)
                .map((a) => (
                  <NativeSelectOption key={a.id} value={a.id}>
                    {a.name}
                  </NativeSelectOption>
                ))}
            </optgroup>
          ))}
        </NativeSelect>
        <Button type="button" variant="outline" size="sm" disabled={!adding} onClick={add}>
          <PlusIcon aria-hidden /> Thêm
        </Button>
        {templates.data?.length ? (
          <>
            <NativeSelect aria-label="Chọn mẫu sản phẩm" className="w-48" value={template} onChange={(e) => setTemplate(e.target.value)}>
              <NativeSelectOption value="">— Mẫu sản phẩm —</NativeSelectOption>
              {templates.data.map((t) => (
                <NativeSelectOption key={t.id} value={t.id}>
                  {t.name}
                </NativeSelectOption>
              ))}
            </NativeSelect>
            <Button type="button" variant="outline" size="sm" disabled={!template} onClick={applyTemplate}>
              Áp dụng mẫu
            </Button>
          </>
        ) : null}
      </div>
    </div>
  )
}

/* ---------- Product pickers (related, cross-sell, widgets, cart rules) ---------- */

export function ProductPicker({
  label,
  value,
  onChange,
  excludeId,
}: {
  label: string
  value: ProductLink[]
  onChange: (next: ProductLink[]) => void
  excludeId?: number
}) {
  const [term, setTerm] = useState("")
  const [debounced, setDebounced] = useState("")
  const [open, setOpen] = useState(false)
  const boxRef = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const t = setTimeout(() => setDebounced(term.trim()), 250)
    return () => clearTimeout(t)
  }, [term])
  useEffect(() => {
    const close = (e: MouseEvent) => boxRef.current && !boxRef.current.contains(e.target as Node) && setOpen(false)
    document.addEventListener("mousedown", close)
    return () => document.removeEventListener("mousedown", close)
  }, [])
  const results = useQuery({
    queryKey: ["product-quick-search", debounced],
    queryFn: () => api<Named[]>(`/api/products/quick-search?name=${encodeURIComponent(debounced)}`),
    enabled: debounced.length > 1,
  })
  const choices = (results.data ?? []).filter((p) => p.id !== excludeId && !value.some((v) => v.id === p.id))

  return (
    <div className="grid gap-2">
      <div ref={boxRef} className="relative">
        <SearchIcon className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" aria-hidden />
        <Input
          aria-label={label}
          placeholder="Gõ tên sản phẩm để tìm…"
          className="pl-8"
          value={term}
          onFocus={() => setOpen(true)}
          onChange={(e) => {
            setTerm(e.target.value)
            setOpen(true)
          }}
        />
        {open && debounced.length > 1 ? (
          <ul className="absolute z-20 mt-1 max-h-60 w-full overflow-y-auto rounded-lg border bg-popover p-1 shadow-md" role="listbox" aria-label="Kết quả tìm sản phẩm">
            {results.isLoading ? <li className="px-2 py-1.5 text-sm text-muted-foreground">Đang tìm…</li> : null}
            {!results.isLoading && choices.length === 0 ? <li className="px-2 py-1.5 text-sm text-muted-foreground">Không tìm thấy sản phẩm phù hợp.</li> : null}
            {choices.map((p) => (
              <li key={p.id}>
                <button
                  type="button"
                  role="option"
                  aria-selected={false}
                  className="w-full rounded-md px-2 py-1.5 text-left text-sm hover:bg-muted"
                  onClick={() => {
                    onChange([...value, { id: p.id, name: p.name, isPublished: true }])
                    setTerm("")
                    setOpen(false)
                  }}
                >
                  {p.name}
                </button>
              </li>
            ))}
          </ul>
        ) : null}
      </div>
      {value.length ? (
        <ul className="flex flex-wrap gap-1.5">
          {value.map((p) => (
            <li key={p.id}>
              <Badge variant="secondary" className="gap-1 py-1 pr-1 pl-2 text-sm">
                {p.name}
                <button type="button" className="grid size-4 place-items-center rounded-full hover:bg-foreground/10" aria-label={`Bỏ ${p.name}`} onClick={() => onChange(value.filter((x) => x.id !== p.id))}>
                  <XIcon className="size-3" />
                </button>
              </Badge>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">Chưa chọn sản phẩm nào.</p>
      )}
    </div>
  )
}
