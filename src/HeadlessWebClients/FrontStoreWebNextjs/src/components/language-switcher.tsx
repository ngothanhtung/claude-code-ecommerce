"use client";

import { Globe } from "lucide-react";
import { useTransition } from "react";
import { setCulture } from "@/app/actions/account";
import { useT } from "./i18n-provider";

export function LanguageSwitcher({ cultures, current }: { cultures: { id: string; name: string }[]; current: string }) {
  const t = useT();
  const [pending, start] = useTransition();

  return (
    <label className="relative hidden items-center sm:flex">
      <span className="sr-only">{t("Ngôn ngữ")}</span>
      <Globe className="pointer-events-none absolute left-3 size-4 text-muted" />
      <select
        value={current}
        disabled={pending}
        onChange={(e) => start(() => setCulture(e.target.value))}
        className="cursor-pointer appearance-none rounded-full bg-transparent py-2 pl-9 pr-3 text-sm font-medium hover:bg-stone-100 focus:outline-none"
      >
        {cultures.map((c) => (
          <option key={c.id} value={c.id}>
            {c.name}
          </option>
        ))}
      </select>
    </label>
  );
}
