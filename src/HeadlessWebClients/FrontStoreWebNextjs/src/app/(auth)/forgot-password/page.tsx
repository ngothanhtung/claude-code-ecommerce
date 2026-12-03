"use client";

import Link from "next/link";
import { useState, useTransition } from "react";
import { forgotPassword } from "@/app/actions/auth";
import { SubmitButton, TextField, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";

export default function ForgotPasswordPage() {
  const t = useT();
  const [sent, setSent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [pending, start] = useTransition();

  return (
    <>
      <h1 className="text-3xl font-semibold">{t("Quên mật khẩu")}</h1>
      {sent ? (
        <p className="alert-success mt-8">{t("Nếu email tồn tại, chúng tôi đã gửi hướng dẫn đặt lại mật khẩu. Vui lòng kiểm tra hộp thư.")}</p>
      ) : (
        <form
          className="mt-8 space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            const { email } = formValues(e.currentTarget);
            start(async () => {
              const result = await forgotPassword(email);
              if (result.ok) setSent(true);
              else setError(result.error);
            });
          }}
        >
          <p className="text-sm text-muted">{t("Nhập email của bạn, chúng tôi sẽ gửi liên kết đặt lại mật khẩu.")}</p>
          {error && <p className="alert-error">{error}</p>}
          <TextField label={t("Email")} name="email" type="email" required autoComplete="email" />
          <SubmitButton pending={pending} className="w-full">
            {t("Gửi liên kết")}
          </SubmitButton>
        </form>
      )}
      <p className="mt-8 text-center text-sm">
        <Link href="/login" className="text-brand hover:underline">
          {t("Quay lại đăng nhập")}
        </Link>
      </p>
    </>
  );
}
