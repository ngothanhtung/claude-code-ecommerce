import { useState, type FormEvent } from "react"
import { useMutation } from "@tanstack/react-query"
import { ErrorAlert } from "@/components/common"
import { QrImage } from "@/components/sale/qr-code"
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from "@/components/ui/alert-dialog"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { Spinner } from "@/components/ui/spinner"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { cancelTransfer, confirmTransfer, type OpenTransfer } from "@/lib/sale"

/**
 * A VietQR sale waiting for the transfer: the QR (also on the customer display), then "Đã nhận tiền" once the
 * cashier sees the money arrive (bank app / SMS), with the bank's transaction code if they want; or "Huỷ chuyển
 * khoản", which cancels the order and puts the cart back to take another payment.
 */
export function TransferDialog({ transfer }: { transfer: OpenTransfer | null }) {
  const money = useMoney()
  const [reference, setReference] = useState("")
  const [confirmCancel, setConfirmCancel] = useState(false)
  const confirm = useMutation({ mutationFn: (orderId: number) => confirmTransfer(orderId, reference), onSuccess: () => setReference("") })
  const cancel = useMutation({ mutationFn: (orderId: number) => cancelTransfer(orderId), onSuccess: () => setConfirmCancel(false) })
  const busy = confirm.isPending || cancel.isPending
  const sale = transfer?.sale
  const qr = sale?.vietQr

  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (sale) confirm.mutate(sale.orderId)
  }

  return (
    <>
      <Dialog open={!!transfer} onOpenChange={() => {}} disablePointerDismissal>
        <DialogContent className="sm:max-w-2xl" showCloseButton={false}>
          <DialogHeader>
            <DialogTitle>{t("Chuyển khoản VietQR · đơn #{0}", [sale?.orderId])}</DialogTitle>
            <DialogDescription>{t("Khách quét mã bằng ứng dụng ngân hàng. Bấm \"Đã nhận tiền\" khi thấy tiền vào tài khoản.")}</DialogDescription>
          </DialogHeader>
          {qr && (
            <div className="flex flex-col items-center gap-6 sm:flex-row sm:items-start">
              <QrImage payload={qr.payload} size={260} className="rounded-lg border" />
              <dl className="grid flex-1 grid-cols-[auto_1fr] gap-x-4 gap-y-2">
                <dt className="text-muted-foreground">{t("Số tiền")}</dt>
                <dd className="text-2xl font-medium tabular-nums">{money(qr.amount)}</dd>
                <dt className="text-muted-foreground">{t("Ngân hàng")}</dt>
                <dd>{qr.bankName}</dd>
                <dt className="text-muted-foreground">{t("Số tài khoản")}</dt>
                <dd className="tabular-nums" data-selectable>
                  {qr.accountNumber}
                </dd>
                <dt className="text-muted-foreground">{t("Chủ tài khoản")}</dt>
                <dd>{qr.accountName}</dd>
                <dt className="text-muted-foreground">{t("Nội dung")}</dt>
                <dd className="font-medium" data-selectable>
                  {qr.content}
                </dd>
              </dl>
            </div>
          )}
          <form id="transfer-confirm" onSubmit={submit}>
            <Field>
              <FieldLabel htmlFor="reference">{t("Mã giao dịch ngân hàng")}</FieldLabel>
              <Input id="reference" value={reference} onChange={(e) => setReference(e.target.value)} maxLength={100} autoComplete="off" />
              <FieldDescription>{t("Không bắt buộc. Giúp đối chiếu sao kê khi cần.")}</FieldDescription>
            </Field>
          </form>
          <ErrorAlert error={confirm.error ?? cancel.error} />
          <DialogFooter>
            <Button variant="outline" size="lg" disabled={busy} onClick={() => setConfirmCancel(true)}>
              {t("Huỷ chuyển khoản")}
            </Button>
            <Button type="submit" form="transfer-confirm" size="lg" disabled={busy}>
              {confirm.isPending && <Spinner data-icon="inline-start" />}
              {t("Đã nhận tiền")}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
      <AlertDialog open={confirmCancel} onOpenChange={setConfirmCancel}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t("Huỷ chuyển khoản?")}</AlertDialogTitle>
            <AlertDialogDescription>
              {transfer?.cart.lines.length
                ? t("Đơn #{0} bị huỷ và hàng được trả lại kho. Giỏ hàng được giữ để chọn cách thanh toán khác. Chỉ huỷ khi chắc chắn khách chưa chuyển tiền.", [sale?.orderId])
                : t("Đơn #{0} bị huỷ và các món quay lại bàn để thanh toán lại. Chỉ huỷ khi chắc chắn khách chưa chuyển tiền.", [sale?.orderId])}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={busy}>{t("Quay lại")}</AlertDialogCancel>
            <AlertDialogAction variant="destructive" disabled={busy} onClick={() => sale && cancel.mutate(sale.orderId)}>
              {cancel.isPending && <Spinner data-icon="inline-start" />}
              {t("Huỷ chuyển khoản")}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  )
}
