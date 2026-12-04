import type { Metadata } from "next";
import Link from "next/link";
import { CircleCheck } from "lucide-react";
import { requireSignIn } from "@/lib/auth";
import { WidgetSlot } from "@/components/widgets/widget-zone";
import { getT } from "@/lib/server-i18n";
import { ZONE } from "@/lib/widgets";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Đặt hàng thành công"), robots: { index: false } };
}

export default async function OrderCompletePage({ params }: PageProps<"/checkout/complete/[orderId]">) {
  const { orderId } = await params;
  await requireSignIn(`/account/orders/${orderId}`);
  const { t } = await getT();

  return (
    <>
      <div className="container-page flex max-w-xl flex-col items-center py-20 text-center">
        <CircleCheck className="size-16 text-brand" strokeWidth={1.5} />
        <h1 className="mt-6 text-4xl font-semibold">{t("Cảm ơn bạn đã đặt hàng!")}</h1>
        <p className="mt-4 text-muted">{t("Đơn hàng #{0} đã được ghi nhận. Chúng tôi sẽ sớm liên hệ để giao hàng.", orderId)}</p>
        <div className="mt-8 flex flex-wrap justify-center gap-3">
          <Link href={`/account/orders/${orderId}`} className="btn-primary">
            {t("Xem đơn hàng")}
          </Link>
          <Link href="/" className="btn-outline">
            {t("Tiếp tục mua sắm")}
          </Link>
        </div>
      </div>
      <div className="container-page pb-16">
        <WidgetSlot zone={ZONE.checkoutSuccess} inset />
      </div>
    </>
  );
}
