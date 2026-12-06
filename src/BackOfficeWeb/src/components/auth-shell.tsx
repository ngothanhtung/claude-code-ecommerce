import { BadgePercentIcon, PackageIcon, ShoppingBagIcon } from "lucide-react"
import type { ReactNode } from "react"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
import { ADMIN_LANGUAGES, language, setLanguage, t } from "@/lib/i18n"

const HIGHLIGHTS = [
  { icon: ShoppingBagIcon, label: t("Đơn hàng, vận đơn và trả hàng") },
  { icon: PackageIcon, label: t("Sản phẩm, danh mục và tồn kho") },
  { icon: BadgePercentIcon, label: t("Giảm giá, điểm thưởng và thẻ quà tặng") },
]

/**
 * Layout of the pages shown before sign-in (sign-in, forgot / reset password), like the shadcn block login-04:
 * the form card with a side panel, and the admin language buttons below.
 */
export function AuthShell({ children }: { children: ReactNode }) {
  return (
    <main className="flex min-h-svh flex-col items-center justify-center bg-muted p-6 md:p-10">
      <div className="flex w-full max-w-sm flex-col gap-6 md:max-w-4xl">
        <Card className="overflow-hidden p-0">
          <CardContent className="grid p-0 md:grid-cols-2">
            <div className="p-6 md:p-10">{children}</div>

            <div className="relative hidden flex-col justify-between gap-10 overflow-hidden bg-muted p-10 md:flex">
              <div
                aria-hidden
                className="pointer-events-none absolute inset-0 bg-[radial-gradient(var(--color-border)_1px,transparent_1px)] [background-size:18px_18px] [mask-image:linear-gradient(to_bottom,black,transparent)]"
              />
              <div className="relative flex items-center gap-3">
                <span className="grid size-10 place-items-center rounded-lg bg-primary text-primary-foreground">
                  <span className="text-base font-medium" aria-hidden>
                    V
                  </span>
                </span>
                <div className="leading-tight">
                  <p className="font-medium">VibeCommerce</p>
                  <p className="text-sm text-muted-foreground">{t("Quản trị cửa hàng")}</p>
                </div>
              </div>
              <ul className="relative grid gap-4">
                {HIGHLIGHTS.map(({ icon: Icon, label }) => (
                  <li key={label} className="flex items-center gap-3 text-sm">
                    <span className="grid size-8 shrink-0 place-items-center rounded-md border bg-background text-muted-foreground">
                      <Icon className="size-4" aria-hidden />
                    </span>
                    {label}
                  </li>
                ))}
              </ul>
              <p className="relative text-sm text-muted-foreground">{t("Mọi thứ của cửa hàng ở một nơi.")}</p>
            </div>
          </CardContent>
        </Card>

        <div className="flex justify-center gap-1" role="group" aria-label={t("Ngôn ngữ quản trị")}>
          {ADMIN_LANGUAGES.map((l) => (
            <Button key={l.id} variant={l.id === language ? "outline" : "ghost"} size="sm" lang={l.id} aria-pressed={l.id === language} onClick={() => setLanguage(l.id)}>
              {l.label}
            </Button>
          ))}
        </div>
      </div>
    </main>
  )
}

/** Title block of an auth page (logo mark on phones, where the side panel is hidden). */
export function AuthTitle({ id, title, description }: { id: string; title: string; description?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-2 text-center">
      <span className="mb-2 grid size-10 place-items-center rounded-lg bg-primary text-primary-foreground md:hidden">
        <span className="text-base font-medium" aria-hidden>
          V
        </span>
      </span>
      <h1 id={id} className="text-2xl font-medium">
        {title}
      </h1>
      {description ? <p className="text-balance text-muted-foreground">{description}</p> : null}
    </div>
  )
}
