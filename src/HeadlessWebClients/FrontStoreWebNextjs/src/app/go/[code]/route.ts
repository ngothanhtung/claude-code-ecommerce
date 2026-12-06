import { NextResponse } from "next/server";
import { STORE_API_BASE } from "@/lib/session-cookies";
import { siteOrigin } from "@/lib/site";

/**
 * Affiliate short link /go/{code}: the Store API counts the open and answers the page with the affiliate's link
 * parameters (root-relative); the proxy then records the visit like any affiliate link. Unknown codes go home.
 */
export async function GET(_request: Request, { params }: RouteContext<"/go/[code]">) {
  const { code } = await params;
  let target = "/";
  if (/^[A-Za-z0-9]{1,32}$/.test(code)) {
    try {
      const res = await fetch(`${STORE_API_BASE}/affiliates/short-links/${encodeURIComponent(code)}`, { cache: "no-store" });
      if (res.ok) {
        const { url } = (await res.json()) as { url?: string };
        // Only paths of this site (never another host).
        if (url && url.startsWith("/") && !url.startsWith("//") && !url.includes("\\")) target = url;
      }
    } catch {
      // API down: still land the visitor on the home page.
    }
  }
  // The public origin (SITE_URL / forwarded host), not the address the app listens on behind a proxy.
  return NextResponse.redirect(new URL(target, await siteOrigin()), 302);
}
