"use client";

import { useState, useTransition } from "react";
import { updateProfile } from "@/app/actions/account";
import { SubmitButton, TextField, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";
import type { Profile } from "@/lib/types";

export function ProfileForm({ profile }: { profile: Profile }) {
  const t = useT();
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null);
  const [pending, start] = useTransition();

  return (
    <form
      className="mt-6 max-w-lg space-y-5"
      onSubmit={(e) => {
        e.preventDefault();
        const v = formValues(e.currentTarget);
        start(async () => {
          const result = await updateProfile({ fullName: v.fullName, phoneNumber: v.phoneNumber });
          setMessage(result.ok ? { ok: true, text: t("Đã lưu thay đổi.") } : { ok: false, text: result.error });
        });
      }}
    >
      {message && <p className={message.ok ? "alert-success" : "alert-error"}>{message.text}</p>}
      <div>
        <label className="label" htmlFor="email">
          {t("Email")}
        </label>
        <input id="email" className="input" value={profile.email} disabled />
      </div>
      <TextField label={t("Họ tên")} name="fullName" defaultValue={profile.fullName} required autoComplete="name" />
      <TextField label={t("Số điện thoại")} name="phoneNumber" type="tel" defaultValue={profile.phoneNumber} autoComplete="tel" />
      <SubmitButton pending={pending}>{t("Lưu thay đổi")}</SubmitButton>
    </form>
  );
}
