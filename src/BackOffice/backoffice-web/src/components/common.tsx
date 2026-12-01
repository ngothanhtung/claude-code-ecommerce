import { AlertTriangleIcon, InboxIcon } from "lucide-react"
import { useId, type CSSProperties, type ReactNode } from "react"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Checkbox } from "@/components/ui/checkbox"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty"
import {
  Field as UiField,
  FieldContent,
  FieldDescription,
  FieldError,
  FieldLabel,
  FieldLegend,
  FieldSet,
  FieldTitle,
} from "@/components/ui/field"
import { useInDialog } from "@/components/form-dialog"
import { Switch } from "@/components/ui/switch"
import { t } from "@/lib/i18n"

/*
  Thin app wrappers over the original shadcn/ui components (Empty, Alert, Field, Card).
  They only fix the props the admin uses everywhere; all markup and styling come from components/ui.
*/

export function PageHeader({ title, description, actions }: { title: string; description?: string; actions?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-4 pb-6">
      <div className="min-w-0">
        <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
        {description ? <p className="mt-1 max-w-[70ch] text-sm text-muted-foreground">{description}</p> : null}
      </div>
      {actions ? <div className="flex flex-wrap items-center gap-2">{actions}</div> : null}
    </div>
  )
}

export function EmptyState({ title, description, action, className }: { title: string; description?: string; action?: ReactNode; className?: string }) {
  return (
    <Empty className={className}>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <InboxIcon />
        </EmptyMedia>
        <EmptyTitle>{title}</EmptyTitle>
        {description ? <EmptyDescription>{description}</EmptyDescription> : null}
      </EmptyHeader>
      {action ? <EmptyContent>{action}</EmptyContent> : null}
    </Empty>
  )
}

export function ErrorState({ error }: { error: unknown }) {
  const message = error instanceof Error ? error.message : t("Không tải được dữ liệu.")
  return (
    <Alert variant="destructive">
      <AlertTriangleIcon />
      <AlertTitle>{t("Không tải được dữ liệu")}</AlertTitle>
      <AlertDescription>{message}</AlertDescription>
    </Alert>
  )
}

export function Field({
  label,
  htmlFor,
  error,
  hint,
  required,
  className,
  children,
}: {
  label: string
  htmlFor?: string
  error?: string
  hint?: string
  required?: boolean
  className?: string
  children: ReactNode
}) {
  return (
    <UiField data-invalid={error ? true : undefined} className={className}>
      <FieldLabel htmlFor={htmlFor}>
        {label}
        {required ? <span className="text-destructive" aria-hidden>*</span> : null}
      </FieldLabel>
      {children}
      {error ? <FieldError>{error}</FieldError> : hint ? <FieldDescription>{hint}</FieldDescription> : null}
    </UiField>
  )
}

/** Checkbox with its label (shadcn Field pattern: horizontal Field, Checkbox, then FieldLabel). */
export function CheckboxField({
  label,
  checked,
  onCheckedChange,
  className,
  style,
}: {
  label: ReactNode
  checked: boolean
  onCheckedChange: (checked: boolean) => void
  className?: string
  style?: CSSProperties
}) {
  const id = useId()
  return (
    <UiField orientation="horizontal" className={className} style={style}>
      <Checkbox id={id} checked={checked} onCheckedChange={(value) => onCheckedChange(Boolean(value))} />
      <FieldLabel htmlFor={id} className="font-normal">
        {label}
      </FieldLabel>
    </UiField>
  )
}

/** shadcn "choice card": the whole bordered row is the label of the switch. */
export function SwitchField({
  id,
  label,
  description,
  checked,
  onCheckedChange,
}: {
  id: string
  label: string
  description?: string
  checked: boolean
  onCheckedChange: (checked: boolean) => void
}) {
  return (
    <FieldLabel htmlFor={id}>
      <UiField orientation="horizontal">
        <FieldContent>
          <FieldTitle>{label}</FieldTitle>
          {description ? <FieldDescription>{description}</FieldDescription> : null}
        </FieldContent>
        <Switch id={id} checked={checked} onCheckedChange={(value) => onCheckedChange(Boolean(value))} />
      </UiField>
    </FieldLabel>
  )
}

/** A titled block of a form: a Card on a page, a FieldSet inside a dialog form (shadcn forms pattern). */
export function Section({ title, description, children, className }: { title: string; description?: string; children: ReactNode; className?: string }) {
  const inDialog = useInDialog()
  if (inDialog) {
    return (
      <FieldSet className={className}>
        <FieldLegend>{title}</FieldLegend>
        {description ? <FieldDescription>{description}</FieldDescription> : null}
        <div className="grid gap-4">{children}</div>
      </FieldSet>
    )
  }
  return (
    <Card className={className}>
      <CardHeader>
        <CardTitle>{title}</CardTitle>
        {description ? <CardDescription>{description}</CardDescription> : null}
      </CardHeader>
      <CardContent className="grid gap-4">{children}</CardContent>
    </Card>
  )
}
