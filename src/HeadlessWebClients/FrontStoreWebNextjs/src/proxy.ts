import { NextResponse, type NextRequest } from "next/server";
import { COOKIE, STORE_API_BASE, cookieOptions, tokenCookies } from "@/lib/session-cookies";
import type { TokenResponse } from "@/lib/types";

/** Renew the access token this long before it expires. */
const REFRESH_MARGIN_MS = 60_000;

/**
 * Keeps the customer signed in: when the access token is missing or about to expire and a refresh token is
 * there, gets a new pair from auth/refresh before the page renders, writing it both to the request (so Server
 * Components see it now) and to the response (so the browser keeps it).
 */
export async function proxy(request: NextRequest) {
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

export const config = {
  // Pages and Server Actions; not static files or image optimization.
  matcher: ["/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp|ico)$).*)"],
};
