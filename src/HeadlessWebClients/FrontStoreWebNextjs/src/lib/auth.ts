import "server-only";

import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { storeApi } from "./api";
import { COOKIE, cookieOptions, tokenCookies } from "./session-cookies";
import type { Profile, TokenResponse } from "./types";

export async function isSignedIn() {
  return Boolean((await cookies()).get(COOKIE.access)?.value);
}

/** Keeps the tokens of a sign-in in httpOnly cookies (Server Actions / Route Handlers only). */
export async function saveSession(tokens: TokenResponse) {
  const jar = await cookies();
  for (const c of tokenCookies(tokens)) {
    jar.set(c.name, c.value, cookieOptions(c.maxAge));
  }
  // The guest's cart now belongs to the account.
  jar.delete(COOKIE.guest);
}

export async function clearSession() {
  const jar = await cookies();
  jar.delete(COOKIE.access);
  jar.delete(COOKIE.refresh);
  jar.delete(COOKIE.expires);
}

/** Only internal paths, so a crafted ?returnUrl= cannot send the shopper to another site. */
export function safeReturnUrl(url: string | null | undefined, fallback = "/") {
  return url && url.startsWith("/") && !url.startsWith("//") && !url.startsWith("/\\") ? url : fallback;
}

/** Sends anonymous visitors to the sign-in page, coming back to `returnUrl` afterwards. */
export async function requireSignIn(returnUrl: string) {
  if (!(await isSignedIn())) {
    redirect(`/login?returnUrl=${encodeURIComponent(returnUrl)}`);
  }
}

/** The signed-in customer, or null (anonymous, or the token was refused). */
export async function getProfile(): Promise<Profile | null> {
  if (!(await isSignedIn())) return null;
  try {
    return await storeApi<Profile>("/me");
  } catch {
    return null;
  }
}
