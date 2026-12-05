import type { Metadata } from "next";
import Image from "next/image";
import Link from "next/link";
import { ImageOff, Undo2 } from "lucide-react";
import { ReturnStatus } from "@/components/return-status";
import { getStoreInfo, storeApi } from "@/lib/api";
import { formatDate } from "@/lib/format";
import { getT } from "@/lib/server-i18n";
import type { ReturnRequest } from "@/lib/types";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Yêu cầu trả hàng"), robots: { index: false } };
}

export default async function ReturnsPage({ searchParams }: PageProps<"/account/returns">) {
  const { sent } = await searchParams;
  const [{ t, culture }, store, requests] = await Promise.all([getT(), getStoreInfo(), storeApi<ReturnRequest[]>("/return-requests")]);

  return (
    <section>
      <h2 className="mb-6 font-sans text-lg font-semibold">{t("Yêu cầu trả hàng")}</h2>
      {typeof sent === "string" && sent && (
        <p className="alert-success mb-6" role="status">
          {t("Đã gửi yêu cầu trả hàng {0}. Chúng tôi sẽ email cho bạn khi trạng thái thay đổi.", sent)}
        </p>
      )}
      {requests.length === 0 ? (
        <div className="card flex flex-col items-center gap-4 px-6 py-16 text-center">
          <Undo2 className="size-10 text-stone-300" />
          <div>
            <p className="text-muted">{t("Bạn chưa gửi yêu cầu trả hàng nào.")}</p>
            <p className="mt-1 text-sm text-muted">{t("Để trả hàng, hãy mở một đơn hàng đã giao và chọn “Trả hàng”.")}</p>
          </div>
          <Link href="/account/orders" className="btn-outline">
            {t("Đơn hàng của tôi")}
          </Link>
        </div>
      ) : (
        <ul className="space-y-4">
          {requests.map((r) => (
            <li key={r.customNumber} className="card p-5">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <p className="font-medium">{t("Yêu cầu trả hàng #{0}", r.customNumber)}</p>
                  <p className="mt-1 text-sm text-muted">
                    {formatDate(r.createdOn, culture, store.timeZone)} ·{" "}
                    <Link href={`/account/orders/${r.orderId}`} className="hover:text-ink hover:underline">
                      {t("Đơn hàng #{0}", r.orderId)}
                    </Link>
                  </p>
                </div>
                <ReturnStatus status={r.status} t={t} />
              </div>
              <div className="mt-4 flex items-center gap-4">
                <div className="relative flex size-14 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-stone-100">
                  {r.imageUrl ? <Image src={r.imageUrl} alt="" fill sizes="56px" className="object-cover" /> : <ImageOff className="size-5 text-stone-300" />}
                </div>
                <div className="text-sm">
                  <p className="font-medium">{r.productName}</p>
                  {r.options.length > 0 && <p className="text-muted">{r.options.map((o) => `${o.name}: ${o.value}`).join(" · ")}</p>}
                  <p className="text-muted">{t("Số lượng: {0}", r.quantity)}</p>
                </div>
              </div>
              {(r.reasonForReturn || r.requestedAction || r.customerComments) && (
                <dl className="mt-4 grid gap-1 border-t border-line pt-4 text-sm sm:grid-cols-[11rem_minmax(0,1fr)]">
                  {r.reasonForReturn && (
                    <>
                      <dt className="text-muted">{t("Lý do trả hàng")}</dt>
                      <dd>{r.reasonForReturn}</dd>
                    </>
                  )}
                  {r.requestedAction && (
                    <>
                      <dt className="text-muted">{t("Hướng xử lý mong muốn")}</dt>
                      <dd>{r.requestedAction}</dd>
                    </>
                  )}
                  {r.customerComments && (
                    <>
                      <dt className="text-muted">{t("Ghi chú của bạn")}</dt>
                      <dd className="whitespace-pre-line">{r.customerComments}</dd>
                    </>
                  )}
                </dl>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
