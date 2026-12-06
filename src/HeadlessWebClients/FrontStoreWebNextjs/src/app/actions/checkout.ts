"use server";

import { refresh } from "next/cache";
import { action, storeApi } from "@/lib/api";
import type { ActionResult, AddressInput, Checkout, DeliveryRequest, OrderPayment, ShippingQuote } from "@/lib/types";
import { siteOrigin } from "@/lib/site";

/** Shipping methods and totals for an address (also selects the method on the checkout). */
export async function quoteShipping(
  checkoutId: string,
  request: { shippingAddressId?: number | null; shippingAddress?: AddressInput | null; shippingMethod?: string | null },
): Promise<ActionResult<ShippingQuote>> {
  return action(() => storeApi<ShippingQuote>(`/checkouts/${checkoutId}/shipping-quote`, { method: "POST", body: request }));
}

/** Turns paying with reward points on or off; the checkout comes back with the new totals. */
export async function setRewardPoints(checkoutId: string, use: boolean): Promise<ActionResult<Checkout>> {
  return action(() => storeApi<Checkout>(`/checkouts/${checkoutId}/reward-points`, { method: "PUT", body: { use } }));
}

/** Pays part or all of the order with a gift card; the checkout comes back with the new totals. */
export async function applyGiftCard(checkoutId: string, code: string): Promise<ActionResult<Checkout>> {
  return action(() => storeApi<Checkout>(`/checkouts/${checkoutId}/gift-cards`, { method: "POST", body: { code } }));
}

export async function removeGiftCard(checkoutId: string, code: string): Promise<ActionResult<Checkout>> {
  return action(() => storeApi<Checkout>(`/checkouts/${checkoutId}/gift-cards/${encodeURIComponent(code)}`, { method: "DELETE" }));
}

/**
 * Saves the delivery step then places the order with the chosen payment method. Redirect gateways answer with
 * a URL to send the shopper to; they come back to /checkout/return/{method}.
 */
export async function placeOrder(checkoutId: string, delivery: DeliveryRequest, paymentMethod: string): Promise<ActionResult<OrderPayment>> {
  const saved = await action(() => storeApi<Checkout>(`/checkouts/${checkoutId}/delivery`, { method: "PUT", body: delivery }));
  if (!saved.ok) return saved;

  const origin = await siteOrigin();
  const result = await action(() =>
    storeApi<OrderPayment>(`/checkouts/${checkoutId}/orders`, {
      method: "POST",
      body: {
        paymentMethod,
        returnUrl: `${origin}/checkout/return/${encodeURIComponent(paymentMethod)}`,
        cancelUrl: `${origin}/checkout/${checkoutId}`,
        data: {},
      },
    }),
  );
  if (result.ok) refresh();
  return result;
}

/** Shopper back from a redirect gateway: hands the return URL's query values to the API. Safe to repeat. */
export async function confirmPayment(method: string, data: Record<string, string>): Promise<ActionResult<OrderPayment>> {
  return action(() => storeApi<OrderPayment>(`/payments/${encodeURIComponent(method)}/confirm`, { method: "POST", body: { data } }));
}
