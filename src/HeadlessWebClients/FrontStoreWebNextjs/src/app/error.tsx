"use client";

import { useT } from "@/components/i18n-provider";

export default function ErrorPage({ reset }: { error: Error & { digest?: string }; reset: () => void }) {
  const t = useT();
  return (
    <div className="container-page flex max-w-xl flex-col items-center py-24 text-center">
      <h1 className="text-3xl font-semibold">{t("Đã có lỗi xảy ra")}</h1>
      <p className="mt-3 text-muted">{t("Không kết nối được tới máy chủ cửa hàng. Vui lòng thử lại.")}</p>
      <button type="button" className="btn-primary mt-8" onClick={reset}>
        {t("Thử lại")}
      </button>
    </div>
  );
}
