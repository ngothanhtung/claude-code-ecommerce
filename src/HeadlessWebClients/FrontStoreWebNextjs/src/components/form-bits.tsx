"use client";

import { Loader2 } from "lucide-react";

export function SubmitButton({ pending, children, className = "" }: { pending: boolean; children: React.ReactNode; className?: string }) {
  return (
    <button type="submit" className={`btn-primary py-3 ${className}`} disabled={pending}>
      {pending && <Loader2 className="size-4 animate-spin" />}
      {children}
    </button>
  );
}

export function TextField({
  label,
  name,
  type = "text",
  defaultValue,
  required,
  autoComplete,
  minLength,
}: {
  label: string;
  name: string;
  type?: string;
  defaultValue?: string | null;
  required?: boolean;
  autoComplete?: string;
  minLength?: number;
}) {
  return (
    <div>
      <label className="label" htmlFor={name}>
        {label}
      </label>
      <input id={name} name={name} type={type} className="input" defaultValue={defaultValue ?? undefined} required={required} autoComplete={autoComplete} minLength={minLength} />
    </div>
  );
}

/** Form values as strings. */
export function formValues(form: HTMLFormElement) {
  return Object.fromEntries(Array.from(new FormData(form).entries()).map(([k, v]) => [k, String(v)]));
}
