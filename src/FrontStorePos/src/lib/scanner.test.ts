import { describe, expect, it } from "vitest"
import { ScanDetector } from "@/lib/scanner"

/** Types `text` then Enter, `interval` ms between keys, starting at `start`. */
function type(detector: ScanDetector, text: string, interval: number, start = 1_000) {
  let t = start
  for (const key of text) detector.feed(key, (t += interval))
  return detector.feed("Enter", (t += interval))
}

describe("ScanDetector", () => {
  it("takes a fast burst ending with Enter as a scan", () => {
    expect(type(new ScanDetector(), "8930000000011", 8)).toBe("8930000000011")
  })

  it("ignores a person typing", () => {
    expect(type(new ScanDetector(), "8930000000011", 120)).toBeNull()
  })

  it("needs the minimum length", () => {
    expect(type(new ScanDetector(), "12345", 5)).toBeNull()
    expect(type(new ScanDetector(), "123456", 5)).toBe("123456")
  })

  it("starts over after a pause, so slow keys before a scan do not stick to it", () => {
    const d = new ScanDetector()
    d.feed("a", 0)
    d.feed("b", 500)
    expect(type(d, "ABC123", 10, 2_000)).toBe("ABC123")
  })

  it("does not count a late Enter", () => {
    const d = new ScanDetector()
    let t = 0
    for (const key of "1234567") d.feed(key, (t += 10))
    expect(d.feed("Enter", t + 300)).toBeNull()
  })

  it("keeps Shift inside a burst (capital letters) and resets on other special keys", () => {
    const d = new ScanDetector()
    let t = 0
    for (const key of ["Shift", "A", "B", "Shift", "C", "1", "2", "3"]) d.feed(key, (t += 5))
    expect(d.feed("Enter", t + 5)).toBe("ABC123")
    for (const key of ["X", "Y", "ArrowLeft", "Z", "1", "2", "3", "4"]) d.feed(key, (t += 5))
    expect(d.feed("Enter", t + 5)).toBeNull()
  })

  it("follows changed limits", () => {
    const d = new ScanDetector({ minLength: 4, maxIntervalMs: 60 })
    expect(type(d, "ABCD", 50)).toBe("ABCD")
  })

  it("scans the same code twice in a row", () => {
    const d = new ScanDetector()
    expect(type(d, "8930000000011", 8, 0)).toBe("8930000000011")
    expect(type(d, "8930000000011", 8, 5_000)).toBe("8930000000011")
  })
})
