"use client";

import Link from "next/link";
import { useState, useTransition } from "react";
import { resetPassword } from "@/app/actions/auth";
import { SubmitButton, TextField, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";

export function ResetPasswordForm({ email, code }: { email: string; code: string }) {
  const t = useT();
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [pending, start] = useTransition();

  if (!email || !code) {
    return (
      <>
        <h1 className="text-3xl font-semibold">{t("Đặt lại mật khẩu")}</h1>
        <p className="alert-error mt-8">{t("Liên kết đặt lại mật khẩu không hợp lệ.")}</p>
      </>
    );
  }

  return (
    <>
      <h1 className="text-3xl font-semibold">{t("Đặt lại mật khẩu")}</h1>
      {done ? (
        <>
          <p className="alert-success mt-8">{t("Mật khẩu đã được đặt lại.")}</p>
          <Link href="/login" className="btn-primary mt-6 w-full">
            {t("Đăng nhập")}
          </Link>
        </>
      ) : (
        <form
          className="mt-8 space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            const v = formValues(e.currentTarget);
            if (v.newPassword !== v.confirmPassword) {
              setError(t("Mật khẩu nhập lại không khớp."));
              return;
            }
            start(async () => {
              const result = await resetPassword({ email, code, newPassword: v.newPassword });
              if (result.ok) setDone(true);
              else setError(result.error);
            });
          }}
        >
          <p className="text-sm text-muted">{email}</p>
          {error && <p className="alert-error">{error}</p>}
          <TextField label={t("Mật khẩu mới")} name="newPassword" type="password" required minLength={6} autoComplete="new-password" />
          <TextField label={t("Nhập lại mật khẩu")} name="confirmPassword" type="password" required minLength={6} autoComplete="new-password" />
          <SubmitButton pending={pending} className="w-full">
            {t("Đặt lại mật khẩu")}
          </SubmitButton>
        </form>
      )}
    </>
  );
}
