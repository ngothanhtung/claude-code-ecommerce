import type { ReactNode } from "react"
import { Badge } from "@/components/ui/badge"
import { t } from "@/lib/i18n"

/*
  Statuses in the Medusa style: a small coloured square and a label. Lists use StatusDot (plain text),
  detail headers use StatusChip (the same inside an outline badge). One palette everywhere:
    green = done / live, amber = waiting / attention, red = failed / missing, blue = in progress / new, grey = off / closed.
*/

export type StatusTone = "green" | "amber" | "red" | "blue" | "grey"

const DOT: Record<StatusTone, string> = {
  green: "bg-emerald-500",
  amber: "bg-amber-500",
  red: "bg-red-500",
  blue: "bg-blue-500",
  grey: "bg-zinc-400",
}

function Dot({ tone }: { tone: StatusTone }) {
  return <span className={`size-2 shrink-0 rounded-[2px] ${DOT[tone]}`} aria-hidden />
}

/** Status in a table cell. */
export function StatusDot({ tone, children }: { tone: StatusTone; children: ReactNode }) {
  return (
    <span className="inline-flex items-center gap-2 whitespace-nowrap">
      <Dot tone={tone} />
      {children}
    </span>
  )
}

/** Status in a detail header or section actions. */
export function StatusChip({ tone, children }: { tone: StatusTone; children: ReactNode }) {
  return (
    <Badge variant="outline" className="gap-1.5">
      <Dot tone={tone} />
      {children}
    </Badge>
  )
}

/** On/off flag (published, enabled, active…): green when on, grey when off. */
export function FlagDot({ on, onLabel, offLabel }: { on: boolean; onLabel: ReactNode; offLabel: ReactNode }) {
  return <StatusDot tone={on ? "green" : "grey"}>{on ? onLabel : offLabel}</StatusDot>
}

/** Yes/no column. */
export function YesNo({ value }: { value: boolean }) {
  return <FlagDot on={value} onLabel={t("Có")} offLabel={t("Không")} />
}
