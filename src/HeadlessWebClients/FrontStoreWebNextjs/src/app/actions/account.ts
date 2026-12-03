"use server";

import { refresh } from "next/cache";
import { cookies } from "next/headers";
import { action, storeApi } from "@/lib/api";
import { saveSession } from "@/lib/auth";
import { COOKIE, CULTURE_MAX_AGE, cookieOptions } from "@/lib/session-cookies";
import type { ActionResult, AddressInput, Profile, TokenResponse } from "@/lib/types";

export async function updateProfile(input: { fullName: string; phoneNumber: string }): Promise<ActionResult<Profile>> {
  const result = await action(() => storeApi<Profile>("/me", { method: "PUT", body: input }));
  if (result.ok) refresh();
  return result;
}

/** The security stamp changes, so the API returns a new token pair. */
export async function changePassword(input: { currentPassword: string; newPassword: string }): Promise<ActionResult> {
  const result = await action(() => storeApi<TokenResponse>("/me/password", { method: "POST", body: input }));
  if (!result.ok) return result;
  await saveSession(result.data);
  return { ok: true, data: undefined };
}

export async function saveAddress(id: number | null, input: AddressInput): Promise<ActionResult> {
  const result = await action(async () => {
    if (id) await storeApi<void>(`/me/addresses/${id}`, { method: "PUT", body: input });
    else await storeApi<{ id: number }>("/me/addresses", { method: "POST", body: input });
  });
  if (result.ok) refresh();
  return result;
}

export async function deleteAddress(id: number): Promise<ActionResult> {
  const result = await action(() => storeApi<void>(`/me/addresses/${id}`, { method: "DELETE" }));
  if (result.ok) refresh();
  return result;
}

export async function setDefaultAddress(id: number): Promise<ActionResult> {
  const result = await action(() => storeApi<void>(`/me/addresses/${id}/default`, { method: "POST" }));
  if (result.ok) refresh();
  return result;
}

export async function setCulture(culture: string) {
  (await cookies()).set(COOKIE.culture, culture, cookieOptions(CULTURE_MAX_AGE, false));
  refresh();
}
