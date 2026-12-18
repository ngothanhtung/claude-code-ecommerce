import { describe, expect, it } from "vitest"
import { ditherGray, dotsFor, packBits, toBase64, wrapText } from "@/lib/raster"
import { storeDateTime } from "@/lib/receipt-layout"

/** 10 units per character, like a monospace font. */
const measure = (text: string) => text.length * 10

describe("wrapText", () => {
  it("breaks on spaces and keeps the lines within the width", () => {
    expect(wrapText("Áo thun cổ tròn màu trắng size M", 120, measure)).toEqual(["Áo thun cổ", "tròn màu", "trắng size M"])
  })

  it("cuts a word longer than the paper and keeps the explicit line breaks", () => {
    expect(wrapText("SKU-ABCDEFGHIJKLMNOP x", 80, measure)).toEqual(["SKU-ABCD", "EFGHIJKL", "MNOP x"])
    expect(wrapText("Dòng 1\nDòng 2", 200, measure)).toEqual(["Dòng 1", "Dòng 2"])
  })
})

describe("packBits", () => {
  it("puts the leftmost dot in the high bit, one row after another", () => {
    // 16 x 2: row 0 = first and last dots black, row 1 = all white
    const rgba = new Uint8ClampedArray(16 * 2 * 4).fill(255)
    const black = (x: number, y: number) => rgba.set([0, 0, 0, 255], (y * 16 + x) * 4)
    black(0, 0)
    black(15, 0)
    const bitmap = packBits(rgba, 16, 2)
    expect(Array.from(bitmap.data)).toEqual([0x80, 0x01, 0x00, 0x00])
  })

  it("treats transparent pixels as paper and refuses widths that are not whole bytes", () => {
    const rgba = new Uint8ClampedArray(8 * 4) // all 0 = transparent black
    expect(Array.from(packBits(rgba, 8, 1).data)).toEqual([0])
    expect(() => packBits(new Uint8ClampedArray(12 * 4), 12, 1)).toThrow()
  })
})

describe("ditherGray", () => {
  it("turns a 50% grey into about half black dots", () => {
    const size = 32
    const gray = new Float32Array(size * size).fill(127.5)
    ditherGray(gray, size, size)
    const black = gray.filter((v) => v === 0).length
    expect(gray.every((v) => v === 0 || v === 255)).toBe(true)
    expect(black / gray.length).toBeGreaterThan(0.45)
    expect(black / gray.length).toBeLessThan(0.55)
  })
})

describe("helpers", () => {
  it("paper widths and base64", () => {
    expect(dotsFor(58)).toBe(384)
    expect(dotsFor(80)).toBe(576)
    expect(toBase64(new Uint8Array([0, 255, 128]))).toBe("AP+A")
  })

  it("prints the store time given by the server as is", () => {
    expect(storeDateTime("2026-12-18T03:31:07.123+07:00")).toBe("18/12/2026 03:31")
  })
})
