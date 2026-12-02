import { useQuery } from "@tanstack/react-query"
import { ImagePlusIcon, PlusIcon, SparklesIcon, Trash2Icon } from "lucide-react"
import { Fragment, useEffect, useMemo, useState, type KeyboardEvent } from "react"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { Label } from "@/components/ui/label"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import {
  Combobox,
  ComboboxChip,
  ComboboxChips,
  ComboboxChipsInput,
  ComboboxContent,
  ComboboxEmpty,
  ComboboxItem,
  ComboboxList,
  ComboboxValue,
  useComboboxAnchor,
} from "@/components/ui/combobox"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Field as UiField, FieldContent, FieldDescription, FieldLabel } from "@/components/ui/field"
import { t } from "@/lib/i18n"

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
  !hasVariations || window.confirm(t("Thêm hoặc bỏ tuỳ chọn sẽ xoá toàn bộ biến thể hiện có. Tiếp tục?"))

/* ---------- Options and variations ---------- */

/** Base UI clears a multiple combobox on Escape; in these forms Escape should only close the popup. */
function keepOnEscape(reason: string, apply: () => void) {
  if (reason !== "escape-key") apply()
}

/** Option values as chips; type a value and press Enter to add it. Values are plain text (no color swatches). */
function ValueChips({ id, option, onChange }: { id: string; option: ProductOption; onChange: (values: OptionValue[]) => void }) {
  const [draft, setDraft] = useState("")

  const add = () => {
    const key = draft.trim()
    if (!key) return
    if (option.values.some((v) => v.key.toLowerCase() === key.toLowerCase())) {
      toast.error(t("“{0}” đã có trong {1}.", [key, option.name]))
      return
    }
    onChange([...option.values, { key, display: key }])
    setDraft("")
  }

  return (
    <Combobox
      multiple
      items={option.values}
      value={option.values}
      onValueChange={(next: OptionValue[], details) => keepOnEscape(details.reason, () => onChange(next))}
      inputValue={draft}
      // A multiple combobox clears the typed text when its popup closes ("input-clear", e.g. clicking
      // elsewhere); keep it so Enter can still add it.
      onInputValueChange={(next, details) => {
        if (details.reason !== "input-clear") setDraft(next)
      }}
      itemToStringLabel={(v: OptionValue) => v.key}
      isItemEqualToValue={(x: OptionValue, y: OptionValue) => x.key === y.key}
    >
      <ComboboxChips className="w-full">
        <ComboboxValue>
          {(values: OptionValue[]) => (
            <Fragment>
              {values.map((v) => (
                <ComboboxChip key={v.key}>{v.key}</ComboboxChip>
              ))}
              <ComboboxChipsInput
                id={id}
                placeholder={t("Gõ giá trị rồi nhấn Enter, ví dụ S, M, L")}
                onKeyDown={(e: KeyboardEvent<HTMLInputElement>) => {
                  if (e.key === "Enter") {
                    e.preventDefault()
                    add()
                  }
                }}
              />
            </Fragment>
          )}
        </ComboboxValue>
      </ComboboxChips>
    </Combobox>
  )
}

/** Variant SKU = the product's SKU + "-01", "-02", … (left empty while the product has no SKU). */
function variantSku(baseSku: string | null, n: number) {
  const base = baseSku?.trim()
  return base ? `${base}-${String(n).padStart(2, "0")}` : null
}

/** Next free suffix number: after the highest "-NN" already used with this SKU, and never below the row count. */
function nextSkuNumber(baseSku: string | null, variations: ProductVariation[]) {
  const prefix = `${baseSku?.trim()}-`
  const used = variations.map((v) => (v.sku?.startsWith(prefix) ? Number(v.sku.slice(prefix.length)) : Number.NaN)).filter(Number.isInteger)
  return Math.max(variations.length, ...used) + 1
}

function buildVariation(productName: string, base: { sku: string | null; price: number; oldPrice: number | null }, combos: OptionCombination[]): ProductVariation {
  const values = combos.map((c) => c.value)
  return {
    id: 0,
    name: `${productName} ${values.join(" ")}`.trim(),
    normalizedName: values.join("-"),
    sku: base.sku,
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
    <label htmlFor={id} className="grid size-10 cursor-pointer place-items-center overflow-hidden rounded-md border border-dashed bg-muted/40 hover:border-primary" title={t("Ảnh biến thể")}>
      {src ? <img src={src} alt="" className="size-full object-cover" /> : <ImagePlusIcon className="size-4 text-muted-foreground" aria-hidden />}
      <span className="sr-only">{t("Chọn ảnh cho")}{" "}{variation.name}</span>
      <input id={id} type="file" accept="image/png,image/jpeg,image/gif,image/webp" className="sr-only" onChange={(e) => e.target.files?.[0] && onPick(e.target.files[0])} />
    </label>
  )
}

export function VariationsEditor({
  productName,
  baseSku,
  basePrice,
  baseOldPrice,
  options,
  variations,
  onChange,
}: {
  productName: string
  baseSku: string | null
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
      toast.error(t("Mỗi tuỳ chọn cần ít nhất một giá trị."))
      return
    }
    if (variations.length && !window.confirm(t("Tạo lại sẽ thay thế toàn bộ biến thể hiện có. Tiếp tục?"))) return
    const out: ProductVariation[] = []
    const walk = (index: number, acc: OptionCombination[]) => {
      if (index === options.length) {
        out.push(buildVariation(productName, { sku: variantSku(baseSku, out.length + 1), price: basePrice, oldPrice: baseOldPrice }, acc))
        return
      }
      for (const v of options[index].values) walk(index + 1, [...acc, { optionId: options[index].id, optionName: options[index].name, value: v.key, sortIndex: index }])
    }
    walk(0, [])
    onChange({ variations: out })
    toast.success(t("Đã tạo {0} biến thể", [out.length]))
  }

  const addManual = () => {
    if (options.some((o) => !manual[o.name])) {
      toast.error(t("Chọn đủ giá trị cho mọi tuỳ chọn."))
      return
    }
    const v = buildVariation(
      productName,
      { sku: variantSku(baseSku, nextSkuNumber(baseSku, variations)), price: basePrice, oldPrice: baseOldPrice },
      options.map((o, i) => ({ optionId: o.id, optionName: o.name, value: manual[o.name], sortIndex: i }))
    )
    if (variations.some((x) => x.normalizedName === v.normalizedName)) {
      toast.error(t("Biến thể {0} đã có.", [v.normalizedName]))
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
            {/* Option name, on the same line as the "Giá trị" label. */}
            <span className="text-sm leading-snug font-medium">{o.name}</span>
            <div className="grid min-w-0 content-start gap-1.5">
              <Label htmlFor={`option-values-${o.id}`}>{t("Giá trị")}</Label>
              <ValueChips
                id={`option-values-${o.id}`}
                option={o}
                // Text only: editing an older "color" option turns it into plain text values.
                onChange={(values) => updateOption(o.id, { displayType: "text", values: values.map((v) => ({ ...v, display: v.key })) })}
              />
            </div>
            <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive sm:mt-5.5" aria-label={t("Bỏ tuỳ chọn {0}", [o.name])} onClick={() => removeOption(o.id)}>
              <Trash2Icon />
            </Button>
          </div>
        ))}
        <div className="flex flex-wrap items-center gap-2">
          <NativeSelect aria-label={t("Chọn tuỳ chọn để thêm")} className="w-56" value={adding} onChange={(e) => setAdding(e.target.value)}>
            <NativeSelectOption value="">{available.length ? t("— Chọn tuỳ chọn —") : t("Đã thêm hết tuỳ chọn")}</NativeSelectOption>
            {available.map((o) => (
              <NativeSelectOption key={o.id} value={o.id}>
                {o.name}
              </NativeSelectOption>
            ))}
          </NativeSelect>
          <Button type="button" variant="outline" size="sm" disabled={!adding} onClick={addOption}>
            <PlusIcon aria-hidden /> {t("Thêm tuỳ chọn")}
          </Button>
          {options.length ? (
            <Button type="button" size="sm" onClick={generate}>
              <SparklesIcon aria-hidden /> {t("Tạo tất cả biến thể")}
            </Button>
          ) : null}
        </div>
      </div>

      {options.length ? (
        <div className="grid gap-3">
          <div className="flex flex-wrap items-end gap-2 rounded-lg bg-muted/40 p-3">
            {options.map((o) => (
              <UiField key={o.id} className="w-auto">
                <FieldLabel htmlFor={`manual-${o.id}`}>{o.name}</FieldLabel>
                <NativeSelect id={`manual-${o.id}`} className="w-36" value={manual[o.name] ?? ""} onChange={(e) => setManual({ ...manual, [o.name]: e.target.value })}>
                  <NativeSelectOption value="">{t("— Chọn —")}</NativeSelectOption>
                  {o.values.map((v) => (
                    <NativeSelectOption key={v.key} value={v.key}>
                      {v.key}
                    </NativeSelectOption>
                  ))}
                </NativeSelect>
              </UiField>
            ))}
            <Button type="button" variant="outline" size="sm" onClick={addManual}>
              {t("Thêm biến thể này")}
            </Button>
          </div>

          {variations.length ? (
            <div className="overflow-x-auto rounded-lg border">
              <Table aria-label={t("Biến thể")}>
                <TableHeader>
                  <TableRow className="bg-muted/50 hover:bg-muted/50">
                    <TableHead className="w-12 px-3">{t("Ảnh")}</TableHead>
                    {/* One column per option (Color, Size, …), like the option rows above. */}
                    {options.map((o) => (
                      <TableHead key={o.id} className="px-3">
                        {o.name}
                      </TableHead>
                    ))}
                    <TableHead className="px-3">SKU</TableHead>
                    <TableHead className="px-3">{t("Giá bán")}</TableHead>
                    <TableHead className="px-3">{t("Giá gốc")}</TableHead>
                    <TableHead className="w-10 px-3">
                      <span className="sr-only">{t("Xoá")}</span>
                    </TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {variations.map((v, index) => (
                    <TableRow key={v.normalizedName}>
                      <TableCell className="px-3 py-2">
                        <VariationThumb variation={v} onPick={(file) => updateVariation(index, { thumbnailImage: file })} />
                      </TableCell>
                      {options.map((o, i) => (
                        <TableCell key={o.id} className="px-3 py-2">
                          <div className="font-medium">{v.optionCombinations.find((c) => c.optionId === o.id)?.value ?? "—"}</div>
                          {i === 0 ? <div className="text-xs text-muted-foreground">{v.id ? `#${v.id}` : t("Mới")}</div> : null}
                        </TableCell>
                      ))}
                      <TableCell className="px-3 py-2">
                        <Input className="w-32" aria-label={t("SKU của {0}", [v.name])} value={v.sku ?? ""} onChange={(e) => updateVariation(index, { sku: e.target.value || null })} />
                      </TableCell>
                      <TableCell className="px-3 py-2">
                        <Input
                          className="w-32"
                          type="number"
                          min={0}
                          step="any"
                          aria-label={t("Giá của {0}", [v.name])}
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
                          aria-label={t("Giá gốc của {0}", [v.name])}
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
                          aria-label={t("Xoá biến thể {0}", [v.name])}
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
            <p className="text-sm text-muted-foreground">{t("Chưa có biến thể. Bấm “Tạo tất cả biến thể” hoặc thêm từng biến thể ở trên.")}</p>
          )}
        </div>
      ) : (
        <p className="text-sm text-muted-foreground">{t("Sản phẩm không có biến thể. Thêm tuỳ chọn như Kích cỡ hoặc Màu sắc nếu khách cần chọn.")}</p>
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
    const tpl = await api<{ attributes: ProductAttribute[] }>(`/api/product-templates/${template}`)
    const toAdd = tpl.attributes.filter((a) => !attributes.some((x) => x.id === a.id)).map((a) => ({ ...a, attributeValueId: 0, value: "" }))
    onChange([...attributes, ...toAdd])
    toast.success(toAdd.length ? t("Đã thêm {0} thuộc tính từ mẫu", [toAdd.length]) : t("Sản phẩm đã có đủ thuộc tính của mẫu này"))
    setTemplate("")
  }

  return (
    <div className="grid gap-3">
      {attributes.length ? (
        <ul className="grid gap-2">
          {attributes.map((a, index) => (
            <li key={a.id} className="grid items-center gap-2 sm:grid-cols-[12rem_minmax(0,1fr)_auto]">
              <FieldContent>
                <FieldLabel htmlFor={`attr-${a.id}`}>{a.name}</FieldLabel>
                {a.groupName ? <FieldDescription>{a.groupName}</FieldDescription> : null}
              </FieldContent>
              <Input id={`attr-${a.id}`} value={a.value ?? ""} placeholder={t("Giá trị")} onChange={(e) => onChange(attributes.map((x, i) => (i === index ? { ...x, value: e.target.value } : x)))} />
              <Button type="button" variant="ghost" size="icon-sm" className="text-destructive hover:text-destructive" aria-label={t("Bỏ thuộc tính {0}", [a.name])} onClick={() => onChange(attributes.filter((_, i) => i !== index))}>
                <Trash2Icon />
              </Button>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">{t("Chưa có thuộc tính. Thuộc tính hiện thành bảng thông số trên trang sản phẩm.")}</p>
      )}
      <div className="flex flex-wrap items-center gap-2">
        <NativeSelect aria-label={t("Chọn thuộc tính")} className="w-56" value={adding} onChange={(e) => setAdding(e.target.value)}>
          <NativeSelectOption value="">{all.data?.length === 0 ? t("Chưa tạo thuộc tính nào") : t("— Chọn thuộc tính —")}</NativeSelectOption>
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
          <PlusIcon aria-hidden /> {t("Thêm")}
        </Button>
        {templates.data?.length ? (
          <>
            <NativeSelect aria-label={t("Chọn mẫu sản phẩm")} className="w-48" value={template} onChange={(e) => setTemplate(e.target.value)}>
              <NativeSelectOption value="">{t("— Mẫu sản phẩm —")}</NativeSelectOption>
              {templates.data.map((tpl) => (
                <NativeSelectOption key={tpl.id} value={tpl.id}>
                  {tpl.name}
                </NativeSelectOption>
              ))}
            </NativeSelect>
            <Button type="button" variant="outline" size="sm" disabled={!template} onClick={applyTemplate}>
              {t("Áp dụng mẫu")}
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
  const anchor = useComboboxAnchor()
  const [term, setTerm] = useState("")
  const [debounced, setDebounced] = useState("")
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(term.trim()), 250)
    return () => clearTimeout(timer)
  }, [term])
  const results = useQuery({
    queryKey: ["product-quick-search", debounced],
    queryFn: () => api<Named[]>(`/api/products/quick-search?name=${encodeURIComponent(debounced)}`),
    enabled: debounced.length > 1,
  })
  // Selected products stay in the list so their chips resolve; the server does the filtering.
  const found: ProductLink[] = (results.data ?? [])
    .filter((p) => p.id !== excludeId && !value.some((v) => v.id === p.id))
    .map((p) => ({ id: p.id, name: p.name, isPublished: true }))
  const empty = debounced.length < 2 ? t("Gõ ít nhất 2 ký tự để tìm.") : results.isLoading ? t("Đang tìm…") : t("Không tìm thấy sản phẩm phù hợp.")

  return (
    <Combobox
      multiple
      autoHighlight
      items={[...value, ...found]}
      filter={null}
      value={value}
      onValueChange={(next: ProductLink[], details) => keepOnEscape(details.reason, () => onChange(next))}
      inputValue={term}
      onInputValueChange={setTerm}
      itemToStringLabel={(p: ProductLink) => p.name}
      isItemEqualToValue={(a: ProductLink, b: ProductLink) => a.id === b.id}
    >
      <ComboboxChips ref={anchor} className="w-full">
        <ComboboxValue>
          {(selected: ProductLink[]) => (
            <Fragment>
              {selected.map((p) => (
                <ComboboxChip key={p.id}>{p.name}</ComboboxChip>
              ))}
              <ComboboxChipsInput aria-label={label} placeholder={selected.length ? "" : t("Gõ tên sản phẩm để tìm…")} />
            </Fragment>
          )}
        </ComboboxValue>
      </ComboboxChips>
      <ComboboxContent anchor={anchor}>
        <ComboboxEmpty>{empty}</ComboboxEmpty>
        <ComboboxList>
          {(p: ProductLink) => (
            <ComboboxItem key={p.id} value={p}>
              {p.name}
            </ComboboxItem>
          )}
        </ComboboxList>
      </ComboboxContent>
    </Combobox>
  )
}
