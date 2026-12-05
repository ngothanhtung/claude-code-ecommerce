import { format } from "date-fns"
import { ChevronDownIcon, XIcon } from "lucide-react"
import { useState } from "react"
import { Button } from "@/components/ui/button"
import { Calendar } from "@/components/ui/calendar"
import { Input } from "@/components/ui/input"
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover"
import { cn } from "@/lib/utils"
import { t } from "@/lib/i18n"
import { calendarLocale, dateLocale } from "@/lib/calendar"

/*
  Date and date + time pickers, composed like the shadcn (base) date-picker examples: an outline Button opening a
  Popover with the Calendar ("dropdown" caption for month/year), and for times the "time picker" example's
  Input type="time" beside it. Every admin date field uses these; never a native date/datetime-local input.
*/

/** "yyyy-MM-dd" in local time (date-only values). */
const toDay = (date: Date) => format(date, "yyyy-MM-dd")

function parseDay(value: string | null | undefined) {
  const match = value ? /^(\d{4})-(\d{2})-(\d{2})/.exec(value) : null
  return match ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3])) : undefined
}

function parseInstant(value: string | null | undefined) {
  if (!value) return undefined
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? undefined : date
}

/** Applies "HH:mm" to a day (local time). */
function withTime(day: Date, time: string) {
  const [hours, minutes] = time.split(":").map(Number)
  const next = new Date(day)
  next.setHours(hours || 0, minutes || 0, 0, 0)
  return next
}

function DayPopover({
  id,
  selected,
  onSelect,
  placeholder,
  invalid,
  className,
}: {
  id?: string
  selected: Date | undefined
  onSelect: (day: Date | undefined) => void
  placeholder: string
  invalid?: boolean
  className?: string
}) {
  const [open, setOpen] = useState(false)
  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger
        render={
          <Button
            variant="outline"
            id={id}
            aria-invalid={invalid || undefined}
            data-empty={!selected}
            className={cn("justify-between font-normal data-[empty=true]:text-muted-foreground", className)}
          />
        }
      >
        {selected ? format(selected, "P", { locale: dateLocale }) : placeholder}
        <ChevronDownIcon data-icon="inline-end" />
      </PopoverTrigger>
      <PopoverContent className="w-auto overflow-hidden p-0" align="start">
        <Calendar
          mode="single"
          selected={selected}
          captionLayout="dropdown"
          defaultMonth={selected}
          {...calendarLocale}
          onSelect={(day) => {
            onSelect(day)
            setOpen(false)
          }}
        />
      </PopoverContent>
    </Popover>
  )
}

function ClearButton({ onClick }: { onClick: () => void }) {
  return (
    <Button type="button" variant="ghost" size="icon" aria-label={t("Xoá ngày")} title={t("Xoá ngày")} onClick={onClick}>
      <XIcon />
    </Button>
  )
}

/** A day; `value` is "yyyy-MM-dd" (or null). */
export function DatePicker({
  id,
  value,
  onChange,
  placeholder = t("Chọn ngày"),
  clearable = true,
  invalid,
  className,
}: {
  id?: string
  value: string | null | undefined
  onChange: (value: string | null) => void
  placeholder?: string
  clearable?: boolean
  invalid?: boolean
  className?: string
}) {
  const selected = parseDay(value)
  return (
    <div className={cn("flex items-center gap-2", className)}>
      <DayPopover id={id} selected={selected} placeholder={placeholder} invalid={invalid} className="w-36" onSelect={(day) => (day ? onChange(toDay(day)) : clearable && onChange(null))} />
      {clearable && selected ? <ClearButton onClick={() => onChange(null)} /> : null}
    </div>
  )
}

/**
 * A moment (store admin's local time); `value` is an ISO string (or null). Picking a day keeps the time already
 * set, else `defaultTime` (e.g. "23:59" for an end date); setting a time first applies it to today.
 */
export function DateTimePicker({
  id,
  value,
  onChange,
  placeholder = t("Chọn ngày"),
  defaultTime = "00:00",
  clearable = true,
  invalid,
  className,
}: {
  id?: string
  value: string | null | undefined
  onChange: (value: string | null) => void
  placeholder?: string
  defaultTime?: string
  clearable?: boolean
  invalid?: boolean
  className?: string
}) {
  const selected = parseInstant(value)
  const time = selected ? format(selected, "HH:mm") : defaultTime
  return (
    <div className={cn("flex items-center gap-2", className)}>
      <DayPopover
        id={id}
        selected={selected}
        placeholder={placeholder}
        invalid={invalid}
        className="w-36"
        onSelect={(day) => (day ? onChange(withTime(day, time).toISOString()) : clearable && onChange(null))}
      />
      <Input
        type="time"
        aria-label={t("Giờ")}
        aria-invalid={invalid || undefined}
        value={time}
        onChange={(e) => {
          if (e.target.value) onChange(withTime(selected ?? new Date(), e.target.value).toISOString())
        }}
        className="w-24 appearance-none bg-background [&::-webkit-calendar-picker-indicator]:hidden [&::-webkit-calendar-picker-indicator]:appearance-none"
      />
      {clearable && selected ? <ClearButton onClick={() => onChange(null)} /> : null}
    </div>
  )
}
