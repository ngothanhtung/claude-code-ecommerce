import { describe, expect, it } from "vitest"
import { changeFor, suggestTendered } from "@/lib/cash"

describe("suggestTendered", () => {
  it("offers the exact amount then round amounts above it", () => {
    expect(suggestTendered(86_000)).toEqual([86_000, 90_000, 100_000, 200_000, 500_000])
  })
  it("keeps an exact round total once", () => {
    expect(suggestTendered(100_000)).toEqual([100_000, 200_000, 500_000])
  })
  it("has nothing for an empty total", () => {
    expect(suggestTendered(0)).toEqual([])
  })
})

describe("changeFor", () => {
  it("is tendered minus total", () => {
    expect(changeFor(86_000, 100_000)).toBe(14_000)
    expect(changeFor(86_000, null)).toBeNull()
  })
})
