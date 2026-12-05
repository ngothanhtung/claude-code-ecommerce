import { format } from "date-fns"
import { enUS, vi } from "date-fns/locale"
import { locale } from "@/lib/i18n"

const isVietnamese = locale.startsWith("vi")
export const dateLocale = isVietnamese ? vi : enUS

/**
 * Calendar locale props shared by every admin calendar (pickers and list filters). Vietnamese weekday names are
 * "T2…CN": date-fns' short "Th 2" does not fit the day cells.
 */
export const calendarLocale = {
  locale: dateLocale,
  formatters: isVietnamese ? { formatWeekdayName: (day: Date) => format(day, "EEEEE", { locale: vi }) } : undefined,
}
