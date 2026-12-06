// Cookie names and options shared by the proxy (token refresh) and the server code. The browser never sees the
// tokens: they live in httpOnly cookies and only the Next.js server calls FrontStoreApi with them.

export const COOKIE = {
  /** Bearer access token of the signed-in customer. */
  access: "vibe_at",
  /** Refresh token (POST auth/refresh). */
  refresh: "vibe_rt",
  /** Access token expiry, epoch milliseconds. */
  expires: "vibe_exp",
  /** X-Guest-Token of an anonymous shopper (cart before sign-in). */
  guest: "vibe_guest",
  /** Content and UI language (one of the store's cultures, e.g. vi-VN). */
  culture: "vibe_culture",
  /** Affiliate link not sent to the API yet ("id:12" or "name:blog-me-bim", then "@" + when it was followed in Unix ms), waiting for a shopper (src/proxy.ts). */
  affiliate: "vibe_aff",
  /** Affiliate link visit already counted today ("id:12@20261206"), so a visitor counts once a day (src/proxy.ts). */
  affiliateClick: "vibe_aff_click",
} as const;

/** Identity's bearer refresh tokens live 14 days. */
export const REFRESH_MAX_AGE = 14 * 24 * 60 * 60;
export const GUEST_MAX_AGE = 30 * 24 * 60 * 60;
export const CULTURE_MAX_AGE = 365 * 24 * 60 * 60;
export const AFFILIATE_MAX_AGE = 30 * 24 * 60 * 60;

export function cookieOptions(maxAge: number, httpOnly = true) {
  return {
    httpOnly,
    sameSite: "lax" as const,
    secure: process.env.NODE_ENV === "production",
    path: "/",
    maxAge,
  };
}

export const STORE_API_URL = (process.env.STORE_API_URL ?? "https://localhost:7300").replace(/\/+$/, "");
export const STORE_API_BASE = `${STORE_API_URL}/store/v1`;

export type TokenCookies = { name: string; value: string; maxAge: number }[];

/** The cookies to write for a token response of auth/login, auth/register, auth/refresh or me/password. */
export function tokenCookies(tokens: { accessToken: string; refreshToken: string; expiresIn: number }): TokenCookies {
  return [
    { name: COOKIE.access, value: tokens.accessToken, maxAge: tokens.expiresIn },
    { name: COOKIE.expires, value: String(Date.now() + tokens.expiresIn * 1000), maxAge: tokens.expiresIn },
    { name: COOKIE.refresh, value: tokens.refreshToken, maxAge: REFRESH_MAX_AGE },
  ];
}
