"use client";

import Image from "next/image";
import { ArrowRight, Gift, ImageOff, Loader2, Minus, Plus, Tag, Trash2 } from "lucide-react";
import { useState, useTransition } from "react";
import { checkCoupon, removeCartItem, setCartGiftCard, startCheckout, updateCartItem } from "@/app/actions/cart";
import { useT } from "@/components/i18n-provider";
import { formatMoney } from "@/lib/format";
import type { Cart, CartItem, CouponResult } from "@/lib/types";

/** Who the gift cards of a gift card line are for (emails only for e-gift cards). */
function GiftCardRecipient({ item, onError }: { item: CartItem; onError: (message: string | null) => void }) {
  const t = useT();
  const [pending, start] = useTransition();
  const [open, setOpen] = useState(false);
  const info = item.giftCard;
  const isVirtual = item.giftCardType === "virtual";
  const recipient = info?.recipientName || info?.recipientEmail;

  const save = (form: FormData) =>
    start(async () => {
      const value = (name: string) => String(form.get(name) ?? "").trim() || null;
      const result = await setCartGiftCard(item.id, {
        recipientName: value("recipientName"),
        recipientEmail: isVirtual ? value("recipientEmail") : null,
        senderName: value("senderName"),
        senderEmail: isVirtual ? value("senderEmail") : null,
        message: value("message"),
      });
      onError(result.ok ? null : result.error);
      if (result.ok) setOpen(false);
    });

  return (
    <div className="mt-2 text-sm">
      <button type="button" className="flex items-center gap-1.5 text-left hover:underline" onClick={() => setOpen((v) => !v)} aria-expanded={open}>
        <Gift className="size-4" />
        {isVirtual ? t("Thẻ quà tặng điện tử") : t("Thẻ quà tặng vật lý")}: {recipient || t("Tặng chính tôi")}
      </button>
      {open && (
        <form
          className="mt-3 grid gap-2 sm:grid-cols-2"
          onSubmit={(e) => {
            e.preventDefault();
            save(new FormData(e.currentTarget));
          }}
        >
          <input name="recipientName" className="input" maxLength={450} placeholder={t("Tên người nhận")} aria-label={t("Tên người nhận")} defaultValue={info?.recipientName ?? ""} />
          {isVirtual && (
            <input name="recipientEmail" type="email" className="input" maxLength={450} placeholder={t("Email người nhận")} aria-label={t("Email người nhận")} defaultValue={info?.recipientEmail ?? ""} />
          )}
          <input name="senderName" className="input" maxLength={450} placeholder={t("Tên của bạn")} aria-label={t("Tên của bạn")} defaultValue={info?.senderName ?? ""} />
          {isVirtual && (
            <input name="senderEmail" type="email" className="input" maxLength={450} placeholder={t("Email của bạn")} aria-label={t("Email của bạn")} defaultValue={info?.senderEmail ?? ""} />
          )}
          <textarea name="message" rows={2} className="input sm:col-span-2" maxLength={2000} placeholder={t("Lời nhắn")} aria-label={t("Lời nhắn")} defaultValue={info?.message ?? ""} />
          <p className="text-xs text-muted sm:col-span-2">{t("Để trống thì thẻ là của bạn. Mỗi sản phẩm là một thẻ.")}</p>
          <div className="sm:col-span-2">
            <button type="submit" className="btn-outline" disabled={pending}>
              {pending ? <Loader2 className="size-4 animate-spin" /> : t("Lưu")}
            </button>
          </div>
        </form>
      )}
    </div>
  );
}

function CartLine({ item, onError }: { item: CartItem; onError: (message: string | null) => void }) {
  const t = useT();
  const [pending, start] = useTransition();

  const setQuantity = (quantity: number) =>
    start(async () => {
      const result = quantity < 1 ? await removeCartItem(item.id) : await updateCartItem(item.id, quantity);
      onError(result.ok ? null : result.error);
    });

  return (
    <li className={`flex gap-4 py-6 ${pending ? "opacity-60" : ""}`}>
      <div className="relative flex size-24 shrink-0 items-center justify-center overflow-hidden rounded-xl bg-stone-100 sm:size-28">
        {item.imageUrl ? (
          <Image src={item.imageUrl} alt="" fill sizes="112px" className="object-cover" />
        ) : (
          <ImageOff className="size-8 text-stone-300" />
        )}
      </div>
      <div className="flex flex-1 flex-col">
        <div className="flex justify-between gap-4">
          <div>
            <p className="font-medium">{item.productName}</p>
            {item.options.length > 0 && <p className="mt-1 text-sm text-muted">{item.options.map((o) => `${o.name}: ${o.value}`).join(" · ")}</p>}
            <p className="mt-1 text-sm">{item.priceText}</p>
            {!item.isAvailable && <p className="mt-1 text-sm text-danger">{t("Sản phẩm không còn đủ hàng.")}</p>}
            {item.isGiftCard && <GiftCardRecipient item={item} onError={onError} />}
          </div>
          <p className="font-semibold">{item.lineTotalText}</p>
        </div>
        <div className="mt-auto flex items-center justify-between pt-3">
          <div className="flex items-center rounded-full border border-line bg-white">
            <button type="button" className="p-2.5" disabled={pending} onClick={() => setQuantity(item.quantity - 1)} aria-label={t("Giảm")}>
              <Minus className="size-3.5" />
            </button>
            <span className="w-8 text-center text-sm">{item.quantity}</span>
            <button type="button" className="p-2.5" disabled={pending} onClick={() => setQuantity(item.quantity + 1)} aria-label={t("Tăng")}>
              <Plus className="size-3.5" />
            </button>
          </div>
          <button type="button" className="flex items-center gap-1.5 text-sm text-muted hover:text-danger" disabled={pending} onClick={() => setQuantity(0)}>
            <Trash2 className="size-4" /> {t("Xoá")}
          </button>
        </div>
      </div>
    </li>
  );
}

export type Currency = { culture: string; code: string; decimals: number };

export function CartView({ cart, currency }: { cart: Cart; currency: Currency }) {
  const t = useT();
  const [error, setError] = useState<string | null>(null);
  const [coupon, setCoupon] = useState<CouponResult | null>(null);
  const [couponError, setCouponError] = useState<string | null>(null);
  const [checking, startChecking] = useTransition();
  const [ordering, startOrdering] = useTransition();

  const applyCoupon = (code: string) =>
    startChecking(async () => {
      setCouponError(null);
      const result = await checkCoupon(code);
      if (result.ok) setCoupon(result.data);
      else {
        setCoupon(null);
        setCouponError(result.error);
      }
    });

  const checkout = () =>
    startOrdering(async () => {
      setError(null);
      const result = await startCheckout(coupon?.couponCode ?? null);
      if (result && !result.ok) setError(result.error);
    });

  return (
    <div className="mt-8 grid gap-10 lg:grid-cols-[1fr_24rem]">
      <div>
        {error && <div className="alert-error mb-4">{error}</div>}
        <ul className="divide-y divide-line border-y border-line">
          {cart.items.map((item) => (
            <CartLine key={item.id} item={item} onError={setError} />
          ))}
        </ul>
      </div>

      <aside className="card h-fit p-6 lg:sticky lg:top-24">
        <h2 className="text-xl font-semibold">{t("Tóm tắt đơn hàng")}</h2>

        <form
          className="mt-5"
          onSubmit={(e) => {
            e.preventDefault();
            const code = String(new FormData(e.currentTarget).get("code") ?? "").trim();
            if (code) applyCoupon(code);
          }}
        >
          <label className="label" htmlFor="coupon">
            {t("Mã giảm giá")}
          </label>
          <div className="flex gap-2">
            <input id="coupon" name="code" className="input" placeholder={t("Nhập mã")} defaultValue={coupon?.couponCode} />
            <button type="submit" className="btn-outline shrink-0" disabled={checking}>
              {checking ? <Loader2 className="size-4 animate-spin" /> : t("Áp dụng")}
            </button>
          </div>
          {couponError && <p className="mt-2 text-sm text-danger">{couponError}</p>}
          {coupon && (
            <p className="mt-2 flex items-center gap-1.5 text-sm text-emerald-700">
              <Tag className="size-4" /> {coupon.couponRuleName}: −{coupon.discountText}
            </p>
          )}
        </form>

        <dl className="mt-6 space-y-3 border-t border-line pt-5 text-sm">
          <div className="flex justify-between">
            <dt className="text-muted">{t("Tạm tính")}</dt>
            <dd>{cart.subTotalText}</dd>
          </div>
          {cart.discount > 0 && (
            <div className="flex justify-between text-emerald-700">
              <dt>{t("Giảm giá")}</dt>
              <dd>−{cart.discountText}</dd>
            </div>
          )}
          {coupon && (
            <div className="flex justify-between text-emerald-700">
              <dt>
                {t("Mã giảm giá")} ({coupon.couponCode})
              </dt>
              <dd>−{coupon.discountText}</dd>
            </div>
          )}
          <div className="flex justify-between text-muted">
            <dt>{t("Phí vận chuyển")}</dt>
            <dd>{t("Tính ở bước thanh toán")}</dd>
          </div>
          <div className="flex justify-between border-t border-line pt-3 text-base font-semibold">
            <dt>{t("Tổng cộng")}</dt>
            <dd>
              {coupon
                ? formatMoney(Math.max(0, cart.subTotalWithDiscount - coupon.discountAmount), currency.culture, currency.code, currency.decimals)
                : cart.subTotalWithDiscountText}
            </dd>
          </div>
        </dl>

        <button type="button" className="btn-primary mt-6 w-full py-3" disabled={!cart.isValid || ordering} onClick={checkout}>
          {ordering ? <Loader2 className="size-4 animate-spin" /> : null}
          {t("Thanh toán")} <ArrowRight className="size-4" />
        </button>
        {!cart.isValid && <p className="mt-3 text-sm text-danger">{t("Vui lòng điều chỉnh các sản phẩm không còn đủ hàng.")}</p>}
      </aside>
    </div>
  );
}
