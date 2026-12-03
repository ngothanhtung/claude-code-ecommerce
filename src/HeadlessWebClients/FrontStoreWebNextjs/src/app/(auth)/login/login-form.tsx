"use client";

import Link from "next/link";
import { useState, useTransition } from "react";
import { login } from "@/app/actions/auth";
import { SubmitButton, TextField, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";

export function LoginForm({ returnUrl }: { returnUrl: string }) {
  const t = useT();
  const [error, setError] = useState<string | null>(null);
  const [pending, start] = useTransition();

  return (
    <>
      <h1 className="text-3xl font-semibold">{t("Đăng nhập")}</h1>
      <p className="mt-2 text-sm text-muted">{t("Giỏ hàng hiện tại sẽ được chuyển vào tài khoản của bạn.")}</p>
      <form
        className="mt-8 space-y-5"
        onSubmit={(e) => {
          e.preventDefault();
          const v = formValues(e.currentTarget);
          start(async () => {
            const result = await login({ email: v.email, password: v.password, returnUrl });
            if (result && !result.ok) setError(result.error);
          });
        }}
      >
        {error && <p className="alert-error">{error}</p>}
        <TextField label={t("Email")} name="email" type="email" required autoComplete="email" />
        <TextField label={t("Mật khẩu")} name="password" type="password" required autoComplete="current-password" />
        <div className="text-right">
          <Link href="/forgot-password" className="text-sm text-brand hover:underline">
            {t("Quên mật khẩu?")}
          </Link>
        </div>
        <SubmitButton pending={pending} className="w-full">
          {t("Đăng nhập")}
        </SubmitButton>
      </form>
      <p className="mt-8 text-center text-sm text-muted">
        {t("Chưa có tài khoản?")}{" "}
        <Link href={`/register?returnUrl=${encodeURIComponent(returnUrl)}`} className="font-medium text-brand hover:underline">
          {t("Đăng ký")}
        </Link>
      </p>
    </>
  );
}
