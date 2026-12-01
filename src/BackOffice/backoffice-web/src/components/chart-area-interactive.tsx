import * as React from "react"
import { Area, AreaChart, CartesianGrid, XAxis } from "recharts"

import { useIsMobile } from "@/hooks/use-mobile"
import {
  Card,
  CardAction,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import {
  ChartContainer,
  ChartTooltip,
  ChartTooltipContent,
  type ChartConfig,
} from "@/components/ui/chart"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Skeleton } from "@/components/ui/skeleton"
import {
  ToggleGroup,
  ToggleGroupItem,
} from "@/components/ui/toggle-group"
import { locale, t } from "@/lib/i18n"

/** Revenue of one store-local day: orders handed over (shipped/complete) and orders still open. */
export type SalesDay = { date: string; fulfilled: number; open: number; orders: number }

const RANGES = [
  { value: "90d", days: 90, label: t("3 tháng gần nhất") },
  { value: "30d", days: 30, label: t("30 ngày gần nhất") },
  { value: "7d", days: 7, label: t("7 ngày gần nhất") },
] as const

const chartConfig = {
  revenue: {
    label: t("Doanh thu"),
  },
  fulfilled: {
    label: t("Đã giao / hoàn tất"),
    color: "var(--primary)",
  },
  open: {
    label: t("Đang xử lý"),
    color: "var(--primary)",
  },
} satisfies ChartConfig

// Dates are store-local calendar days ("2026-12-01"); format them without a time-zone shift.
const dayLabel = (value: string) =>
  new Date(`${value}T00:00:00`).toLocaleDateString(locale, { month: "short", day: "numeric" })

/** shadcn/ui dashboard-01 ChartAreaInteractive over the store's daily revenue. */
export function ChartAreaInteractive({ days, today, formatMoney }: { days: SalesDay[] | undefined; today: string | undefined; formatMoney: (value: number) => string }) {
  const isMobile = useIsMobile()
  const [timeRange, setTimeRange] = React.useState<string>("90d")

  React.useEffect(() => {
    if (isMobile) {
      setTimeRange("7d")
    }
  }, [isMobile])

  const range = RANGES.find((r) => r.value === timeRange) ?? RANGES[0]
  const filteredData = React.useMemo(() => {
    if (!days || !today) return []
    const start = new Date(`${today}T00:00:00`)
    start.setDate(start.getDate() - (range.days - 1))
    return days.filter((item) => new Date(`${item.date}T00:00:00`) >= start)
  }, [days, today, range.days])
  const total = filteredData.reduce((sum, d) => sum + d.fulfilled + d.open, 0)
  const orders = filteredData.reduce((sum, d) => sum + d.orders, 0)

  return (
    <Card className="@container/card">
      <CardHeader>
        <CardTitle>{t("Doanh thu")}</CardTitle>
        <CardDescription>
          {days ? (
            <>
              <span className="hidden @[540px]/card:block">
                {t("{0}: {1} từ {2} đơn", [range.label, formatMoney(total), orders.toLocaleString(locale)])}
              </span>
              <span className="@[540px]/card:hidden">{formatMoney(total)}</span>
            </>
          ) : (
            <Skeleton className="h-4 w-48" />
          )}
        </CardDescription>
        <CardAction>
          <ToggleGroup
            multiple={false}
            value={timeRange ? [timeRange] : []}
            onValueChange={(value) => {
              setTimeRange(value[0] ?? "90d")
            }}
            variant="outline"
            className="hidden *:data-[slot=toggle-group-item]:px-4! @[767px]/card:flex"
          >
            {RANGES.map((r) => (
              <ToggleGroupItem key={r.value} value={r.value}>
                {r.label}
              </ToggleGroupItem>
            ))}
          </ToggleGroup>
          <NativeSelect
            size="sm"
            className="w-40 @[767px]/card:hidden"
            aria-label={t("Khoảng thời gian")}
            value={timeRange}
            onChange={(event) => setTimeRange(event.target.value)}
          >
            {RANGES.map((r) => (
              <NativeSelectOption key={r.value} value={r.value}>
                {r.label}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </CardAction>
      </CardHeader>
      <CardContent className="px-2 pt-4 sm:px-6 sm:pt-6">
        {days ? (
          <ChartContainer
            config={chartConfig}
            className="aspect-auto h-[250px] w-full"
          >
            <AreaChart data={filteredData}>
              <defs>
                <linearGradient id="fillFulfilled" x1="0" y1="0" x2="0" y2="1">
                  <stop
                    offset="5%"
                    stopColor="var(--color-fulfilled)"
                    stopOpacity={1.0}
                  />
                  <stop
                    offset="95%"
                    stopColor="var(--color-fulfilled)"
                    stopOpacity={0.1}
                  />
                </linearGradient>
                <linearGradient id="fillOpen" x1="0" y1="0" x2="0" y2="1">
                  <stop
                    offset="5%"
                    stopColor="var(--color-open)"
                    stopOpacity={0.8}
                  />
                  <stop
                    offset="95%"
                    stopColor="var(--color-open)"
                    stopOpacity={0.1}
                  />
                </linearGradient>
              </defs>
              <CartesianGrid vertical={false} />
              <XAxis
                dataKey="date"
                tickLine={false}
                axisLine={false}
                tickMargin={8}
                minTickGap={32}
                tickFormatter={(value) => dayLabel(String(value))}
              />
              <ChartTooltip
                cursor={false}
                content={
                  <ChartTooltipContent
                    labelFormatter={(value) => dayLabel(String(value))}
                    formatter={(value, name) => (
                      <>
                        <div
                          className="size-2.5 shrink-0 rounded-[2px] bg-(--color-bg)"
                          style={{ "--color-bg": `var(--color-${name})` } as React.CSSProperties}
                        />
                        <div className="flex flex-1 items-center justify-between gap-4 leading-none">
                          <span className="text-muted-foreground">{chartConfig[name as keyof typeof chartConfig]?.label ?? name}</span>
                          <span className="font-mono font-medium text-foreground tabular-nums">{formatMoney(Number(value))}</span>
                        </div>
                      </>
                    )}
                    indicator="dot"
                  />
                }
              />
              {/* monotone (not the block's natural): sparse daily sales must not dip below zero. */}
              <Area
                dataKey="open"
                type="monotone"
                fill="url(#fillOpen)"
                stroke="var(--color-open)"
                stackId="a"
              />
              <Area
                dataKey="fulfilled"
                type="monotone"
                fill="url(#fillFulfilled)"
                stroke="var(--color-fulfilled)"
                stackId="a"
              />
            </AreaChart>
          </ChartContainer>
        ) : (
          <Skeleton className="h-[250px] w-full" />
        )}
      </CardContent>
    </Card>
  )
}
