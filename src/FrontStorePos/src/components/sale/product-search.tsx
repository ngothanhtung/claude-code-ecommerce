import { forwardRef, useEffect, useImperativeHandle, useRef, useState, type KeyboardEvent } from "react"
import { ScanBarcodeIcon } from "lucide-react"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Kbd } from "@/components/ui/kbd"
import { cart } from "@/lib/cart"
import { priceNow, searchProducts } from "@/lib/catalog"
import type { StoredProduct } from "@/lib/db"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { addByCode } from "@/lib/lookup"
import { cn } from "@/lib/utils"

export type ProductSearchHandle = { focus: () => void }

/**
 * The search box above the cart (F2). Typing lists matching products from the catalog on this computer; Enter adds the
 * highlighted one, or looks the text up as a code (a scanner aimed at this box behaves the same).
 */
export const ProductSearch = forwardRef<ProductSearchHandle>(function ProductSearch(_, ref) {
  const money = useMoney()
  const input = useRef<HTMLInputElement>(null)
  const [text, setText] = useState("")
  const [results, setResults] = useState<StoredProduct[]>([])
  const [active, setActive] = useState(0)

  useImperativeHandle(ref, () => ({ focus: () => (input.current?.focus(), input.current?.select()) }), [])

  useEffect(() => {
    let cancelled = false
    const timer = setTimeout(async () => {
      const found = text.trim().length >= 2 ? await searchProducts(text, 30) : []
      if (!cancelled) {
        setResults(found)
        setActive(0)
      }
    }, 120)
    return () => {
      cancelled = true
      clearTimeout(timer)
    }
  }, [text])

  const pick = (product: StoredProduct) => {
    cart.add(product)
    setText("")
    setResults([])
    input.current?.focus()
  }

  const onKeyDown = async (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === "ArrowDown" && results.length) {
      event.preventDefault()
      setActive((i) => Math.min(i + 1, results.length - 1))
    } else if (event.key === "ArrowUp" && results.length) {
      event.preventDefault()
      setActive((i) => Math.max(i - 1, 0))
    } else if (event.key === "Escape" && text) {
      event.preventDefault()
      event.stopPropagation()
      setText("")
    } else if (event.key === "Enter") {
      event.preventDefault()
      const code = text.trim()
      if (!code) return
      // An exact code wins over the name search (a scanner aimed at this box).
      const exact = results.find((p) => p.gtin === code || p.skuLower === code.toLowerCase())
      if (exact || (!results.length && code)) {
        setText("")
        setResults([])
        if (exact) cart.add(exact)
        else await addByCode(code)
        return
      }
      if (results[active]) pick(results[active])
    }
  }

  return (
    <div className="relative">
      <InputGroup className="h-11">
        <InputGroupAddon>
          <ScanBarcodeIcon />
        </InputGroupAddon>
        <InputGroupInput
          ref={input}
          data-scan-input
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={onKeyDown}
          onBlur={() => setTimeout(() => setResults([]), 150)}
          placeholder={t("Quét mã vạch, nhập mã hoặc tên sản phẩm")}
          autoComplete="off"
          spellCheck={false}
        />
        <InputGroupAddon align="inline-end">
          <Kbd>F2</Kbd>
        </InputGroupAddon>
      </InputGroup>
      {results.length > 0 && (
        <ul role="listbox" className="absolute inset-x-0 top-full z-20 mt-1 max-h-96 overflow-auto rounded-lg border bg-popover p-1 shadow-md">
          {results.map((p, i) => (
            <li
              key={p.id}
              role="option"
              aria-selected={i === active}
              className={cn("flex min-h-11 cursor-pointer items-center gap-3 rounded-md px-2 py-1.5", i === active && "bg-accent")}
              onMouseEnter={() => setActive(i)}
              onMouseDown={(e) => (e.preventDefault(), pick(p))}
            >
              <div className="min-w-0 flex-1">
                <div className="truncate">{p.parentName && !p.name.startsWith(p.parentName) ? `${p.parentName} - ${p.name}` : p.name}</div>
                <div className="truncate text-xs text-muted-foreground">{[p.sku, p.gtin].filter(Boolean).join(" · ")}</div>
              </div>
              <div className="text-right">
                <div>{money(priceNow(p))}</div>
                {p.available != null && <div className="text-xs text-muted-foreground">{t("Còn {0}", [p.available])}</div>}
              </div>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
})
