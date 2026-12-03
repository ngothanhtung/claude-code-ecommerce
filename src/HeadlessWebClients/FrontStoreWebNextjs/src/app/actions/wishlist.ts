"use server";

import { refresh } from "next/cache";
import { action, storeApi } from "@/lib/api";
import { isSignedIn } from "@/lib/auth";
import type { ActionResult } from "@/lib/types";

/** Code `signin` when the shopper must sign in first (the wishlist belongs to an account). */
export async function addToWishList(productId: number): Promise<ActionResult> {
  if (!(await isSignedIn())) return { ok: false, error: "signin", code: "signin" };
  const result = await action(() => storeApi<void>("/wishlist/items", { method: "POST", body: { productId } }));
  if (result.ok) refresh();
  return result;
}

export async function removeFromWishList(productId: number): Promise<ActionResult> {
  const result = await action(() => storeApi<void>(`/wishlist/items/${productId}`, { method: "DELETE" }));
  if (result.ok) refresh();
  return result;
}
