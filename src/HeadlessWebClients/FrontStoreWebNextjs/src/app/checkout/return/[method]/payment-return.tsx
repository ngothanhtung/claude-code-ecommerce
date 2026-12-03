"use client";

import Link from "next/link";
import { CircleCheck, CircleX, Clock, Loader2 } from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { confirmPayment } from "@/app/actions/checkout";
import { useT } from "@/components/i18n-provider";
import type { ActionResult, OrderPayment } from "@/lib/types";

export function PaymentReturn({ method, data }: { method: string; data: Record<string, string> }) {
  const t = useT();
  const [result, setResult] = useState<ActionResult<OrderPayment> | null>(null);
  const started = useRef(false);

  useEffect(() => {
    // Confirming is safe to repeat, but once per visit is enough.
    if (started.current) return;
    started.current = true;
    confirmPayment(method, data).then(setResult);
  }, [method, data]);

  if (!result) {
    return (
      <>
        <Loader2 className="size-12 animate-spin text-brand" />
        <p className="mt-6 text-muted">{t("Đang xác nhận thanh toán…")}</p>
      </>
    );
  }

  if (!result.ok) {
    return (
      <>
        <CircleX className="size-16 text-danger" strokeWidth={1.5} />
        <h1 className="mt-6 text-3xl font-semibold">{t("Không xác nhận được thanh toán")}</h1>
        <p className="mt-4 text-muted">{result.error}</p>
        <Link href="/account/orders" className="btn-outline mt-8">
          {t("Đơn hàng của tôi")}
        </Link>
      </>
    );
  }

  const { orderId, payment } = result.data;
  const paid = payment.status === "paid" || payment.status === "placed";
  const Icon = paid ? CircleCheck : payment.status === "pending" ? Clock : CircleX;

  return (
    <>
      <Icon className={`size-16 ${paid ? "text-brand" : payment.status === "pending" ? "text-amber-500" : "text-danger"}`} strokeWidth={1.5} />
      <h1 className="mt-6 text-3xl font-semibold">
        {paid ? t("Thanh toán thành công") : payment.status === "pending" ? t("Đang chờ cổng thanh toán xác nhận") : t("Thanh toán không thành công.")}
      </h1>
      {payment.message && <p className="mt-4 text-muted">{payment.message}</p>}
      <Link href={`/account/orders/${orderId}`} className="btn-primary mt-8">
        {t("Xem đơn hàng")}
      </Link>
    </>
  );
}
