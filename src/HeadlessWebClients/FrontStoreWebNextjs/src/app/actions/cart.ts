"use server";

import { refresh } from "next/cache";
import { redirect } from "next/navigation";
import { action, storeApi } from "@/lib/api";
import { isSignedIn } from "@/lib/auth";
import type { ActionResult, Cart, Checkout, CouponResult, GiftCardInfo } from "@/lib/types";

export async function addToCart(productId: number, quantity: number): Promise<ActionResult<Cart>> {
  const result = await action(() => storeApi<Cart>("/cart/items", { method: "POST", body: { productId, quantity } }));
  if (result.ok) refresh();
  return result;
}

export async function updateCartItem(itemId: number, quantity: number): Promise<ActionResult<Cart>> {
  const result = await action(() => storeApi<Cart>(`/cart/items/${itemId}`, { method: "PUT", body: { quantity } }));
  if (result.ok) refresh();
  return result;
}

/** Who the gift cards of a gift card line are for. */
export async function setCartGiftCard(itemId: number, info: GiftCardInfo): Promise<ActionResult<Cart>> {
  const result = await action(() => storeApi<Cart>(`/cart/items/${itemId}/gift-card`, { method: "PUT", body: info }));
  if (result.ok) refresh();
  return result;
}

export async function removeCartItem(itemId: number): Promise<ActionResult<Cart>> {
  const result = await action(() => storeApi<Cart>(`/cart/items/${itemId}`, { method: "DELETE" }));
  if (result.ok) refresh();
  return result;
}

/** Checks a coupon against the cart; the code is applied when the checkout is created. */
export async function checkCoupon(code: string): Promise<ActionResult<CouponResult>> {
  return action(() => storeApi<CouponResult>("/cart/coupon", { method: "POST", body: { code } }));
}

/** Creates a checkout from the cart (signing in first) and opens it. */
export async function startCheckout(couponCode: string | null): Promise<ActionResult> {
  if (!(await isSignedIn())) {
    redirect(`/login?returnUrl=${encodeURIComponent("/cart")}`);
  }
  const result = await action(() => storeApi<Checkout>("/checkouts", { method: "POST", body: { couponCode: couponCode || null } }));
  if (!result.ok) return result;
  redirect(`/checkout/${result.data.id}`);
}
