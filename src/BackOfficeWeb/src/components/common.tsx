import { AlertTriangleIcon, InboxIcon } from "lucide-react"
import { Fragment, useId, type CSSProperties, type ReactNode } from "react"
import { cn } from "cn"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Checkbox } from "@/components/ui/checkbox"
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty"
import {
  Field as UiField,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field"
import { Select, SelectContent, SelectGroup, SelectItem, SelectLabel, SelectSeparator, SelectTrigger, SelectValue } from "@/components/ui/select"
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
        <h1 className="text-lg font-medium">{title}</h1>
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
  // Horizontal on PCs only (viewport >= lg) and only where the field itself is >= 28rem wide (dialogs come in
  // several sizes, side columns are narrow): the label takes a 200px (12.5rem) column left of the control. Tablets,
  // phones and narrow columns stack label above control (like shadcn's orientation="responsive").
  return (
    <div className={cn("@container/field", className)}>
      <UiField
        data-invalid={error ? true : undefined}
        className="lg:@md/field:flex-row lg:@md/field:items-start lg:@md/field:gap-4 lg:@md/field:*:w-auto"
      >
        <FieldLabel htmlFor={htmlFor} className="lg:@md/field:min-h-8 lg:@md/field:shrink-0 lg:@md/field:basis-50 lg:@md/field:items-center">
          {label}
          {required ? <span className="text-destructive" aria-hidden>*</span> : null}
        </FieldLabel>
        <div className="flex min-w-0 flex-col gap-2 lg:@md/field:flex-1">
          {children}
          {error ? <FieldError>{error}</FieldError> : hint ? <FieldDescription>{hint}</FieldDescription> : null}
        </div>
      </UiField>
    </div>
  )
}

/** Checkbox with its label (shadcn Field pattern: horizontal Field, Checkbox, then FieldLabel). */
export function CheckboxField({
  label,
  checked,
  onCheckedChange,
  disabled,
  className,
  style,
}: {
  label: ReactNode
  checked: boolean
  onCheckedChange: (checked: boolean) => void
  disabled?: boolean
  className?: string
  style?: CSSProperties
}) {
  const id = useId()
  return (
    <UiField orientation="horizontal" className={className} style={style} data-disabled={disabled ? "true" : undefined}>
      <Checkbox id={id} checked={checked} disabled={disabled} onCheckedChange={(value) => onCheckedChange(Boolean(value))} />
      <FieldLabel htmlFor={id} className="font-normal">
        {label}
      </FieldLabel>
    </UiField>
  )
}

/** On/off setting laid out like Field: label in the label column, the switch at the left of the control column, the description below it. */
export function SwitchField({
  id,
  label,
  description,
  checked,
  onCheckedChange,
  disabled,
}: {
  id: string
  label: string
  description?: string
  checked: boolean
  onCheckedChange: (checked: boolean) => void
  disabled?: boolean
}) {
  // Same layout as Field: label in the label column, the switch at the start of the control column (centred on
  // the label's line), the description below it like a hint.
  return (
    <Field label={label} htmlFor={id} hint={description}>
      <div className="flex items-center lg:@md/field:min-h-8">
        <Switch id={id} checked={checked} disabled={disabled} onCheckedChange={(value) => onCheckedChange(Boolean(value))} />
      </div>
    </Field>
  )
}

/**
 * A titled block of a form, laid out like a Medusa admin container: a Card whose header (title,
 * description, `actions` on the right) is ruled off, then the fields stacked one per row (no dividers
 * between them). Used the same way on pages and inside dialogs.
 */
export function Section({
  title,
  description,
  actions,
  children,
  className,
}: {
  title: string
  description?: string
  actions?: ReactNode
  children: ReactNode
  className?: string
}) {
  return (
    // rounded-lg = the theme radius (--radius), same as inputs and buttons; stock Card's rounded-xl is 1.4×.
    <Card className={cn("gap-0 rounded-lg pb-0", className)}>
      <CardHeader className="rounded-t-lg border-b">
        <CardTitle className="leading-6">{title}</CardTitle>
        {description ? <CardDescription>{description}</CardDescription> : null}
        {actions ? <CardAction className="flex items-center gap-2">{actions}</CardAction> : null}
      </CardHeader>
      <CardContent className="grid gap-4 py-4">{children}</CardContent>
    </Card>
  )
}

/** `selectedLabel`: what the trigger shows when it differs from the list item (e.g. without tree indentation). */
export type SelectOption = { value: string | number; label: ReactNode; selectedLabel?: ReactNode; disabled?: boolean }
export type SelectOptionGroup = { label: string; options: SelectOption[] }

/**
 * shadcn Select (Base UI) for one string value, composed like the shadcn docs example. `""` means nothing
 * picked: the trigger shows `placeholder`, or `clearLabel` when that is given, which is also a first item
 * that resets the value ("Không có", "Tất cả"…). Numeric ids are passed in as options and come back as strings.
 */
export function SelectInput({
  id,
  value,
  onValueChange,
  options = [],
  groups = [],
  placeholder,
  clearLabel,
  size,
  className,
  disabled,
  invalid,
  "aria-label": ariaLabel,
}: {
  id?: string
  value: string | number | null | undefined
  onValueChange: (value: string) => void
  options?: SelectOption[]
  groups?: SelectOptionGroup[]
  placeholder?: string
  clearLabel?: string
  size?: "sm" | "default"
  className?: string
  disabled?: boolean
  invalid?: boolean
  "aria-label"?: string
}) {
  const flat = [...options, ...groups.flatMap((g) => g.options)]
  const items = [...(clearLabel ? [{ value: null, label: clearLabel }] : []), ...flat.map((o) => ({ value: String(o.value), label: o.selectedLabel ?? o.label }))]
  const current = value === null || value === undefined || value === "" ? null : String(value)
  const item = (o: SelectOption) => (
    <SelectItem key={String(o.value)} value={String(o.value)} disabled={o.disabled}>
      {o.label}
    </SelectItem>
  )
  return (
    <Select id={id} items={items} value={current} disabled={disabled} onValueChange={(next) => onValueChange(next === null ? "" : String(next))}>
      <SelectTrigger size={size} aria-label={ariaLabel} aria-invalid={invalid || undefined} className={className}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent>
        {clearLabel || options.length ? (
          <SelectGroup>
            {clearLabel ? <SelectItem value={null}>{clearLabel}</SelectItem> : null}
            {options.map(item)}
          </SelectGroup>
        ) : null}
        {groups.map((g, index) => (
          <Fragment key={g.label}>
            {index > 0 || clearLabel || options.length ? <SelectSeparator /> : null}
            <SelectGroup>
              <SelectLabel>{g.label}</SelectLabel>
              {g.options.map(item)}
            </SelectGroup>
          </Fragment>
        ))}
      </SelectContent>
    </Select>
  )
}
