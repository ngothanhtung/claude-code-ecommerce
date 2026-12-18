import { useQuery } from "@tanstack/react-query"
import { get } from "@/lib/api"

export type OpenShift = { id: number; registerId: number; cashierId: number; cashierName: string; openedOn: string; openingCash: number }

export type ShiftMovement = { id: number; type: 1 | 2 | 3; amount: number; reason: string; userId: number; userName: string; createdOn: string }

/** `GET shifts/{id}/report` (PosShiftReport): for an open shift `expectedCash` is what the drawer should hold now. */
export type ShiftReport = {
  id: number
  status: 1 | 2
  registerId: number
  registerCode: string
  registerName: string
  cashierId: number
  cashierName: string
  openedOn: string
  closedOn: string | null
  closedById: number | null
  closedByName: string | null
  openingCash: number
  orderCount: number
  salesTotal: number
  discountTotal: number
  cashSales: number
  vietQrSales: number
  payments: { method: string; count: number; amount: number }[]
  payIns: number
  payOuts: number
  drawerOpenedCount: number
  movements: ShiftMovement[]
  expectedCash: number
  countedCash: number | null
  difference: number | null
  closeNote: string | null
  pendingTransferOrderIds: number[]
}

export type CurrentShift = { shift: OpenShift | null; isMine: boolean; report: ShiftReport | null }

export const CURRENT_SHIFT_KEY = ["shift", "current"] as const

/** How often a register held by another cashier's shift checks whether a manager closed it. */
const OTHER_SHIFT_POLL_MS = 15_000

export function useCurrentShift() {
  return useQuery({
    queryKey: CURRENT_SHIFT_KEY,
    queryFn: () => get<CurrentShift>("shifts/current"),
    refetchInterval: (query) => (query.state.data?.shift && !query.state.data.isMine ? OTHER_SHIFT_POLL_MS : false),
  })
}
