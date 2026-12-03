import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { isSignedIn, safeReturnUrl } from "@/lib/auth";
import { getT } from "@/lib/server-i18n";
import { RegisterForm } from "./register-form";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Đăng ký"), robots: { index: false } };
}

export default async function RegisterPage({ searchParams }: PageProps<"/register">) {
  const params = await searchParams;
  const returnUrl = safeReturnUrl(typeof params.returnUrl === "string" ? params.returnUrl : null);
  if (await isSignedIn()) redirect(returnUrl);
  return <RegisterForm returnUrl={returnUrl} />;
}
