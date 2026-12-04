import "server-only";

import { publicGet } from "./api";
import type { Widget } from "./types";

/**
 * Standard widget zones (WidgetZoneKeys in the .NET code). Admins place widgets in them under "Widget" in the back
 * office; this storefront renders every standard zone.
 */
export const ZONE = {
  featured: "home-featured",
  main: "home-main",
  afterMain: "home-after-main",
  categoryTop: "category-top",
  categoryBottom: "category-bottom",
  productAfterDetails: "product-after-details",
  cartTop: "cart-top",
  cartBottom: "cart-bottom",
  checkoutTop: "checkout-top",
  checkoutSidebar: "checkout-sidebar",
  checkoutSuccess: "checkout-success",
  footerTop: "footer-top",
} as const;

export type ZoneKey = (typeof ZONE)[keyof typeof ZONE];

/**
 * Every published widget, one cached request shared by all zones of a page. An API without the endpoint (older
 * FrontStoreApi) or a failure gives null, so the home page falls back to its built-in sections.
 */
export async function getWidgets(): Promise<Widget[] | null> {
  try {
    return await publicGet<Widget[]>("/widgets");
  } catch {
    return null;
  }
}
