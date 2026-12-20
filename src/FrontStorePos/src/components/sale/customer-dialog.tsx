import { useEffect, useState, type FormEvent } from "react"
import { useMutation, useQuery } from "@tanstack/react-query"
import { SearchIcon, UserPlusIcon, UserXIcon } from "lucide-react"
import { ErrorAlert } from "@/components/common"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Item, ItemContent, ItemDescription, ItemGroup, ItemTitle } from "@/components/ui/item"
import { Spinner } from "@/components/ui/spinner"
import { get, post } from "@/lib/api"
import { cart } from "@/lib/cart"
import type { CartCustomer } from "@/lib/db"
import { t } from "@/lib/i18n"

type Customer = { id: number; fullName: string; email: string | null; phone: string | null }

/**
 * F4: pick the customer by phone, email or name, or create one quickly (name + phone). "Khách lẻ" = no customer.
 * `onChoose`: where the pick goes (default: the cart; restaurant bills keep their own).
 */
export function CustomerDialog({ open, onOpenChange, onChoose = cart.setCustomer }: { open: boolean; onOpenChange: (open: boolean) => void; onChoose?: (customer: CartCustomer | null) => void }) {
  const [q, setQ] = useState("")
  const [term, setTerm] = useState("")
  const [creating, setCreating] = useState(false)
  const [form, setForm] = useState({ fullName: "", phone: "", email: "" })

  useEffect(() => {
    const timer = setTimeout(() => setTerm(q.trim()), 250)
    return () => clearTimeout(timer)
  }, [q])
  useEffect(() => {
    if (open) {
      setQ("")
      setCreating(false)
    }
  }, [open])

  const results = useQuery({ queryKey: ["customers", term], queryFn: () => get<Customer[]>(`customers?q=${encodeURIComponent(term)}`), enabled: open && term.length >= 2 })
  const create = useMutation({ mutationFn: () => post<Customer>("customers", { fullName: form.fullName.trim(), phone: form.phone.trim(), email: form.email.trim() || null }) })

  const choose = (customer: CartCustomer | null) => {
    onChoose(customer)
    onOpenChange(false)
  }

  const submitNew = async (event: FormEvent) => {
    event.preventDefault()
    const customer = await create.mutateAsync()
    choose({ id: customer.id, fullName: customer.fullName, phone: customer.phone, email: customer.email })
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{creating ? t("Khách hàng mới") : t("Chọn khách hàng")}</DialogTitle>
        </DialogHeader>
        {creating ? (
          <form id="new-customer" onSubmit={submitNew}>
            <FieldGroup>
              <Field>
                <FieldLabel htmlFor="c-name">{t("Họ tên")}</FieldLabel>
                <Input id="c-name" value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} autoFocus required />
              </Field>
              <Field>
                <FieldLabel htmlFor="c-phone">{t("Số điện thoại")}</FieldLabel>
                <Input id="c-phone" inputMode="tel" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} required />
              </Field>
              <Field>
                <FieldLabel htmlFor="c-email">{t("Email (không bắt buộc)")}</FieldLabel>
                <Input id="c-email" type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
              </Field>
              <ErrorAlert error={create.error} />
            </FieldGroup>
          </form>
        ) : (
          <div className="flex flex-col gap-3">
            <InputGroup className="h-11">
              <InputGroupAddon>
                <SearchIcon />
              </InputGroupAddon>
              <InputGroupInput value={q} onChange={(e) => setQ(e.target.value)} placeholder={t("Số điện thoại, email hoặc tên")} autoFocus />
              {results.isFetching && (
                <InputGroupAddon align="inline-end">
                  <Spinner />
                </InputGroupAddon>
              )}
            </InputGroup>
            <ErrorAlert error={results.error} />
            <ItemGroup className="max-h-80 overflow-auto">
              {results.data?.map((c) => (
                <Item key={c.id} variant="outline" size="sm" render={<button type="button" />} className="min-h-11 text-left" onClick={() => choose({ id: c.id, fullName: c.fullName, phone: c.phone, email: c.email })}>
                  <ItemContent>
                    <ItemTitle>{c.fullName}</ItemTitle>
                    <ItemDescription>{[c.phone, c.email].filter(Boolean).join(" · ")}</ItemDescription>
                  </ItemContent>
                </Item>
              ))}
              {term.length >= 2 && results.data?.length === 0 && <p className="py-2 text-muted-foreground">{t("Không tìm thấy khách hàng.")}</p>}
            </ItemGroup>
          </div>
        )}
        <DialogFooter>
          {creating ? (
            <>
              <Button variant="outline" size="lg" onClick={() => setCreating(false)}>
                {t("Quay lại")}
              </Button>
              <Button type="submit" form="new-customer" size="lg" disabled={create.isPending}>
                {create.isPending && <Spinner data-icon="inline-start" />}
                {t("Lưu và chọn")}
              </Button>
            </>
          ) : (
            <>
              <Button variant="outline" size="lg" onClick={() => choose(null)}>
                <UserXIcon data-icon="inline-start" />
                {t("Khách lẻ")}
              </Button>
              <Button
                size="lg"
                onClick={() => {
                  const digits = q.replace(/\D/g, "")
                  setForm({ fullName: digits.length >= 8 ? "" : q.trim(), phone: digits.length >= 8 ? q.trim() : "", email: "" })
                  setCreating(true)
                }}
              >
                <UserPlusIcon data-icon="inline-start" />
                {t("Khách mới")}
              </Button>
            </>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
