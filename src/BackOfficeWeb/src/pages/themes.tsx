import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { CheckIcon, EyeIcon } from "lucide-react"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { useSession } from "@/lib/session"
import { ErrorState, PageHeader } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { t } from "@/lib/i18n"

type Theme = { name: string; displayName: string; thumbnailUrl: string; isCurrent: boolean }

export default function ThemesPage() {
  const session = useSession()
  const storefront = session.storefrontUrl.replace(/\/$/, "")
  // The storefront stores ?previewTheme in its own "theme" cookie for an hour (see UseThemePreview).
  const preview = (theme: Theme) => window.open(`${storefront}/?previewTheme=${encodeURIComponent(theme.name)}`, "_blank", "noopener")
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["themes"], queryFn: () => api<Theme[]>("/api/themes") })
  const use = useMutation({
    mutationFn: (theme: Theme) => api("/api/themes/use-theme", { method: "POST", json: theme }),
    onSuccess: (_, theme) => {
      toast.success(t("Cửa hàng đang dùng giao diện {0}", [theme.displayName]))
      queryClient.invalidateQueries({ queryKey: ["themes"] })
    },
  })

  return (
    <>
      <PageHeader title={t("Giao diện cửa hàng")} description={t("Xem thử một giao diện trong tab mới, hoặc áp dụng cho toàn bộ khách truy cập.")} />
      {query.error ? <ErrorState error={query.error} /> : null}
      <ul className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
        {query.isLoading
          ? Array.from({ length: 3 }).map((_, i) => (
              <li key={i}>
                <Skeleton className="aspect-[4/3] w-full rounded-xl" />
              </li>
            ))
          : query.data?.map((theme) => (
              <li key={theme.name} className={`overflow-hidden rounded-xl border bg-card ${theme.isCurrent ? "ring-2 ring-primary" : ""}`}>
                <img src={theme.thumbnailUrl} alt={t("Ảnh giao diện {0}", [theme.displayName])} className="aspect-[4/3] w-full border-b object-cover object-top" loading="lazy" />
                <div className="flex flex-wrap items-center justify-between gap-2 p-4">
                  <div className="flex items-center gap-2">
                    <span className="font-medium">{theme.displayName}</span>
                    {theme.isCurrent ? <Badge>{t("Đang dùng")}</Badge> : null}
                  </div>
                  <div className="flex gap-1">
                    <Button variant="ghost" size="sm" onClick={() => preview(theme)}>
                      <EyeIcon aria-hidden /> {t("Xem thử")}
                    </Button>
                    <Button size="sm" disabled={theme.isCurrent || use.isPending} onClick={() => use.mutate(theme)}>
                      <CheckIcon aria-hidden /> {t("Áp dụng")}
                    </Button>
                  </div>
                </div>
              </li>
            ))}
      </ul>
    </>
  )
}
