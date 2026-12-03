import type { Metadata } from "next";
import { requireSignIn } from "@/lib/auth";
import { getT } from "@/lib/server-i18n";
import { PaymentReturn } from "./payment-return";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Kết quả thanh toán"), robots: { index: false } };
}

/** Return URL of redirect gateways (MoMo, Ngân Lượng): hands the gateway's query values to the API. */
export default async function PaymentReturnPage({ params, searchParams }: PageProps<"/checkout/return/[method]">) {
  const [{ method }, query] = await Promise.all([params, searchParams]);
  const data = Object.fromEntries(Object.entries(query).map(([k, v]) => [k, Array.isArray(v) ? v[0] ?? "" : v ?? ""]));
  const qs = new URLSearchParams(data).toString();
  await requireSignIn(`/checkout/return/${method}${qs ? `?${qs}` : ""}`);

  return (
    <div className="container-page flex max-w-xl flex-col items-center py-20 text-center">
      <PaymentReturn method={decodeURIComponent(method)} data={data} />
    </div>
  );
}
