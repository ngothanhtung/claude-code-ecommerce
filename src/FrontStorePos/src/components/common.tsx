import type { ReactNode } from "react"
import { AlertCircleIcon } from "lucide-react"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select"
import { errorMessage } from "@/lib/problem"

export type SelectOption = { value: string | number; label: ReactNode; disabled?: boolean }

/** shadcn Select for one string value (same wrapper as BackOfficeWeb). `""` = nothing picked; `clearLabel` adds a reset item. */
export function SelectInput({
  id,
  value,
  onValueChange,
  options,
  placeholder,
  clearLabel,
  className,
  disabled,
}: {
  id?: string
  value: string | number | null | undefined
  onValueChange: (value: string) => void
  options: SelectOption[]
  placeholder?: string
  clearLabel?: string
  className?: string
  disabled?: boolean
}) {
  const items = [...(clearLabel ? [{ value: null, label: clearLabel }] : []), ...options.map((o) => ({ value: String(o.value), label: o.label }))]
  const current = value === null || value === undefined || value === "" ? null : String(value)
  return (
    <Select id={id} items={items} value={current} disabled={disabled} onValueChange={(next) => onValueChange(next === null ? "" : String(next))}>
      <SelectTrigger className={className}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent>
        <SelectGroup>
          {clearLabel ? <SelectItem value={null}>{clearLabel}</SelectItem> : null}
          {options.map((o) => (
            <SelectItem key={String(o.value)} value={String(o.value)} disabled={o.disabled}>
              {o.label}
            </SelectItem>
          ))}
        </SelectGroup>
      </SelectContent>
    </Select>
  )
}

export function ErrorAlert({ error }: { error: unknown }) {
  if (!error) return null
  return (
    <Alert variant="destructive">
      <AlertCircleIcon />
      <AlertDescription>{typeof error === "string" ? error : errorMessage(error)}</AlertDescription>
    </Alert>
  )
}
