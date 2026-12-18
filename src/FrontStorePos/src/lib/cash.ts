/** Amounts a customer typically hands over for `total`: exact, then the next round amounts of common notes. */
export function suggestTendered(total: number, notes: number[] = [10_000, 20_000, 50_000, 100_000, 200_000, 500_000], max = 6) {
  if (!(total > 0)) return []
  const out = new Set<number>([total])
  for (const note of notes) {
    const rounded = Math.ceil(total / note) * note
    if (rounded > total) out.add(rounded)
  }
  // A larger note than the total (customers often pay with one bill).
  for (const note of notes) if (note > total) out.add(note)
  return [...out].sort((a, b) => a - b).slice(0, max)
}

export const changeFor = (total: number, tendered: number | null) => (tendered == null ? null : Math.round((tendered - total) * 100) / 100)
