import { NextResponse, type NextRequest } from "next/server";
import { AFFILIATE_MAX_AGE, COOKIE, STORE_API_BASE, cookieOptions, tokenCookies } from "@/lib/session-cookies";
import type { TokenResponse } from "@/lib/types";

/** Renew the access token this long before it expires. */
const REFRESH_MARGIN_MS = 60_000;

export async function proxy(request: NextRequest) {
  const response = await refreshSession(request);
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

type AffiliateLink = { affiliateId?: number; affiliate?: string };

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

function parseAffiliate(value: string | undefined): AffiliateLink | null {
  if (value?.startsWith("id:") && /^\d+$/.test(value.slice(3))) return { affiliateId: Number(value.slice(3)) };
  if (value?.startsWith("name:") && value.length > 5) return { affiliate: value.slice(5) };
  return null;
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

  const keep = () => {
    if (fromUrl) response.cookies.set(COOKIE.affiliate, formatAffiliate(fromUrl), cookieOptions(AFFILIATE_MAX_AGE));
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
