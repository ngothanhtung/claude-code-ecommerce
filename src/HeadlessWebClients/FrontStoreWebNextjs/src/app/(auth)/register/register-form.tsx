"use client";

import Link from "next/link";
import { useState, useTransition } from "react";
import { register } from "@/app/actions/auth";
import { SubmitButton, TextField, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";

export function RegisterForm({ returnUrl }: { returnUrl: string }) {
  const t = useT();
  const [error, setError] = useState<string | null>(null);
  const [pending, start] = useTransition();

  return (
    <>
      <h1 className="text-3xl font-semibold">{t("Tạo tài khoản")}</h1>
      <form
        className="mt-8 space-y-5"
        onSubmit={(e) => {
          e.preventDefault();
          const v = formValues(e.currentTarget);
          if (v.password !== v.confirmPassword) {
            setError(t("Mật khẩu nhập lại không khớp."));
            return;
          }
          start(async () => {
            const result = await register({ email: v.email, password: v.password, fullName: v.fullName, phoneNumber: v.phoneNumber || undefined, returnUrl });
            if (result && !result.ok) setError(result.error);
          });
        }}
      >
        {error && <p className="alert-error">{error}</p>}
        <TextField label={t("Họ tên")} name="fullName" required autoComplete="name" />
        <TextField label={t("Email")} name="email" type="email" required autoComplete="email" />
        <TextField label={t("Số điện thoại")} name="phoneNumber" type="tel" autoComplete="tel" />
        <TextField label={t("Mật khẩu")} name="password" type="password" required minLength={6} autoComplete="new-password" />
        <TextField label={t("Nhập lại mật khẩu")} name="confirmPassword" type="password" required minLength={6} autoComplete="new-password" />
        <SubmitButton pending={pending} className="w-full">
          {t("Đăng ký")}
        </SubmitButton>
      </form>
      <p className="mt-8 text-center text-sm text-muted">
        {t("Đã có tài khoản?")}{" "}
        <Link href={`/login?returnUrl=${encodeURIComponent(returnUrl)}`} className="font-medium text-brand hover:underline">
          {t("Đăng nhập")}
        </Link>
      </p>
    </>
  );
}
