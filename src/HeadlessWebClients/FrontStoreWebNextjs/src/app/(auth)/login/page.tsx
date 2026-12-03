import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { isSignedIn, safeReturnUrl } from "@/lib/auth";
import { getT } from "@/lib/server-i18n";
import { LoginForm } from "./login-form";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Đăng nhập"), robots: { index: false } };
}

export default async function LoginPage({ searchParams }: PageProps<"/login">) {
  const params = await searchParams;
  const returnUrl = safeReturnUrl(typeof params.returnUrl === "string" ? params.returnUrl : null);
  if (await isSignedIn()) redirect(returnUrl);
  return <LoginForm returnUrl={returnUrl} />;
}
