"use server";

import { refresh } from "next/cache";
import { action, storeApi } from "@/lib/api";
import type { ActionResult, AffiliateApplicationInput, AffiliateProfileInput } from "@/lib/types";

/** Applies to the affiliate program (again after a refusal). */
export async function applyAffiliate(input: AffiliateApplicationInput): Promise<ActionResult> {
  const result = await action(() => storeApi<void>("/me/affiliate", { method: "POST", body: input }));
  if (result.ok) refresh();
  return result;
}

/** Phone, link name, channels and bank account of the affiliate. */
export async function updateAffiliateProfile(input: AffiliateProfileInput): Promise<ActionResult> {
  const result = await action(() => storeApi<void>("/me/affiliate", { method: "PUT", body: input }));
  if (result.ok) refresh();
  return result;
}

/** Asks for a payout of every approved commission. */
export async function requestAffiliatePayout(): Promise<ActionResult<{ id: number }>> {
  const result = await action(() => storeApi<{ id: number }>("/me/affiliate/payouts", { method: "POST" }));
  if (result.ok) refresh();
  return result;
}

/** Creates a short link /go/{code} to a page of this store (path only: the client checked the origin). */
export async function createAffiliateShortLink(input: { url: string; name: string; source: string }): Promise<ActionResult<{ id: number; code: string }>> {
  const result = await action(() => storeApi<{ id: number; code: string }>("/me/affiliate/short-links", { method: "POST", body: input }));
  if (result.ok) refresh();
  return result;
}

export async function deleteAffiliateShortLink(id: number): Promise<ActionResult> {
  const result = await action(() => storeApi<void>(`/me/affiliate/short-links/${id}`, { method: "DELETE" }));
  if (result.ok) refresh();
  return result;
}
