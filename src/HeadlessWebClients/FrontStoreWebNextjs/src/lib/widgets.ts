import "server-only";

import { publicGet } from "./api";
import type { Widget } from "./types";

/** Zones of the home page, like WidgetZoneIds in the .NET code. */
export const ZONE = { featured: 1, main: 2, afterMain: 3 } as const;

/**
 * Published home page widgets. An API without the endpoint (older FrontStoreApi) or a failure gives an empty
 * list, so the home page falls back to its built-in sections.
 */
export async function getWidgets(): Promise<Widget[] | null> {
  try {
    return await publicGet<Widget[]>("/widgets");
  } catch {
    return null;
  }
}
