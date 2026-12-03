"use client";

import { useState, useTransition } from "react";
import { changePassword } from "@/app/actions/account";
import { SubmitButton, TextField, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";

export default function ChangePasswordPage() {
  const t = useT();
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null);
  const [pending, start] = useTransition();

  return (
    <section className="card p-6 sm:p-8">
      <h2 className="font-sans text-lg font-semibold">{t("Đổi mật khẩu")}</h2>
      <form
        className="mt-6 max-w-lg space-y-5"
        onSubmit={(e) => {
          e.preventDefault();
          const form = e.currentTarget;
          const v = formValues(form);
          if (v.newPassword !== v.confirmPassword) {
            setMessage({ ok: false, text: t("Mật khẩu nhập lại không khớp.") });
            return;
          }
          start(async () => {
            const result = await changePassword({ currentPassword: v.currentPassword, newPassword: v.newPassword });
            setMessage(result.ok ? { ok: true, text: t("Đã đổi mật khẩu.") } : { ok: false, text: result.error });
            if (result.ok) form.reset();
          });
        }}
      >
        {message && <p className={message.ok ? "alert-success" : "alert-error"}>{message.text}</p>}
        <TextField label={t("Mật khẩu hiện tại")} name="currentPassword" type="password" required autoComplete="current-password" />
        <TextField label={t("Mật khẩu mới")} name="newPassword" type="password" required minLength={6} autoComplete="new-password" />
        <TextField label={t("Nhập lại mật khẩu")} name="confirmPassword" type="password" required minLength={6} autoComplete="new-password" />
        <SubmitButton pending={pending}>{t("Đổi mật khẩu")}</SubmitButton>
      </form>
    </section>
  );
}
