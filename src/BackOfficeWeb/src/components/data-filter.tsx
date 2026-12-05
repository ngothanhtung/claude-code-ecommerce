import { useQuery } from "@tanstack/react-query"
import { CalendarIcon, ListFilterIcon, SearchIcon, XIcon } from "lucide-react"
import { useEffect, useState, type ReactNode } from "react"
import type { DateRange } from "react-day-picker"
import { locale, t } from "@/lib/i18n"
import { DATE_PRESETS, splitRange, type FilterDef, type FilterOption, type UrlFilters } from "@/lib/filters"
import { Button } from "@/components/ui/button"
import { ButtonGroup, ButtonGroupText } from "@/components/ui/button-group"
import { Calendar } from "@/components/ui/calendar"
import { calendarLocale } from "@/lib/calendar"
import { Command, CommandEmpty, CommandGroup, CommandInput, CommandItem, CommandList, CommandSeparator } from "@/components/ui/command"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu"
import { Field, FieldLabel } from "@/components/ui/field"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover"
import { NumberInput } from "@/components/number-input"

/*
  Filter bar of a list, laid out like the Medusa admin: one chip per active filter ("Trạng thái | là |
  Đang bán, Đang ẩn | ×"), "Thêm bộ lọc" for the others and "Xoá tất cả". Values live in the URL
  (lib/filters.ts) and are applied by the server.
*/

const dayFormat = new Intl.DateTimeFormat(locale, { day: "2-digit", month: "2-digit", year: "numeric" })
const toIsoDay = (date: Date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`
const fromIsoDay = (value: string) => (/^\d{4}-\d{2}-\d{2}$/.test(value) ? new Date(`${value}T00:00:00`) : undefined)

/** Options of a multi filter (static or loaded once and cached). */
function useOptions(def: FilterDef): { options: FilterOption[]; loading: boolean } {
  const load = def.type === "multi" ? def.load : undefined
  const query = useQuery({ queryKey: ["filter-options", def.key], queryFn: () => load!(), enabled: !!load, staleTime: 5 * 60_000 })
  if (def.type !== "multi") return { options: [], loading: false }
  return { options: def.options ?? query.data ?? [], loading: !!load && query.isLoading }
}

function summary(def: FilterDef, raw: string, options: FilterOption[]): string {
  if (def.type === "multi") {
    const labels = raw.split(",").map((v) => options.find((o) => o.value === v)?.label ?? v)
    return labels.length > 2 ? t("{0} + {1}", [labels.slice(0, 2).join(", "), labels.length - 2]) : labels.join(", ")
  }
  if (def.type === "date") {
    const preset = DATE_PRESETS.find((p) => p.value === raw)
    if (preset) return preset.label
    const [from, to] = splitRange(raw).map(fromIsoDay)
    return `${from ? dayFormat.format(from) : "…"} – ${to ? dayFormat.format(to) : "…"}`
  }
  const [min, max] = splitRange(raw)
  const show = (v: string) => (v ? (def.format ? def.format(Number(v)) : Number(v).toLocaleString(locale)) : "…")
  return `${show(min)} – ${show(max)}`
}

function MultiEditor({ def, raw, onChange }: { def: FilterDef; raw: string; onChange: (value: string | undefined) => void }) {
  const { options, loading } = useOptions(def)
  const picked = new Set(raw ? raw.split(",") : [])
  const toggle = (value: string) => {
    const next = new Set(picked)
    if (next.has(value)) next.delete(value)
    else next.add(value)
    onChange(next.size ? [...next].join(",") : undefined)
  }
  return (
    <Command>
      {options.length > 7 ? <CommandInput placeholder={t("Tìm {0}…", [def.label.toLowerCase()])} /> : null}
      <CommandList>
        <CommandEmpty>{loading ? t("Đang tải…") : t("Không có kết quả.")}</CommandEmpty>
        <CommandGroup>
          {options.map((o) => (
            <CommandItem key={o.value} value={`${o.label} ${o.value}`} data-checked={picked.has(o.value)} onSelect={() => toggle(o.value)}>
              <span style={o.depth ? { paddingLeft: o.depth * 12 } : undefined}>{o.label}</span>
            </CommandItem>
          ))}
        </CommandGroup>
      </CommandList>
    </Command>
  )
}

function DateEditor({ raw, onChange }: { raw: string; onChange: (value: string | undefined) => void }) {
  const isPreset = DATE_PRESETS.some((p) => p.value === raw)
  const [custom, setCustom] = useState(!!raw && !isPreset)
  const [from, to] = splitRange(isPreset ? "" : raw).map(fromIsoDay)
  const [range, setRange] = useState<DateRange | undefined>(from || to ? { from, to } : undefined)

  if (custom) {
    return (
      <div className="grid gap-2 p-2">
        <Calendar
          mode="range"
          numberOfMonths={2}
          {...calendarLocale}
          defaultMonth={range?.from}
          selected={range}
          // react-day-picker reports the first click as a one-day range, so nothing applies until "Áp dụng".
          onSelect={setRange}
        />
        <div className="flex items-center justify-between gap-2">
          <Button type="button" variant="ghost" size="sm" onClick={() => setCustom(false)}>
            {t("Chọn nhanh")}
          </Button>
          <span className="text-sm text-muted-foreground">
            {range?.from ? `${dayFormat.format(range.from)} – ${range.to ? dayFormat.format(range.to) : "…"}` : t("Chọn ngày bắt đầu và kết thúc")}
          </span>
          <Button type="button" size="sm" disabled={!range?.from} onClick={() => range?.from && onChange(`${toIsoDay(range.from)}..${toIsoDay(range.to ?? range.from)}`)}>
            {t("Áp dụng")}
          </Button>
        </div>
      </div>
    )
  }
  return (
    <Command>
      <CommandList>
        <CommandGroup>
          {DATE_PRESETS.map((p) => (
            <CommandItem key={p.value} value={p.value} data-checked={raw === p.value} onSelect={() => onChange(p.value)}>
              {p.label}
            </CommandItem>
          ))}
        </CommandGroup>
        <CommandSeparator />
        <CommandGroup>
          <CommandItem value="custom" data-checked={!!raw && !isPreset} onSelect={() => setCustom(true)}>
            <CalendarIcon aria-hidden /> {t("Tuỳ chọn…")}
          </CommandItem>
        </CommandGroup>
      </CommandList>
    </Command>
  )
}

function RangeEditor({ def, raw, onChange }: { def: FilterDef; raw: string; onChange: (value: string | undefined) => void }) {
  const [min, setMin] = useState(splitRange(raw)[0])
  const [max, setMax] = useState(splitRange(raw)[1])
  const apply = () => onChange(min || max ? `${min}..${max}` : undefined)
  return (
    <form
      className="grid gap-3 p-3"
      onSubmit={(event) => {
        event.preventDefault()
        apply()
      }}
    >
      <Field>
        <FieldLabel htmlFor={`${def.key}-min`}>{t("Từ")}</FieldLabel>
        <NumberInput id={`${def.key}-min`} decimals={4} value={min === "" ? null : Number(min)} onValueChange={(v) => setMin(v === null ? "" : String(v))} />
      </Field>
      <Field>
        <FieldLabel htmlFor={`${def.key}-max`}>{t("Đến")}</FieldLabel>
        <NumberInput id={`${def.key}-max`} decimals={4} value={max === "" ? null : Number(max)} onValueChange={(v) => setMax(v === null ? "" : String(v))} />
      </Field>
      <Button type="submit" size="sm">
        {t("Áp dụng")}
      </Button>
    </form>
  )
}

/** One chip. A chip just added from "Thêm bộ lọc" opens its picker and disappears if closed without a value. */
function FilterChip({ def, raw, autoOpen, onChange, onDismiss }: { def: FilterDef; raw: string; autoOpen: boolean; onChange: (value: string | undefined) => void; onDismiss: () => void }) {
  const [open, setOpen] = useState(autoOpen)
  const { options } = useOptions(def)
  const change = (value: string | undefined) => {
    onChange(value)
    // Lists stay open for picking several values; dates and ranges close once set.
    if (def.type !== "multi" && value) setOpen(false)
  }
  return (
    <ButtonGroup>
      <ButtonGroupText>
        {def.label}
        {raw ? <span className="font-normal text-muted-foreground">{t("là")}</span> : null}
      </ButtonGroupText>
      <Popover
        open={open}
        onOpenChange={(next) => {
          setOpen(next)
          // Closing ends "adding" (a chip without a value then disappears).
          if (!next) onDismiss()
        }}
      >
        <PopoverTrigger render={<Button variant="outline" />}>{raw ? summary(def, raw, options) : t("Chọn…")}</PopoverTrigger>
        <PopoverContent align="start" className="w-auto min-w-56 p-0">
          {def.type === "multi" ? (
            <MultiEditor def={def} raw={raw} onChange={change} />
          ) : def.type === "date" ? (
            <DateEditor raw={raw} onChange={change} />
          ) : (
            <RangeEditor def={def} raw={raw} onChange={change} />
          )}
        </PopoverContent>
      </Popover>
      <Button variant="outline" size="icon" aria-label={t("Bỏ bộ lọc {0}", [def.label])} onClick={() => (raw ? onChange(undefined) : onDismiss())}>
        <XIcon />
      </Button>
    </ButtonGroup>
  )
}

/** Chips + "Thêm bộ lọc" + "Xoá tất cả"; `children` (e.g. the search box) goes to the right. */
export function FilterBar({ defs, filters, children }: { defs: FilterDef[]; filters: UrlFilters; children?: ReactNode }) {
  const [adding, setAdding] = useState<string | null>(null)
  const active = defs.filter((d) => filters.values[d.key] || d.key === adding)
  const available = defs.filter((d) => !active.includes(d))
  const any = Object.keys(filters.values).length > 0

  return (
    <div className="flex flex-wrap items-center gap-2">
      {active.map((def) => (
        <FilterChip
          key={def.key}
          def={def}
          raw={filters.values[def.key] ?? ""}
          autoOpen={def.key === adding}
          // "adding" is cleared when the picker closes, not here: the URL updates a render later, and
          // clearing it now would unmount the chip (and close its picker) for that render.
          onChange={(value) => filters.set(def.key, value)}
          onDismiss={() => setAdding(null)}
        />
      ))}
      {available.length ? (
        <DropdownMenu>
          <DropdownMenuTrigger render={<Button variant="outline" />}>
            <ListFilterIcon data-icon="inline-start" /> {t("Thêm bộ lọc")}
          </DropdownMenuTrigger>
          <DropdownMenuContent align="start" className="w-48">
            {available.map((def) => (
              <DropdownMenuItem key={def.key} onClick={() => setAdding(def.key)}>
                {def.label}
              </DropdownMenuItem>
            ))}
          </DropdownMenuContent>
        </DropdownMenu>
      ) : null}
      {any ? (
        <Button variant="ghost" onClick={filters.clear}>
          {t("Xoá tất cả")}
        </Button>
      ) : null}
      {children ? <div className="ml-auto flex items-center gap-2">{children}</div> : null}
    </div>
  )
}

/** Search box of a filtered list: applies 300 ms after typing (no submit button), follows URL changes. */
export function SearchInput({ value, onChange, label, placeholder }: { value: string; onChange: (value: string) => void; label: string; placeholder?: string }) {
  const [draft, setDraft] = useState(value)
  const [synced, setSynced] = useState(value)
  if (value !== synced) {
    setSynced(value)
    setDraft(value)
  }
  useEffect(() => {
    if (draft.trim() === value) return
    const timer = setTimeout(() => onChange(draft.trim()), 300)
    return () => clearTimeout(timer)
  }, [draft, value, onChange])
  return (
    <InputGroup className="w-64">
      <InputGroupInput type="search" aria-label={label} placeholder={placeholder ?? t("Tìm kiếm")} value={draft} onChange={(e) => setDraft(e.target.value)} />
      <InputGroupAddon>
        <SearchIcon />
      </InputGroupAddon>
    </InputGroup>
  )
}
