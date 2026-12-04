import type { Metadata } from "next";
import { Be_Vietnam_Pro, Fraunces } from "next/font/google";
import { I18nProvider } from "@/components/i18n-provider";
import { SiteFooter } from "@/components/site-footer";
import { WidgetSlot } from "@/components/widgets/widget-zone";
import { ZONE } from "@/lib/widgets";
import { SiteHeader } from "@/components/site-header";
import { getStoreInfo } from "@/lib/api";
import { getT } from "@/lib/server-i18n";
import { SITE_NAME } from "@/lib/site-name";
import "./globals.css";

const sans = Be_Vietnam_Pro({
  variable: "--font-be-vietnam",
  subsets: ["latin", "vietnamese"],
  weight: ["400", "500", "600", "700"],
});

const display = Fraunces({
  variable: "--font-fraunces",
  subsets: ["latin", "vietnamese"],
});

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return {
    title: { default: SITE_NAME, template: `%s | ${SITE_NAME}` },
    description: t("Cửa hàng trực tuyến"),
  };
}

export default async function RootLayout({ children }: LayoutProps<"/">) {
  const [{ lang, culture }, store] = await Promise.all([getT(), getStoreInfo()]);
  return (
    <html lang={culture} className={`${sans.variable} ${display.variable}`}>
      <body className="flex min-h-screen flex-col">
        <I18nProvider lang={lang} culture={culture} timeZone={store.timeZone}>
          <SiteHeader />
          <main className="flex-1">{children}</main>
          <WidgetSlot zone={ZONE.footerTop} />
          <SiteFooter />
        </I18nProvider>
      </body>
    </html>
  );
}
