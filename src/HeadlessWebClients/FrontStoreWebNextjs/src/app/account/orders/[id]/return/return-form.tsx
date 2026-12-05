"use client";

import Image from "next/image";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";
import { ImageOff } from "lucide-react";
import { submitReturnRequest } from "@/app/actions/returns";
import { SubmitButton } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";
import type { ReturnForm } from "@/lib/types";

export function ReturnRequestForm({ form }: { form: ReturnForm }) {
  const t = useT();
  const router = useRouter();
  const [quantities, setQuantities] = useState<Record<number, number>>({});
  const [error, setError] = useState<string | null>(null);
  const [pending, start] = useTransition();
  const returnable = form.items.some((i) => i.availableQuantity > 0);

  return (
    <form
      className="space-y-6"
      onSubmit={(e) => {
        e.preventDefault();
        const data = new FormData(e.currentTarget);
        const items = Object.entries(quantities)
          .filter(([, quantity]) => quantity > 0)
          .map(([orderItemId, quantity]) => ({ orderItemId: Number(orderItemId), quantity }));
        if (items.length === 0) {
          setError(t("Hãy chọn số lượng trả cho ít nhất một sản phẩm."));
          return;
        }
        start(async () => {
          const result = await submitReturnRequest(form.orderId, {
            items,
            reasonId: data.get("reasonId") ? Number(data.get("reasonId")) : null,
            actionId: data.get("actionId") ? Number(data.get("actionId")) : null,
            comments: String(data.get("comments") ?? ""),
          });
          if (!result.ok) {
            setError(result.error);
            return;
          }
          router.push(`/account/returns?sent=${encodeURIComponent(result.data.map((r) => `#${r.customNumber}`).join(", "))}`);
        });
      }}
    >
      {error && (
        <p className="alert-error" role="alert">
          {error}
        </p>
      )}
      <div className="card">
        <ul className="divide-y divide-line">
          {form.items.map((item) => (
            <li key={item.orderItemId} className="flex flex-wrap items-center gap-4 p-5">
              <div className="relative flex size-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-stone-100">
                {item.imageUrl ? <Image src={item.imageUrl} alt="" fill sizes="64px" className="object-cover" /> : <ImageOff className="size-5 text-stone-300" />}
              </div>
              <div className="min-w-0 flex-1 text-sm">
                <p className="font-medium">{item.productName}</p>
                {item.options.length > 0 && <p className="text-muted">{item.options.map((o) => `${o.name}: ${o.value}`).join(" · ")}</p>}
                <p className="mt-1 text-muted">
                  {item.productPriceText} · {t("Đã mua: {0}", item.orderedQuantity)}
                </p>
              </div>
              {item.availableQuantity > 0 ? (
                <label className="flex items-center gap-2 text-sm">
                  <span className="text-muted">{t("Số lượng trả")}</span>
                  <select
                    className="input w-20"
                    value={quantities[item.orderItemId] ?? 0}
                    onChange={(e) => setQuantities((q) => ({ ...q, [item.orderItemId]: Number(e.target.value) }))}
                  >
                    {Array.from({ length: item.availableQuantity + 1 }, (_, n) => (
                      <option key={n} value={n}>
                        {n}
                      </option>
                    ))}
                  </select>
                </label>
              ) : (
                <span className="text-sm text-muted">{t("Đã gửi yêu cầu")}</span>
              )}
            </li>
          ))}
        </ul>
      </div>

      {returnable ? (
        <div className="max-w-lg space-y-5">
          {form.reasons.length > 0 && (
            <div>
              <label className="label" htmlFor="reasonId">
                {t("Lý do trả hàng")}
              </label>
              <select id="reasonId" name="reasonId" className="input" required defaultValue="">
                <option value="" disabled>
                  {t("Chọn lý do")}
                </option>
                {form.reasons.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.name}
                  </option>
                ))}
              </select>
            </div>
          )}
          {form.actions.length > 0 && (
            <div>
              <label className="label" htmlFor="actionId">
                {t("Hướng xử lý mong muốn")}
              </label>
              <select id="actionId" name="actionId" className="input" required defaultValue="">
                <option value="" disabled>
                  {t("Chọn hướng xử lý")}
                </option>
                {form.actions.map((a) => (
                  <option key={a.id} value={a.id}>
                    {a.name}
                  </option>
                ))}
              </select>
            </div>
          )}
          <div>
            <label className="label" htmlFor="comments">
              {t("Ghi chú của bạn")}
            </label>
            <textarea id="comments" name="comments" rows={4} maxLength={2000} className="input" placeholder={t("Mô tả vấn đề (không bắt buộc)")} />
          </div>
          <SubmitButton pending={pending}>{t("Gửi yêu cầu trả hàng")}</SubmitButton>
        </div>
      ) : (
        <p className="text-sm text-muted">
          {t("Mọi sản phẩm trong đơn hàng này đều đã có yêu cầu trả hàng.")}{" "}
          <Link href="/account/returns" className="text-brand hover:underline">
            {t("Yêu cầu trả hàng")}
          </Link>
        </p>
      )}
    </form>
  );
}
