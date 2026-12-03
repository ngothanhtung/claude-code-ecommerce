import "server-only";

import { cookies } from "next/headers";
import { COOKIE, GUEST_MAX_AGE, STORE_API_BASE, cookieOptions } from "./session-cookies";
import { langOf, translator } from "./i18n";
import type { ActionResult, Problem, StoreInfo } from "./types";

/** A non-2xx answer of FrontStoreApi (ProblemDetails; business rules carry a stable `code`). */
export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly problem: Problem,
  ) {
    super(problem.title || problem.detail || `HTTP ${status}`);
  }

  get code() {
    return this.problem.code;
  }
}

type Query = Record<string, string | number | boolean | null | undefined>;

export function withQuery(path: string, query: Query = {}) {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== null && value !== undefined && value !== "") {
      params.set(key, String(value));
    }
  }
  const qs = params.toString();
  return qs ? `${path}${path.includes("?") ? "&" : "?"}${qs}` : path;
}

async function read<T>(res: Response): Promise<T> {
  const text = await res.text();
  const data = text ? JSON.parse(text) : undefined;
  if (!res.ok) {
    throw new ApiError(res.status, (data as Problem) ?? { status: res.status, title: res.statusText });
  }
  return data as T;
}

/** Store settings (languages, currency, time zone); cached for 5 minutes. */
export async function getStoreInfo(): Promise<StoreInfo> {
  const res = await fetch(`${STORE_API_BASE}/store`, { next: { revalidate: 300 } });
  return read<StoreInfo>(res);
}

/** The shopper's language: the culture cookie when it is one of the store's languages, else the store default. */
export async function getCulture(): Promise<string> {
  const [jar, store] = await Promise.all([cookies(), getStoreInfo()]);
  const chosen = jar.get(COOKIE.culture)?.value;
  return chosen && store.cultures.some((c) => c.id === chosen) ? chosen : store.defaultCulture;
}

/**
 * Public catalog/CMS data: no credentials, cached by URL for `revalidate` seconds. The language goes in the
 * query (?culture=) so each language has its own cache entry.
 */
export async function publicGet<T>(path: string, query: Query = {}, revalidate = 60): Promise<T> {
  const culture = await getCulture();
  const res = await fetch(STORE_API_BASE + withQuery(path, { ...query, culture }), {
    headers: { Accept: "application/json" },
    next: { revalidate },
  });
  return read<T>(res);
}

/** Like {@link publicGet} but resolves to null on 404. */
export async function publicFind<T>(path: string, query: Query = {}, revalidate = 60): Promise<T | null> {
  try {
    return await publicGet<T>(path, query, revalidate);
  } catch (e) {
    if (e instanceof ApiError && e.status === 404) return null;
    throw e;
  }
}

type CallOptions = { method?: string; body?: unknown; guestToken?: boolean };

/**
 * Shopper data and actions: sends the customer's bearer token (or the guest token), never cached. When the
 * API creates a guest it returns X-Guest-Token, which is kept in a cookie (only possible in Server Actions and
 * Route Handlers, where every write happens).
 */
export async function storeApi<T>(path: string, { method = "GET", body, guestToken }: CallOptions = {}): Promise<T> {
  const jar = await cookies();
  const headers = new Headers({ Accept: "application/json", "Accept-Language": await getCulture() });
  const access = jar.get(COOKIE.access)?.value;
  const guest = jar.get(COOKIE.guest)?.value;
  if (access) headers.set("Authorization", `Bearer ${access}`);
  // Signing in sends the guest token too, so the API moves the guest's cart to the account.
  if (guest && (!access || guestToken)) headers.set("X-Guest-Token", guest);
  if (body !== undefined) headers.set("Content-Type", "application/json");

  const res = await fetch(STORE_API_BASE + path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    cache: "no-store",
  });

  const issued = res.headers.get("X-Guest-Token");
  if (issued && issued !== guest && !access) {
    try {
      jar.set(COOKIE.guest, issued, cookieOptions(GUEST_MAX_AGE));
    } catch {
      // Server Components cannot set cookies; reads never create guests anyway.
    }
  }
  return read<T>(res);
}

/** Like {@link storeApi} for reads, resolving to null on 404. */
export async function storeFind<T>(path: string): Promise<T | null> {
  try {
    return await storeApi<T>(path);
  } catch (e) {
    if (e instanceof ApiError && e.status === 404) return null;
    throw e;
  }
}

/** Runs a Server Action body and turns API failures into a message the form can show. */
export async function action<T>(fn: () => Promise<T>): Promise<ActionResult<T>> {
  try {
    return { ok: true, data: await fn() };
  } catch (e) {
    if (e instanceof ApiError) {
      const fields = e.problem.errors;
      const first = fields ? Object.values(fields).flat()[0] : undefined;
      const t = translator(langOf(await getCulture()));
      const error = e.status === 401 && !e.problem.title ? t("Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.") : first ?? e.message;
      return { ok: false, error, code: e.code ?? (e.status === 401 ? "unauthorized" : undefined), fields };
    }
    // redirect()/notFound() inside the action must keep propagating.
    throw e;
  }
}
