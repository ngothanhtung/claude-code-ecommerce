import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { ChevronLeft, ChevronRight, Gift } from "lucide-react";
import { getStoreInfo, storeFind } from "@/lib/api";
import { formatDate } from "@/lib/format";
import { getT } from "@/lib/server-i18n";
import type { RewardPoints, RewardPointsEntry } from "@/lib/types";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Điểm thưởng"), robots: { index: false } };
}

export default async function RewardPointsPage({ searchParams }: PageProps<"/account/reward-points">) {
  const { page: pageParam } = await searchParams;
  const page = Math.max(1, Number(typeof pageParam === "string" ? pageParam : 1) || 1);
  const [{ t, culture }, store, points] = await Promise.all([getT(), getStoreInfo(), storeFind<RewardPoints>(`/me/reward-points?page=${page}`)]);
  // 404: the store has no reward points program.
  if (!points) notFound();

  const n = (value: number) => value.toLocaleString(culture);
  const date = (iso: string, withTime = false) => formatDate(iso, culture, store.timeZone, withTime);
  const pages = Math.max(1, Math.ceil(points.total / points.pageSize));
  const typeLabel: Record<RewardPointsEntry["type"], string> = {
    Registration: t("Thưởng đăng ký tài khoản"),
    Purchase: t("Tích điểm từ đơn hàng"),
    Redeemed: t("Dùng cho đơn hàng"),
    Admin: t("Cửa hàng điều chỉnh"),
    PurchaseReversed: t("Thu hồi (đơn hàng bị huỷ)"),
    RedeemedReturned: t("Hoàn lại (đơn hàng bị huỷ)"),
    Expired: t("Hết hạn"),
  };
  const stateText = (entry: RewardPointsEntry) => {
    switch (entry.state) {
      case "pending":
        return t("Dùng được từ {0}", date(entry.activatedOn));
      case "active":
        return entry.endOn ? t("Còn {0}, hết hạn {1}", n(entry.remainingPoints ?? 0), date(entry.endOn)) : t("Còn {0}", n(entry.remainingPoints ?? 0));
      case "used":
        return t("Đã dùng hết");
      case "expired":
        return t("Hết hạn");
      default:
        return null;
    }
  };

  return (
    <section>
      <h2 className="mb-6 font-sans text-lg font-semibold">{t("Điểm thưởng")}</h2>
      <div className="grid gap-4 sm:grid-cols-3">
        <div className="card p-5">
          <p className="text-sm text-muted">{t("Điểm có thể dùng")}</p>
          <p className="mt-1 text-3xl font-semibold">{n(points.balance)}</p>
          <p className="mt-1 text-sm text-muted">{t("Trị giá {0}", points.balanceAmountText)}</p>
        </div>
        <div className="card p-5">
          <p className="text-sm text-muted">{t("Đang chờ kích hoạt")}</p>
          <p className="mt-1 text-3xl font-semibold">{n(points.pending)}</p>
        </div>
        <div className="card p-5">
          <p className="text-sm text-muted">{t("Sắp hết hạn")}</p>
          <p className="mt-1 text-3xl font-semibold">{n(points.expiringPoints)}</p>
          {points.nextExpiry && <p className="mt-1 text-sm text-muted">{t("Vào ngày {0}", date(points.nextExpiry))}</p>}
        </div>
      </div>
      <p className="mt-4 text-sm text-muted">
        {t("1 điểm = {0}. Dùng điểm ở bước thanh toán khi đặt hàng.", points.exchangeRateText)}{" "}
        {points.minimumPointsToUse > 0 && t("Cần tối thiểu {0} điểm mới dùng được.", n(points.minimumPointsToUse))}
      </p>

      {points.total === 0 ? (
        <div className="card mt-6 flex flex-col items-center gap-4 px-6 py-16 text-center">
          <Gift className="size-10 text-stone-300" />
          <p className="text-muted">{t("Bạn chưa có điểm thưởng. Đơn hàng của bạn sẽ được tích điểm thưởng.")}</p>
        </div>
      ) : (
        <div className="card mt-6 overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b border-line text-left text-muted">
              <tr>
                <th className="px-5 py-3 font-medium">{t("Thời gian")}</th>
                <th className="px-5 py-3 font-medium">{t("Nội dung")}</th>
                <th className="px-5 py-3 text-right font-medium">{t("Điểm")}</th>
                <th className="px-5 py-3 font-medium">{t("Trạng thái")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {points.items.map((entry) => (
                <tr key={entry.id} className="align-top">
                  <td className="whitespace-nowrap px-5 py-3 text-muted">{date(entry.createdOn, true)}</td>
                  <td className="px-5 py-3">
                    {typeLabel[entry.type] ?? entry.type}
                    {entry.orderId && (
                      <>
                        {" · "}
                        <Link href={`/account/orders/${entry.orderId}`} className="hover:underline">
                          {t("Đơn hàng #{0}", entry.orderId)}
                        </Link>
                      </>
                    )}
                    {entry.message && <span className="mt-0.5 block text-muted">{entry.message}</span>}
                  </td>
                  <td className={`whitespace-nowrap px-5 py-3 text-right font-medium ${entry.points < 0 ? "text-danger" : "text-emerald-700"}`}>
                    {entry.points > 0 ? "+" : "−"}
                    {n(Math.abs(entry.points))}
                  </td>
                  <td className="px-5 py-3 text-muted">{stateText(entry)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          {pages > 1 && (
            <nav className="flex items-center justify-end gap-2 border-t border-line px-5 py-3 text-sm" aria-label={t("Trang")}>
              <span className="text-muted">{t("Trang {0}/{1}", points.page, pages)}</span>
              {points.page > 1 ? (
                <Link className="btn-outline px-2 py-1" href={`/account/reward-points?page=${points.page - 1}`} aria-label={t("Trang trước")}>
                  <ChevronLeft className="size-4" />
                </Link>
              ) : null}
              {points.page < pages ? (
                <Link className="btn-outline px-2 py-1" href={`/account/reward-points?page=${points.page + 1}`} aria-label={t("Trang sau")}>
                  <ChevronRight className="size-4" />
                </Link>
              ) : null}
            </nav>
          )}
        </div>
      )}
    </section>
  );
}
