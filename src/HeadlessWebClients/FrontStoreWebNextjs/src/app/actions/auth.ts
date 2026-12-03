"use server";

import { redirect } from "next/navigation";
import { refresh } from "next/cache";
import { action, storeApi } from "@/lib/api";
import { clearSession, safeReturnUrl, saveSession } from "@/lib/auth";
import type { ActionResult, TokenResponse } from "@/lib/types";

export async function login(input: { email: string; password: string; returnUrl?: string }): Promise<ActionResult> {
  const result = await action(() =>
    storeApi<TokenResponse>("/auth/login", { method: "POST", body: { email: input.email, password: input.password }, guestToken: true }),
  );
  if (!result.ok) return result;
  await saveSession(result.data);
  redirect(safeReturnUrl(input.returnUrl));
}

export async function register(input: {
  email: string;
  password: string;
  fullName: string;
  phoneNumber?: string;
  returnUrl?: string;
}): Promise<ActionResult> {
  const { returnUrl, ...body } = input;
  const result = await action(() => storeApi<TokenResponse>("/auth/register", { method: "POST", body, guestToken: true }));
  if (!result.ok) return result;
  await saveSession(result.data);
  redirect(safeReturnUrl(returnUrl));
}

export async function forgotPassword(email: string): Promise<ActionResult> {
  return action(() => storeApi<void>("/auth/forgot-password", { method: "POST", body: { email } }));
}

export async function resetPassword(input: { email: string; code: string; newPassword: string }): Promise<ActionResult> {
  return action(() => storeApi<void>("/auth/reset-password", { method: "POST", body: input }));
}

export async function logout() {
  await clearSession();
  refresh();
  redirect("/");
}
