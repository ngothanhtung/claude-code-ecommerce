import { useLayoutEffect, useRef, useState, type ComponentProps, type KeyboardEvent } from "react"
import { Input } from "@/components/ui/input"
import { InputGroupInput } from "@/components/ui/input-group"
import { useCurrency } from "@/lib/format"

/*
  Number field that shows thousands and decimal separators while typing (store currency culture, e.g. vi-VN
  "1.234.567,5", the same as money shown in the admin). A text input with inputMode="decimal": the value is a
  number (or null when empty), the caret stays where the user types, "." and "," both type the decimal
  separator (thousands separators are inserted by the field), and Backspace/Delete on a thousands separator
  removes the digit beside it. Every admin number field uses it; never a native type="number" input.
*/

type Separators = { group: string; decimal: string }

const separatorsCache = new Map<string, Separators>()

function separatorsOf(culture: string): Separators {
  let found = separatorsCache.get(culture)
  if (!found) {
    let parts: Intl.NumberFormatPart[] = []
    try {
      parts = new Intl.NumberFormat(culture).formatToParts(1234567.5)
    } catch {
      parts = new Intl.NumberFormat("en-US").formatToParts(1234567.5)
    }
    found = { group: parts.find((p) => p.type === "group")?.value ?? ",", decimal: parts.find((p) => p.type === "decimal")?.value ?? "." }
    separatorsCache.set(culture, found)
  }
  return found
}

const groupDigits = (digits: string, group: string) => (group ? digits.replace(/\B(?=(\d{3})+(?!\d))/g, group) : digits)

/** Display text of a number: grouped integer part, at most `decimals` fraction digits (trailing zeros dropped). */
function formatNumber(value: number | null | undefined, decimals: number, { group, decimal }: Separators) {
  if (value === null || value === undefined || !Number.isFinite(value)) return ""
  const [int, frac = ""] = Math.abs(value).toFixed(decimals).split(".")
  const fraction = frac.replace(/0+$/, "")
  return `${value < 0 ? "-" : ""}${groupDigits(int, group)}${fraction ? decimal + fraction : ""}`
}

type Cleaned = { text: string; caret: number; value: number | null }

/**
 * Re-formats what the user typed: keeps digits, one decimal separator (when decimals > 0) and a leading minus
 * (when allowed), regroups the integer part and maps the caret to the same digit as before.
 */
function clean(raw: string, caret: number, decimals: number, allowNegative: boolean, sep: Separators): Cleaned {
  const isKept = (ch: string) => /\d/.test(ch) || ch === sep.decimal || ch === "-"
  let before = 0
  for (let i = 0; i < caret && i < raw.length; i++) if (isKept(raw[i])) before++

  let negative = false
  let int = ""
  let frac = ""
  let hasDecimal = false
  for (const ch of raw) {
    if (/\d/.test(ch)) {
      if (hasDecimal) frac += ch
      else int += ch
    } else if (ch === sep.decimal && decimals > 0 && !hasDecimal) {
      hasDecimal = true
    } else if (ch === "-" && allowNegative && !negative && int === "" && !hasDecimal) {
      negative = true
    }
  }
  frac = frac.slice(0, decimals)
  int = int.replace(/^0+(?=\d)/, "")
  if (hasDecimal && int === "") int = "0"

  const text = `${negative ? "-" : ""}${groupDigits(int, sep.group)}${hasDecimal ? sep.decimal + frac : ""}`
  let position = 0
  for (let seen = 0; position < text.length && seen < before; position++) if (isKept(text[position])) seen++
  const value = int === "" && frac === "" ? null : Number(`${negative ? "-" : ""}${int || "0"}.${frac || "0"}`)
  return { text, caret: position, value }
}

/** Number of text displayed for a value, without separators. */
function parseText(text: string, sep: Separators) {
  const plain = text.split(sep.group).join("").replace(sep.decimal, ".")
  return plain === "" || plain === "-" ? null : Number(plain)
}

type NumberInputProps = Omit<ComponentProps<"input">, "value" | "defaultValue" | "onChange" | "type" | "min" | "max" | "step"> & {
  value: number | null | undefined
  onValueChange?: (value: number | null) => void
  /** Called on blur with the final value (after clamping to min/max). */
  onValueCommit?: (value: number | null) => void
  /** Maximum fraction digits (default 2; 0 = whole numbers). Ignored when `money` is set. */
  decimals?: number
  /** Money amount: fraction digits of the store currency (Global.CurrencyDecimalPlace). */
  money?: boolean
  min?: number
  max?: number
  allowNegative?: boolean
  /** Render as the control of an InputGroup (with an addon such as "%"). */
  inGroup?: boolean
  /** Thousands separators (default true; false for identifiers such as a merchant id). */
  grouping?: boolean
}

export function NumberInput({
  value,
  onValueChange,
  onValueCommit,
  decimals: decimalsProp = 2,
  money,
  min,
  max,
  allowNegative = false,
  inGroup,
  grouping = true,
  onBlur,
  onKeyDown,
  ...props
}: NumberInputProps) {
  const { culture: currencyCulture, decimals: currencyDecimalPlace } = useCurrency()
  const cultureSeparators = separatorsOf(currencyCulture)
  const sep = grouping ? cultureSeparators : { ...cultureSeparators, group: "" }
  const decimals = money ? currencyDecimalPlace : decimalsProp
  const [text, setText] = useState(() => formatNumber(value, decimals, sep))
  const [shown, setShown] = useState(value)
  const ref = useRef<HTMLInputElement>(null)
  const pendingCaret = useRef<number | null>(null)

  // A new value from outside (form loaded, reset, clamped) replaces the text, unless the text already means it
  // (e.g. "12," while typing 12,5). Adjusting state while rendering, as React recommends.
  if (value !== shown) {
    setShown(value)
    if ((value ?? null) !== parseText(text, sep)) setText(formatNumber(value, decimals, sep))
  }

  useLayoutEffect(() => {
    const input = ref.current
    if (pendingCaret.current !== null && input && document.activeElement === input) input.setSelectionRange(pendingCaret.current, pendingCaret.current)
    pendingCaret.current = null
  })

  const apply = (raw: string, caret: number) => {
    const next = clean(raw, caret, decimals, allowNegative, sep)
    pendingCaret.current = next.caret
    setText(next.text)
    if (next.value !== (value ?? null)) onValueChange?.(next.value)
  }

  const handleKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    onKeyDown?.(event)
    if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return
    const input = event.currentTarget
    const start = input.selectionStart ?? text.length
    const end = input.selectionEnd ?? start
    if (event.key === "." || event.key === ",") {
      // Either key types the decimal separator; thousands separators are added by the field.
      event.preventDefault()
      if (decimals > 0) apply(text.slice(0, start) + sep.decimal + text.slice(end), start + 1)
    } else if (event.key === "Backspace" && start === end && start > 0 && text[start - 1] === sep.group) {
      event.preventDefault()
      apply(text.slice(0, start - 2) + text.slice(start), start - 2)
    } else if (event.key === "Delete" && start === end && text[start] === sep.group) {
      event.preventDefault()
      apply(text.slice(0, start) + text.slice(start + 2), start)
    }
  }

  const Control = inGroup ? InputGroupInput : Input
  return (
    <Control
      {...props}
      ref={ref}
      type="text"
      inputMode={decimals > 0 ? "decimal" : "numeric"}
      autoComplete="off"
      value={text}
      onChange={(event) => apply(event.target.value, event.target.selectionStart ?? event.target.value.length)}
      onKeyDown={handleKeyDown}
      onBlur={(event) => {
        let final = parseText(text, sep)
        if (final !== null && min !== undefined && final < min) final = min
        if (final !== null && max !== undefined && final > max) final = max
        setText(formatNumber(final, decimals, sep))
        if (final !== (value ?? null)) onValueChange?.(final)
        onValueCommit?.(final)
        onBlur?.(event)
      }}
    />
  )
}
