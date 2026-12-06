"use client";

import Image from "next/image";
import { useRouter } from "next/navigation";
import { Banknote, CreditCard, Gift, ImageOff, Loader2, Lock, MapPin, Plus, Ticket, Truck, X } from "lucide-react";
import { useEffect, useMemo, useState, useTransition } from "react";
import { applyGiftCard, placeOrder, quoteShipping, removeGiftCard, setRewardPoints } from "@/app/actions/checkout";
import { AddressFields, emptyAddress, isAddressComplete, type AddressDraft } from "@/components/address-fields";
import { useI18n, useT } from "@/components/i18n-provider";
import { addressLine } from "@/lib/format";
import type { ActionResult, Checkout, Country, DeliveryRequest, PaymentMethod, SavedAddress, ShippingQuote } from "@/lib/types";

/** Payment flows this web client can complete: cash on delivery and redirect gateways (MoMo, Ngân Lượng). */
const SUPPORTED_FLOWS = ["offline", "redirect"];

function Step({ n, title, children }: { n: number; title: string; children: React.ReactNode }) {
  return (
    <section className="card p-6">
      <h2 className="flex items-center gap-3 font-sans text-lg font-semibold">
        <span className="flex size-7 items-center justify-center rounded-full bg-brand text-sm text-white">{n}</span>
        {title}
      </h2>
      <div className="mt-5">{children}</div>
    </section>
  );
}

export function CheckoutForm({
  checkout: initial,
  addresses,
  countries,
  paymentMethods,
  sidebar,
}: {
  checkout: Checkout;
  addresses: SavedAddress[];
  countries: Country[];
  paymentMethods: PaymentMethod[];
  /** Widgets of the checkout-sidebar zone (rendered on the server), below the order summary. */
  sidebar?: React.ReactNode;
}) {
  const t = useT();
  const { culture } = useI18n();
  const router = useRouter();
  const defaultAddress = addresses.find((a) => a.isDefaultShipping) ?? addresses[0];
  const [addressId, setAddressId] = useState<number | "new">(defaultAddress?.id ?? "new");
  const [draft, setDraft] = useState<AddressDraft>(() => emptyAddress(countries));
  const [lastQuote, setQuote] = useState<ShippingQuote | null>(null);
  const [shippingMethod, setShippingMethod] = useState<string | null>(initial.shippingMethod);
  const [quoteError, setQuoteError] = useState<string | null>(null);
  const [quoting, setQuoting] = useState(false);
  const [note, setNote] = useState("");
  const usable = paymentMethods.filter((m) => m.availableInApi && m.flow && SUPPORTED_FLOWS.includes(m.flow));
  const [payment, setPayment] = useState(usable[0]?.id ?? "");
  const [error, setError] = useState<string | null>(null);
  const [placing, startPlacing] = useTransition();
  // The checkout as last returned by a reward points / gift card change.
  const [pointsCheckout, setPointsCheckout] = useState<Checkout | null>(null);
  const [giftCardError, setGiftCardError] = useState<string | null>(null);
  const [changingGiftCards, startChangingGiftCards] = useTransition();
  const [togglingPoints, startTogglingPoints] = useTransition();
  // The box follows the click right away; the server's answer settles it.
  const [pendingUse, setPendingUse] = useState<boolean | null>(null);

  const draftComplete = isAddressComplete(draft, countries);
  const address = useMemo(
    () => (addressId === "new" ? (draftComplete ? { shippingAddress: draft as DeliveryRequest["shippingAddress"] } : null) : { shippingAddressId: addressId }),
    [addressId, draft, draftComplete],
  );
  const addressKey = JSON.stringify(address);
  const quote = address ? lastQuote : null;
  const checkout = quote?.checkout ?? pointsCheckout ?? initial;
  const points = checkout.rewardPoints;

  // The answer holds every total (the checkout keeps the quoted shipping fee), so it replaces the quote's copy.
  const toggleRewardPoints = (use: boolean) => {
    // Outside the transition, so the box shows the new state at once.
    setPendingUse(use);
    startTogglingPoints(async () => {
      setError(null);
      const result = await setRewardPoints(initial.id, use);
      setPendingUse(null);
      if (!result.ok) {
        setError(result.error);
        return;
      }
      setPointsCheckout(result.data);
      setQuote((q) => (q ? { ...q, checkout: result.data } : q));
    });
  };

  const changeGiftCards = (change: () => Promise<ActionResult<Checkout>>, form?: HTMLFormElement) =>
    startChangingGiftCards(async () => {
      setGiftCardError(null);
      const result = await change();
      if (!result.ok) {
        setGiftCardError(result.error);
        return;
      }
      form?.reset();
      setPointsCheckout(result.data);
      setQuote((q) => (q ? { ...q, checkout: result.data } : q));
    });

  // Quote shipping whenever the address or the method changes (typed addresses wait for a pause).
  useEffect(() => {
    if (!address) return;
    let active = true;
    const timer = setTimeout(
      async () => {
        setQuoting(true);
        const result = await quoteShipping(initial.id, { ...address, shippingMethod });
        if (!active) return;
        setQuoting(false);
        if (result.ok) {
          setQuote(result.data);
          setQuoteError(null);
          if (result.data.selectedShippingMethod !== shippingMethod) setShippingMethod(result.data.selectedShippingMethod);
        } else {
          setQuote(null);
          setQuoteError(result.error);
        }
      },
      addressId === "new" ? 600 : 0,
    );
    return () => {
      active = false;
      clearTimeout(timer);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- addressKey stands for `address`.
  }, [addressKey, shippingMethod, initial.id]);

  // Reward points and gift cards cover the order (known once shipping is quoted): placed without a payment method.
  const noPayment = Boolean(quote) && !checkout.paymentRequired;
  const method = noPayment ? "NoPayment" : payment;
  const canPlace = Boolean(address && quote && shippingMethod && method) && !quoting && !placing && !togglingPoints && !changingGiftCards;

  const submit = () =>
    startPlacing(async () => {
      if (!address) return;
      setError(null);
      const delivery: DeliveryRequest = {
        ...address,
        shippingMethod,
        useShippingAddressAsBillingAddress: true,
        orderNote: note.trim() || null,
      };
      const result = await placeOrder(initial.id, delivery, method);
      if (!result.ok) {
        setError(result.error);
        return;
      }
      const { payment: outcome, orderId } = result.data;
      if (outcome.status === "redirect" && outcome.redirectUrl) {
        window.location.href = outcome.redirectUrl;
      } else if (outcome.status === "failed") {
        setError(outcome.message || t("Thanh toán không thành công."));
      } else {
        router.push(`/checkout/complete/${orderId}`);
      }
    });

  return (
    <div className="mt-8 grid gap-10 lg:grid-cols-[1fr_26rem]">
      <div className="space-y-6">
        <Step n={1} title={t("Địa chỉ giao hàng")}>
          <div className="space-y-3">
            {addresses.map((a) => (
              <label key={a.id} className={`flex cursor-pointer gap-3 rounded-xl border p-4 ${addressId === a.id ? "border-brand bg-brand-soft/50" : "border-line"}`}>
                <input type="radio" name="address" className="mt-1 accent-brand" checked={addressId === a.id} onChange={() => setAddressId(a.id)} />
                <span className="text-sm">
                  <span className="font-medium">
                    {a.contactName} · {a.phone}
                  </span>
                  <span className="mt-0.5 flex items-start gap-1.5 text-muted">
                    <MapPin className="mt-0.5 size-3.5 shrink-0" /> {addressLine(a)}
                  </span>
                </span>
              </label>
            ))}
            <label className={`flex cursor-pointer items-center gap-3 rounded-xl border p-4 ${addressId === "new" ? "border-brand bg-brand-soft/50" : "border-line"}`}>
              <input type="radio" name="address" className="accent-brand" checked={addressId === "new"} onChange={() => setAddressId("new")} />
              <span className="flex items-center gap-1.5 text-sm font-medium">
                <Plus className="size-4" /> {t("Địa chỉ mới")}
              </span>
            </label>
            {addressId === "new" && (
              <div className="pt-2">
                <AddressFields value={draft} onChange={setDraft} countries={countries} idPrefix="shipping" />
              </div>
            )}
          </div>
        </Step>

        <Step n={2} title={t("Phương thức vận chuyển")}>
          {!address ? (
            <p className="text-sm text-muted">{t("Nhập địa chỉ giao hàng để xem phí vận chuyển.")}</p>
          ) : quoteError ? (
            <p className="alert-error">{quoteError}</p>
          ) : !quote ? (
            <p className="flex items-center gap-2 text-sm text-muted">
              <Loader2 className="size-4 animate-spin" /> {t("Đang tính phí vận chuyển…")}
            </p>
          ) : (
            <div className={`space-y-3 ${quoting ? "opacity-60" : ""}`}>
              {quote.shippingOptions.map((o) => (
                <label key={o.name} className={`flex cursor-pointer items-center gap-3 rounded-xl border p-4 ${shippingMethod === o.name ? "border-brand bg-brand-soft/50" : "border-line"}`}>
                  <input type="radio" name="shipping" className="accent-brand" checked={shippingMethod === o.name} onChange={() => setShippingMethod(o.name)} />
                  <Truck className="size-5 text-muted" />
                  <span className="flex-1 text-sm">
                    <span className="font-medium">{o.name}</span>
                    {o.description && <span className="block text-muted">{o.description}</span>}
                  </span>
                  <span className="text-sm font-medium">{o.price > 0 ? o.priceText : t("Miễn phí")}</span>
                </label>
              ))}
            </div>
          )}
        </Step>

        <Step n={3} title={t("Phương thức thanh toán")}>
          {noPayment ? (
            <p className="flex items-center gap-2 rounded-xl border border-line p-4 text-sm">
              <Ticket className="size-5 text-brand" /> {t("Thẻ quà tặng và điểm thưởng đã trả toàn bộ đơn hàng, không cần thanh toán thêm.")}
            </p>
          ) : usable.length === 0 ? (
            <p className="alert-error">{t("Chưa có phương thức thanh toán nào dùng được.")}</p>
          ) : (
            <div className="space-y-3">
              {usable.map((m) => (
                <label key={m.id} className={`flex cursor-pointer items-center gap-3 rounded-xl border p-4 ${payment === m.id ? "border-brand bg-brand-soft/50" : "border-line"}`}>
                  <input type="radio" name="payment" className="accent-brand" checked={payment === m.id} onChange={() => setPayment(m.id)} />
                  {m.flow === "offline" ? <Banknote className="size-5 text-muted" /> : <CreditCard className="size-5 text-muted" />}
                  <span className="text-sm font-medium">{m.name}</span>
                  {m.flow === "redirect" && <span className="ml-auto text-xs text-muted">{t("Chuyển đến cổng thanh toán")}</span>}
                </label>
              ))}
            </div>
          )}
          <label className="label mt-6" htmlFor="note">
            {t("Ghi chú đơn hàng")}
          </label>
          <textarea id="note" className="input min-h-24" maxLength={1000} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("Ví dụ: giao giờ hành chính")} />
        </Step>
      </div>

      <div className="h-fit space-y-6 lg:sticky lg:top-24">
        <aside className="card p-6">
          <h2 className="font-sans text-lg font-semibold">{t("Đơn hàng của bạn")}</h2>
          <ul className="mt-5 space-y-4">
            {checkout.items.map((item) => (
              <li key={item.productId} className="flex gap-3">
                <div className="relative flex size-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-stone-100">
                  {item.imageUrl ? <Image src={item.imageUrl} alt="" fill sizes="64px" className="object-cover" /> : <ImageOff className="size-5 text-stone-300" />}
                  <span className="absolute right-0.5 top-0.5 flex size-5 items-center justify-center rounded-full bg-ink text-[11px] text-white">{item.quantity}</span>
                </div>
                <div className="flex-1 text-sm">
                  <p className="font-medium">{item.productName}</p>
                  {item.giftCardType && (
                    <p className="text-muted">
                      {item.giftCardType === "virtual" ? t("Thẻ quà tặng điện tử") : t("Thẻ quà tặng vật lý")}
                      {item.giftCardRecipient ? `: ${item.giftCardRecipient}` : ""}
                    </p>
                  )}
                  {item.options.length > 0 && <p className="text-muted">{item.options.map((o) => `${o.key}: ${o.value}`).join(" · ")}</p>}
                </div>
                <p className="text-sm">{item.priceText}</p>
              </li>
            ))}
          </ul>
          {points && (
            <div className="mt-6 rounded-xl border border-line p-4 text-sm">
              <label className={`flex items-start gap-3 ${points.usablePoints > 0 || points.use ? "cursor-pointer" : "opacity-60"}`}>
                <input
                  type="checkbox"
                  className="mt-0.5 accent-brand"
                  checked={pendingUse ?? points.use}
                  disabled={togglingPoints || (points.usablePoints === 0 && !points.use)}
                  onChange={(e) => toggleRewardPoints(e.target.checked)}
                />
                <span className="flex-1">
                  <span className="flex items-center gap-1.5 font-medium">
                    <Gift className="size-4 text-brand" />
                    {points.usablePoints > 0 ? t("Dùng {0} điểm thưởng (−{1})", points.usablePoints.toLocaleString(culture), points.usableAmountText) : t("Dùng điểm thưởng")}
                    {togglingPoints && <Loader2 className="size-3.5 animate-spin" />}
                  </span>
                  <span className="mt-0.5 block text-muted">{t("Số dư: {0} điểm", points.balance.toLocaleString(culture))}</span>
                  {points.minimumToUse > 0 && points.balance < points.minimumToUse && (
                    <span className="mt-0.5 block text-muted">{t("Cần tối thiểu {0} điểm mới dùng được.", points.minimumToUse.toLocaleString(culture))}</span>
                  )}
                </span>
              </label>
            </div>
          )}
          {(checkout.giftCards.enabled || checkout.giftCards.applied.length > 0) && (
            <div className="mt-4 rounded-xl border border-line p-4 text-sm">
              <p className="flex items-center gap-1.5 font-medium">
                <Ticket className="size-4 text-brand" /> {t("Thẻ quà tặng")}
                {changingGiftCards && <Loader2 className="size-3.5 animate-spin" />}
              </p>
              {checkout.giftCards.applied.map((card) => (
                <div key={card.code} className="mt-2 flex items-start justify-between gap-3">
                  <span>
                    <span className="font-mono">{card.code}</span>: −{card.amountText}
                    <span className="block text-muted">{t("Số dư sau đơn này: {0}", card.remainingAfterText)}</span>
                  </span>
                  <button
                    type="button"
                    className="text-muted hover:text-danger"
                    disabled={changingGiftCards}
                    onClick={() => changeGiftCards(() => removeGiftCard(initial.id, card.code))}
                    aria-label={t("Bỏ thẻ {0}", card.code)}
                  >
                    <X className="size-4" />
                  </button>
                </div>
              ))}
              {checkout.giftCards.enabled && (
                <form
                  className="mt-3 flex gap-2"
                  onSubmit={(e) => {
                    e.preventDefault();
                    const form = e.currentTarget;
                    const code = String(new FormData(form).get("giftCardCode") ?? "").trim();
                    if (code) changeGiftCards(() => applyGiftCard(initial.id, code), form);
                  }}
                >
                  <input name="giftCardCode" className="input" maxLength={64} autoComplete="off" placeholder={t("Nhập mã thẻ quà tặng")} aria-label={t("Mã thẻ quà tặng")} />
                  <button type="submit" className="btn-outline shrink-0" disabled={changingGiftCards}>
                    {t("Áp dụng")}
                  </button>
                </form>
              )}
              {giftCardError && <p className="mt-2 text-danger">{giftCardError}</p>}
            </div>
          )}
          <dl className="mt-6 space-y-3 border-t border-line pt-5 text-sm">
            <div className="flex justify-between">
              <dt className="text-muted">{t("Tạm tính")}</dt>
              <dd>{checkout.subTotalText}</dd>
            </div>
            {checkout.discount > 0 && (
              <div className="flex justify-between text-emerald-700">
                <dt>
                  {t("Giảm giá")} {checkout.couponCode && `(${checkout.couponCode})`}
                </dt>
                <dd>−{checkout.discountText}</dd>
              </div>
            )}
            <div className="flex justify-between">
              <dt className="text-muted">{t("Phí vận chuyển")}</dt>
              <dd>{quote ? checkout.shippingAmountText : "—"}</dd>
            </div>
            {!!checkout.taxAmount && (
              <div className="flex justify-between">
                <dt className="text-muted">{checkout.isProductPriceIncludeTax ? t("Đã gồm thuế") : t("Thuế")}</dt>
                <dd>{checkout.taxAmountText}</dd>
              </div>
            )}
            {points && points.redeemedPoints > 0 && (
              <div className="flex justify-between text-emerald-700">
                <dt>{t("Điểm thưởng ({0} điểm)", points.redeemedPoints.toLocaleString(culture))}</dt>
                <dd>−{points.redeemedAmountText}</dd>
              </div>
            )}
            {checkout.giftCards.amount > 0 && (
              <div className="flex justify-between text-emerald-700">
                <dt>{t("Thẻ quà tặng")}</dt>
                <dd>−{checkout.giftCards.amountText}</dd>
              </div>
            )}
            <div className="flex justify-between border-t border-line pt-3 text-base font-semibold">
              <dt>{t("Tổng cộng")}</dt>
              <dd>{checkout.orderTotalText}</dd>
            </div>
          </dl>
          {points?.pointsToEarn ? (
            <p className="mt-3 flex items-center gap-1.5 text-sm text-muted">
              <Gift className="size-4" /> {t("Bạn sẽ nhận {0} điểm thưởng với đơn hàng này.", points.pointsToEarn.toLocaleString(culture))}
            </p>
          ) : null}
          {checkout.couponError && <p className="mt-3 text-sm text-danger">{checkout.couponError}</p>}
          {error && <p className="alert-error mt-4">{error}</p>}
          <button type="button" className="btn-primary mt-6 w-full py-3" disabled={!canPlace} onClick={submit}>
            {placing ? <Loader2 className="size-4 animate-spin" /> : <Lock className="size-4" />}
            {t("Đặt hàng")}
          </button>
        </aside>
        {sidebar}
      </div>
    </div>
  );
}
