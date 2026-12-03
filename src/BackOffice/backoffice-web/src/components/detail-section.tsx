import { MoreHorizontalIcon } from "lucide-react"
import type { ReactNode } from "react"
import { cn } from "cn"
import { Button } from "@/components/ui/button"
import { Card, CardAction, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { DropdownMenu, DropdownMenuContent, DropdownMenuTrigger } from "@/components/ui/dropdown-menu"
import { t } from "@/lib/i18n"

/*
  Read-only detail containers in the style of the Medusa admin: a Card with a ruled-off header
  (title, description, actions, a "…" menu) and a body of label/value rows separated by lines.
  Editing happens in a dialog opened from the section's menu.
*/

export function DetailSection({
  title,
  description,
  actions,
  menu,
  children,
  className,
}: {
  title: ReactNode
  description?: ReactNode
  actions?: ReactNode
  /** Items of the section's "…" menu (DropdownMenuItem). */
  menu?: ReactNode
  children?: ReactNode
  className?: string
}) {
  return (
    // rounded-lg = the theme radius, same as Section and the inputs.
    <Card className={cn("gap-0 rounded-lg py-0", className)}>
      <CardHeader className={cn("rounded-t-lg py-4", children ? "border-b" : null)}>
        <CardTitle className="leading-6">{title}</CardTitle>
        {description ? <CardDescription>{description}</CardDescription> : null}
        {actions || menu ? (
          <CardAction className="flex items-center gap-2">
            {actions}
            {menu ? <SectionMenu label={typeof title === "string" ? title : undefined}>{menu}</SectionMenu> : null}
          </CardAction>
        ) : null}
      </CardHeader>
      {children}
    </Card>
  )
}

/** The "…" button of a section or table row, opening a dropdown of actions. */
export function SectionMenu({ label, children }: { label?: string; children: ReactNode }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger render={<Button variant="ghost" size="icon-sm" aria-label={label ? t("Thao tác với {0}", [label]) : t("Thao tác")} />}>
        <MoreHorizontalIcon />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-52">
        {children}
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

/** Label/value rows of a DetailSection. */
export function DetailList({ children }: { children: ReactNode }) {
  return <dl className="divide-y">{children}</dl>
}

/** One row: label on the left half, value on the right; an empty value shows a dash. */
export function DetailRow({ label, hint, children }: { label: ReactNode; hint?: ReactNode; children?: ReactNode }) {
  const empty = children === null || children === undefined || children === "" || children === false
  return (
    <div className="grid grid-cols-2 items-start gap-4 px-4 py-3 text-sm">
      <dt className="font-medium text-muted-foreground">
        {label}
        {hint ? <span className="block text-xs font-normal">{hint}</span> : null}
      </dt>
      <dd className="min-w-0 break-words">{empty ? <span className="text-muted-foreground">—</span> : children}</dd>
    </div>
  )
}

/** Padded free-form body (media grid, notes, empty states). */
export function DetailBody({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={cn("p-4", className)}>{children}</div>
}
