import { MinusIcon, TrendingDownIcon, TrendingUpIcon } from "lucide-react"
import { Badge } from "@/components/ui/badge"
import {
  Card,
  CardAction,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { Skeleton } from "@/components/ui/skeleton"
import { locale, t } from "@/lib/i18n"

/** A value for the current period and the one before it. */
export type Kpi = { current: number; previous: number }

export type SectionCard = {
  label: string
  kpi: Kpi | undefined
  format: (value: number) => string
  /** Second footer line, e.g. what is counted. */
  note: string
}

/** Percentage change, or null when there is nothing to compare with. */
function change(kpi: Kpi) {
  if (kpi.previous === 0) return kpi.current === 0 ? 0 : null
  return ((kpi.current - kpi.previous) / Math.abs(kpi.previous)) * 100
}

const percent = new Intl.NumberFormat(locale, { maximumFractionDigits: 1, signDisplay: "exceptZero" })

/** shadcn/ui dashboard-01 SectionCards, fed with real KPIs (current period vs the one before). */
export function SectionCards({ cards, periodDays }: { cards: SectionCard[]; periodDays: number }) {
  return (
    <div className="grid grid-cols-1 gap-4 *:data-[slot=card]:bg-linear-to-t *:data-[slot=card]:from-primary/5 *:data-[slot=card]:to-card *:data-[slot=card]:shadow-xs @xl/main:grid-cols-2 @5xl/main:grid-cols-4 dark:*:data-[slot=card]:bg-card">
      {cards.map((card) => {
        const delta = card.kpi ? change(card.kpi) : undefined
        const TrendIcon = delta === null || delta === undefined || delta === 0 ? MinusIcon : delta > 0 ? TrendingUpIcon : TrendingDownIcon
        const trend =
          delta === undefined
            ? null
            : delta === null
              ? t("Kỳ trước chưa có số liệu")
              : delta === 0
                ? t("Không đổi so với {0} ngày trước đó", [periodDays])
                : delta > 0
                  ? t("Tăng {0}% so với {1} ngày trước đó", [percent.format(Math.abs(delta)).replace(/^\+/, ""), periodDays])
                  : t("Giảm {0}% so với {1} ngày trước đó", [percent.format(Math.abs(delta)).replace(/^\+/, ""), periodDays])
        return (
          <Card key={card.label} className="@container/card">
            <CardHeader>
              <CardDescription>{card.label}</CardDescription>
              <CardTitle className="text-2xl font-semibold tabular-nums @[250px]/card:text-3xl">
                {card.kpi ? card.format(card.kpi.current) : <Skeleton className="h-8 w-28" />}
              </CardTitle>
              {delta !== undefined ? (
                <CardAction>
                  <Badge variant="outline">
                    <TrendIcon />
                    {delta === null ? t("Mới") : `${percent.format(delta)}%`}
                  </Badge>
                </CardAction>
              ) : null}
            </CardHeader>
            <CardFooter className="flex-col items-start gap-1.5 text-sm">
              <div className="line-clamp-1 flex gap-2 font-medium">
                {trend ?? <Skeleton className="h-4 w-40" />} {delta !== undefined ? <TrendIcon className="size-4" /> : null}
              </div>
              <div className="text-muted-foreground">{card.note}</div>
            </CardFooter>
          </Card>
        )
      })}
    </div>
  )
}
