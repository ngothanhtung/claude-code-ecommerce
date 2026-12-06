import { NextResponse, type NextRequest } from "next/server";
import { AFFILIATE_MAX_AGE, COOKIE, STORE_API_BASE, cookieOptions, tokenCookies } from "@/lib/session-cookies";
import type { TokenResponse } from "@/lib/types";

/** Renew the access token this long before it expires. */
const REFRESH_MARGIN_MS = 60_000;

export async function proxy(request: NextRequest) {
  const response = await refreshSession(request);
  await countAffiliateVisit(request, response);
  return trackAffiliate(request, response);
}

/**
 * Keeps the customer signed in: when the access token is missing or about to expire and a refresh token is
 * there, gets a new pair from auth/refresh before the page renders, writing it both to the request (so Server
 * Components see it now) and to the response (so the browser keeps it).
 */
async function refreshSession(request: NextRequest) {
  const refreshToken = request.cookies.get(COOKIE.refresh)?.value;
  if (!refreshToken) {
    return NextResponse.next();
  }

  const expires = Number(request.cookies.get(COOKIE.expires)?.value ?? 0);
  const hasAccess = Boolean(request.cookies.get(COOKIE.access)?.value);
  if (hasAccess && expires - Date.now() > REFRESH_MARGIN_MS) {
    return NextResponse.next();
  }

  let tokens: TokenResponse | null = null;
  try {
    const res = await fetch(`${STORE_API_BASE}/auth/refresh`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ refreshToken }),
      cache: "no-store",
    });
    if (res.ok) {
      tokens = (await res.json()) as TokenResponse;
    } else if (res.status !== 401) {
      // API trouble: keep the cookies and try again on the next request.
      return NextResponse.next();
    }
  } catch {
    return NextResponse.next();
  }

  if (!tokens) {
    // The refresh token was refused (expired, password changed): sign out.
    for (const name of [COOKIE.access, COOKIE.refresh, COOKIE.expires]) request.cookies.delete(name);
    const response = NextResponse.next({ request: { headers: request.headers } });
    for (const name of [COOKIE.access, COOKIE.refresh, COOKIE.expires]) response.cookies.delete(name);
    return response;
  }

  const cookies = tokenCookies(tokens);
  for (const c of cookies) request.cookies.set(c.name, c.value);
  const response = NextResponse.next({ request: { headers: request.headers } });
  for (const c of cookies) response.cookies.set(c.name, c.value, cookieOptions(c.maxAge));
  return response;
}

type AffiliateLink = { affiliateId?: number; affiliate?: string; followedOn?: string };

/** ?affiliateid=12 or ?affiliate=name (parameter names in any case), as the storefront reads them. */
function readAffiliateLink(params: URLSearchParams): AffiliateLink | null {
  for (const [key, value] of params) {
    const name = key.toLowerCase();
    if (name === "affiliateid" && /^\d+$/.test(value) && Number(value) > 0) return { affiliateId: Number(value) };
    if (name === "affiliate" && value.trim()) return { affiliate: value.trim().slice(0, 200) };
  }
  return null;
}

const formatAffiliate = (link: AffiliateLink) => (link.affiliateId ? `id:${link.affiliateId}` : `name:${link.affiliate}`);

/** "id:12@1733450000000": the link and when it was followed (older cookies have no time). */
function parseAffiliate(value: string | undefined): AffiliateLink | null {
  if (!value) return null;
  const at = value.lastIndexOf("@");
  const time = at > 0 ? Number(value.slice(at + 1)) : NaN;
  const raw = at > 0 && Number.isFinite(time) ? value.slice(0, at) : value;
  const followedOn = Number.isFinite(time) ? new Date(time).toISOString() : undefined;
  if (raw.startsWith("id:") && /^\d+$/.test(raw.slice(3))) return { affiliateId: Number(raw.slice(3)), followedOn };
  if (raw.startsWith("name:") && raw.length > 5) return { affiliate: raw.slice(5), followedOn };
  return null;
}

/** A page view (not a prefetch, a Server Action or a data request), where an affiliate link counts as a visit. */
const isPageView = (request: NextRequest) =>
  request.method === "GET" && !request.headers.has("next-router-prefetch") && request.headers.get("purpose") !== "prefetch" && !request.headers.has("rsc");

/**
 * Counts a visit through an affiliate link (POST affiliates/clicks, once a day per visitor and affiliate) with the
 * referring site or utm_source, for the affiliate's traffic sources. Needs no shopper.
 */
async function countAffiliateVisit(request: NextRequest, response: NextResponse) {
  const link = isPageView(request) ? readAffiliateLink(request.nextUrl.searchParams) : null;
  if (!link) return;
  const today = new Date().toISOString().slice(0, 10).replaceAll("-", "");
  const mark = `${formatAffiliate(link)}@${today}`;
  if (request.cookies.get(COOKIE.affiliateClick)?.value === mark) return;

  // A link followed inside this site is not a traffic source.
  let referrer = request.headers.get("referer") ?? "";
  try {
    if (referrer && new URL(referrer).host === request.nextUrl.host) referrer = "";
  } catch {
    referrer = "";
  }
  const utmSource = [...request.nextUrl.searchParams].find(([key]) => key.toLowerCase() === "utm_source")?.[1];
  try {
    const res = await fetch(`${STORE_API_BASE}/affiliates/clicks`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ ...link, referrer, utmSource }),
      cache: "no-store",
    });
    if (res.ok || res.status === 422) response.cookies.set(COOKIE.affiliateClick, mark, cookieOptions(24 * 60 * 60));
  } catch {
    // Not counted; the page still renders.
  }
}

/**
 * Affiliate links (nopCommerce-style): a page opened with ?affiliateid= / ?affiliate= makes the affiliate the
 * shopper's referrer through POST affiliates/track. Without a shopper yet (no session, no guest), the link waits in
 * a cookie and is sent on the first request that has one, so no guest is created just for following a link.
 */
async function trackAffiliate(request: NextRequest, response: NextResponse) {
  const fromUrl = request.method === "GET" ? readAffiliateLink(request.nextUrl.searchParams) : null;
  const stored = request.cookies.get(COOKIE.affiliate)?.value;
  const link = fromUrl ?? parseAffiliate(stored);
  if (!link) {
    if (stored) response.cookies.delete(COOKIE.affiliate);
    return response;
  }

  if (fromUrl) link.followedOn = new Date().toISOString();
  const keep = () => {
    if (fromUrl) response.cookies.set(COOKIE.affiliate, `${formatAffiliate(fromUrl)}@${Date.now()}`, cookieOptions(AFFILIATE_MAX_AGE));
    return response;
  };
  // refreshSession wrote a renewed access token into the request cookies.
  const access = request.cookies.get(COOKIE.access)?.value;
  const guest = request.cookies.get(COOKIE.guest)?.value;
  if (!access && !guest) return keep();

  try {
    const headers: Record<string, string> = { "Content-Type": "application/json", Accept: "application/json" };
    if (access) headers.Authorization = `Bearer ${access}`;
    else if (guest) headers["X-Guest-Token"] = guest;
    const res = await fetch(`${STORE_API_BASE}/affiliates/track`, { method: "POST", headers, body: JSON.stringify(link), cache: "no-store" });
    // Done, or an unknown / inactive affiliate: nothing left to send. Other failures retry on a later request.
    const done = res.ok || (res.status === 422 && ((await res.json().catch(() => null)) as { code?: string } | null)?.code === "affiliate-not-found");
    if (!done) return keep();
    if (stored) response.cookies.delete(COOKIE.affiliate);
    return response;
  } catch {
    return keep();
  }
}

export const config = {
  // Pages and Server Actions; not static files or image optimization.
  matcher: ["/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp|ico)$).*)"],
};
