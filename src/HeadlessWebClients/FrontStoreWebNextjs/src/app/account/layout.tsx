import { redirect } from "next/navigation";
import { getProfile, requireSignIn } from "@/lib/auth";
import { getT } from "@/lib/server-i18n";
import { AccountNav } from "./account-nav";

export default async function AccountLayout({ children }: LayoutProps<"/account">) {
  await requireSignIn("/account");
  const [{ t }, profile] = await Promise.all([getT(), getProfile()]);
  // The token was refused: sign in again.
  if (!profile) redirect("/login?returnUrl=/account");

  return (
    <div className="container-page py-10">
      <p className="text-sm text-muted">{t("Xin chào,")}</p>
      <h1 className="text-4xl font-semibold">{profile.fullName || profile.email}</h1>
      <div className="mt-10 grid gap-10 lg:grid-cols-[14rem_1fr]">
        <AccountNav />
        <div className="min-w-0">{children}</div>
      </div>
    </div>
  );
}
