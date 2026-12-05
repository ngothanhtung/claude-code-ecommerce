import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { ArrowLeft } from "lucide-react";
import { ApiError, getStoreInfo, storeApi } from "@/lib/api";
import { formatDate } from "@/lib/format";
import { getT } from "@/lib/server-i18n";
import type { ReturnForm } from "@/lib/types";
import { ReturnRequestForm } from "./return-form";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Trả hàng"), robots: { index: false } };
}

/** The return form of a shipped/completed order; the API says why when the order cannot be returned (422). */
export default async function ReturnPage({ params }: PageProps<"/account/orders/[id]/return">) {
  const { id } = await params;
  if (!/^\d+$/.test(id)) notFound();
  const [{ t, culture }, store] = await Promise.all([getT(), getStoreInfo()]);
  let form: ReturnForm | null = null;
  let refusal: string | null = null;
  try {
    form = await storeApi<ReturnForm>(`/orders/${id}/return`);
  } catch (e) {
    if (e instanceof ApiError && e.status === 404) notFound();
    if (e instanceof ApiError && e.status === 422) refusal = e.message;
    else throw e;
  }

  return (
    <section className="space-y-6">
      <Link href={`/account/orders/${id}`} className="inline-flex items-center gap-1.5 text-sm text-muted hover:text-ink">
        <ArrowLeft className="size-4" /> {t("Đơn hàng #{0}", id)}
      </Link>
      <div>
        <h2 className="text-3xl font-semibold">{t("Trả hàng")}</h2>
        {form && (
          <p className="mt-2 text-sm text-muted">
            {t("Chọn sản phẩm và số lượng bạn muốn trả trong đơn hàng #{0} ({1}).", form.orderId, formatDate(form.orderedOn, culture, store.timeZone))}
          </p>
        )}
      </div>
      {refusal && <p className="alert-error">{refusal}</p>}
      {form && <ReturnRequestForm form={form} />}
    </section>
  );
}
