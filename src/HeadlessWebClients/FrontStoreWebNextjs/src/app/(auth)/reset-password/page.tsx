import { ResetPasswordForm } from "./reset-password-form";

/** Link of the password reset email (set FrontStoreApi:PasswordResetUrl to {SITE_URL}/reset-password). */
export default async function ResetPasswordPage({ searchParams }: PageProps<"/reset-password">) {
  const params = await searchParams;
  const one = (v: string | string[] | undefined) => (Array.isArray(v) ? v[0] : v) ?? "";
  return <ResetPasswordForm email={one(params.email)} code={one(params.code)} />;
}
