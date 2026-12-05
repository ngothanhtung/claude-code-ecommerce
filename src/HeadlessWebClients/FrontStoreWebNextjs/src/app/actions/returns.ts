"use server";

import { action, storeApi } from "@/lib/api";
import type { ActionResult, ReturnRequest, ReturnRequestInput } from "@/lib/types";

/** Sends the return form of an order: one request per line with a quantity. */
export async function submitReturnRequest(orderId: number, input: ReturnRequestInput): Promise<ActionResult<ReturnRequest[]>> {
  return action(() => storeApi<ReturnRequest[]>(`/orders/${orderId}/return-requests`, { method: "POST", body: input }));
}
