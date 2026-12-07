import type { Metadata } from "next";
import Image from "next/image";
import Link from "next/link";
import { notFound } from "next/navigation";
import { ArrowLeft, Gift, ImageOff, Ticket, Undo2 } from "lucide-react";
import { OrderStatus } from "@/components/order-status";
import { ShipmentTrackingList } from "@/components/shipment-tracking";
import { getStoreInfo, publicGet, storeFind } from "@/lib/api";
import { addressLine, formatDate } from "@/lib/format";
import { getT } from "@/lib/server-i18n";
import type { MapSettings, OrderDetail, ShipmentTracking } from "@/lib/types";

export async function generateMetadata({ params }: PageProps<"/account/orders/[id]">): Promise<Metadata> {
  const [{ t }, { id }] = await Promise.all([getT(), params]);
  return { title: t("Đơn hàng #{0}", id), robots: { index: false } };
}

export default async function OrderPage({ params }: PageProps<"/account/orders/[id]">) {
  const { id } = await params;
  if (!/^\d+$/.test(id)) notFound();
  const [{ t, culture }, store, order] = await Promise.all([getT(), getStoreInfo(), storeFind<OrderDetail>(`/orders/${id}`)]);
  if (!order) notFound();
  const shipments = (await storeFind<ShipmentTracking[]>(`/orders/${id}/shipments`)) ?? [];
  const map = shipments.length ? await publicGet<MapSettings>("/shipping/map", {}, 3600).catch(() => null) : null;

  const totals = order.totals;
  const rows: [string, string, boolean?][] = [
    [t("Tạm tính"), totals.subTotalText],
    ...(totals.discountAmount > 0 ? [[t("Giảm giá"), `−${totals.discountAmountText}`] as [string, string]] : []),
    [t("Phí vận chuyển"), totals.shippingFeeAmountText],
    ...(totals.taxAmount > 0 ? [[t("Thuế"), totals.taxAmountText] as [string, string]] : []),
    ...(totals.paymentFeeAmount > 0 ? [[t("Phí thanh toán"), totals.paymentFeeAmountText] as [string, string]] : []),
    ...(order.rewardPoints.redeemedPoints > 0
      ? [[t("Điểm thưởng ({0} điểm)", order.rewardPoints.redeemedPoints.toLocaleString(culture)), `−${totals.redeemedRewardPointsAmountText}`] as [string, string]]
      : []),
    ...(totals.giftCardAmount > 0
      ? [[t("Thẻ quà tặng ({0})", order.giftCards.map((g) => g.code).join(", ")), `−${totals.giftCardAmountText}`] as [string, string]]
      : []),
    [t("Tổng cộng"), totals.orderTotalText, true],
  ];

  return (
    <section className="space-y-6">
      <Link href="/account/orders" className="inline-flex items-center gap-1.5 text-sm text-muted hover:text-ink">
        <ArrowLeft className="size-4" /> {t("Đơn hàng của tôi")}
      </Link>
      <div className="flex flex-wrap items-center gap-3">
        <h2 className="text-3xl font-semibold">{t("Đơn hàng #{0}", order.id)}</h2>
        <OrderStatus status={order.status} t={t} />
      </div>
      <p className="text-sm text-muted">{formatDate(order.createdOn, culture, store.timeZone, true)}</p>
      {order.canRequestReturn && (
        <div className="flex flex-wrap items-center gap-3">
          <Link href={`/account/orders/${order.id}/return`} className="btn-outline">
            <Undo2 className="size-4" /> {t("Trả hàng")}
          </Link>
          <span className="text-sm text-muted">{t("Đơn hàng có vấn đề? Gửi yêu cầu trả hoặc đổi hàng.")}</span>
        </div>
      )}

      <ShipmentTrackingList shipments={shipments} map={map} t={t} culture={culture} timeZone={store.timeZone} />

      <div className="card">
        <ul className="divide-y divide-line">
          {order.items.map((item) => (
            <li key={item.productId} className="flex gap-4 p-5">
              <div className="relative flex size-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-stone-100">
                {item.imageUrl ? <Image src={item.imageUrl} alt="" fill sizes="64px" className="object-cover" /> : <ImageOff className="size-5 text-stone-300" />}
              </div>
              <div className="flex-1 text-sm">
                <p className="font-medium">{item.productName}</p>
                {item.options.length > 0 && <p className="text-muted">{item.options.map((o) => `${o.name}: ${o.value}`).join(" · ")}</p>}
                {item.giftCardRecipient && <p className="text-muted">{t("Thẻ quà tặng cho {0}", item.giftCardRecipient)}</p>}
                <p className="mt-1 text-muted">
                  {item.productPriceText} × {item.quantity}
                </p>
              </div>
              <p className="text-sm font-medium">{item.lineTotalText}</p>
            </li>
          ))}
        </ul>
        <dl className="space-y-2 border-t border-line p-5 text-sm">
          {rows.map(([label, value, strong]) => (
            <div key={label} className={`flex justify-between ${strong ? "border-t border-line pt-3 text-base font-semibold" : ""}`}>
              <dt className={strong ? "" : "text-muted"}>{label}</dt>
              <dd>{value}</dd>
            </div>
          ))}
        </dl>
        {order.giftCards.some((g) => g.returned) && (
          <p className="flex items-center gap-1.5 border-t border-line px-5 py-3 text-sm text-muted">
            <Ticket className="size-4" />
            {t("Số tiền trả bằng thẻ quà tặng đã được hoàn lại vào thẻ.")}
          </p>
        )}
        {order.rewardPoints.earnedPoints > 0 && (
          <p className="flex items-center gap-1.5 border-t border-line px-5 py-3 text-sm text-muted">
            <Gift className="size-4" />
            {order.rewardPoints.earnedReversed
              ? t("{0} điểm thưởng của đơn hàng này đã bị thu hồi.", order.rewardPoints.earnedPoints.toLocaleString(culture))
              : t("Đơn hàng này giúp bạn tích {0} điểm thưởng.", order.rewardPoints.earnedPoints.toLocaleString(culture))}
          </p>
        )}
      </div>

      <div className="grid gap-6 sm:grid-cols-2">
        {order.shippingAddress && (
          <div className="card p-5 text-sm">
            <p className="font-semibold">{t("Địa chỉ giao hàng")}</p>
            <p className="mt-2">
              {order.shippingAddress.contactName} · {order.shippingAddress.phone}
            </p>
            <p className="mt-1 text-muted">{addressLine(order.shippingAddress)}</p>
          </div>
        )}
        <div className="card space-y-1 p-5 text-sm">
          <p className="font-semibold">{t("Thanh toán & vận chuyển")}</p>
          <p className="pt-1">
            <span className="text-muted">{t("Phương thức thanh toán")}:</span> {order.paymentMethod ?? "—"}
          </p>
          <p>
            <span className="text-muted">{t("Vận chuyển")}:</span> {order.shippingMethod ?? "—"}
          </p>
          {order.couponCode && (
            <p>
              <span className="text-muted">{t("Mã giảm giá")}:</span> {order.couponCode}
            </p>
          )}
          {order.orderNote && (
            <p>
              <span className="text-muted">{t("Ghi chú")}:</span> {order.orderNote}
            </p>
          )}
        </div>
      </div>
    </section>
  );
}
