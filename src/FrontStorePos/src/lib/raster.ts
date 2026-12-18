/*
  Receipts are printed as pictures (design "In"): the page is drawn on a canvas at the printer's width (384 dots for
  58 mm paper, 576 for 80 mm), then turned into 1-bit rows that the printer plugin frames as ESC/POS `GS v 0`.
  Vietnamese text, the logo and QR codes therefore print the same on every printer, whatever code pages it has.
  The pure parts (wrapping, dithering, packing) have no DOM and are unit-tested.
*/

export type Align = "left" | "center" | "right"

export type Block =
  | { kind: "text"; text: string; size?: number; bold?: boolean; align?: Align }
  /** Label on the left (wrapped), value on the right of its first line. */
  | { kind: "row"; left: string; right: string; size?: number; bold?: boolean }
  | { kind: "rule"; dashed?: boolean }
  | { kind: "space"; height: number }
  /** Logos and QR codes. Photos/logos are dithered; QR codes are thresholded (sharp modules). */
  | { kind: "image"; image: CanvasImageSource & { width: number; height: number }; maxWidth: number; maxHeight: number; dither: boolean }

export type Bitmap = { width: number; height: number; data: Uint8Array }

/** Paper width in printer dots (203 dpi heads). */
export const dotsFor = (paperWidth: 58 | 80) => (paperWidth === 58 ? 384 : 576)

const FONT_FAMILY = '"Inter Variable", "Segoe UI", Arial, sans-serif'
/** Vietnamese stacks a diacritic over a vowel ("Ẩ", "ỗ"): lines need more room than Latin text. */
const LINE_HEIGHT = 1.38
const SIDE_MARGIN = 6

type Measure = (text: string) => number

/** Splits text into lines no wider than `maxWidth`: on spaces, and inside words longer than a whole line. */
export function wrapText(text: string, maxWidth: number, measure: Measure): string[] {
  const lines: string[] = []
  for (const paragraph of text.replace(/\r/g, "").split("\n")) {
    let line = ""
    for (const word of paragraph.split(/\s+/).filter(Boolean)) {
      const candidate = line ? `${line} ${word}` : word
      if (measure(candidate) <= maxWidth) {
        line = candidate
        continue
      }
      if (line) lines.push(line)
      line = ""
      // A word wider than the paper (long SKU, URL): cut it by characters.
      let rest = word
      while (measure(rest) > maxWidth) {
        let cut = rest.length - 1
        while (cut > 1 && measure(rest.slice(0, cut)) > maxWidth) cut--
        lines.push(rest.slice(0, cut))
        rest = rest.slice(cut)
      }
      line = rest
    }
    lines.push(line)
  }
  return lines
}

/** Floyd–Steinberg on a grayscale buffer (0 = black … 255 = white), in place; result is 0 or 255 per pixel. */
export function ditherGray(gray: Float32Array, width: number, height: number) {
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const i = y * width + x
      const old = gray[i]
      const value = old < 128 ? 0 : 255
      gray[i] = value
      const error = old - value
      if (x + 1 < width) gray[i + 1] += (error * 7) / 16
      if (y + 1 < height) {
        if (x > 0) gray[i + width - 1] += (error * 3) / 16
        gray[i + width] += (error * 5) / 16
        if (x + 1 < width) gray[i + width + 1] += error / 16
      }
    }
  }
}

/** Luminance of RGBA pixels laid on white paper. */
export function toGray(rgba: Uint8ClampedArray, width: number, height: number) {
  const gray = new Float32Array(width * height)
  for (let i = 0; i < gray.length; i++) {
    const r = rgba[i * 4]
    const g = rgba[i * 4 + 1]
    const b = rgba[i * 4 + 2]
    const a = rgba[i * 4 + 3] / 255
    gray[i] = 255 - a * (255 - (0.299 * r + 0.587 * g + 0.114 * b))
  }
  return gray
}

/**
 * 1-bit rows for `GS v 0`: `width / 8` bytes per row, leftmost dot in the high bit, 1 = black. A dot is black when
 * darker than `threshold` (a little above mid-grey so the anti-aliased edges of small text stay solid on thermal paper).
 */
export function packBits(rgba: Uint8ClampedArray, width: number, height: number, threshold = 150): Bitmap {
  if (width % 8 !== 0) throw new Error(`width ${width} is not a multiple of 8`)
  const rowBytes = width / 8
  const data = new Uint8Array(rowBytes * height)
  const gray = toGray(rgba, width, height)
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      if (gray[y * width + x] < threshold) data[y * rowBytes + (x >> 3)] |= 0x80 >> (x & 7)
    }
  }
  return { width, height, data }
}

const font = (size: number, bold?: boolean) => `${bold ? 700 : 400} ${size}px ${FONT_FAMILY}`

/** Waits for the bundled Inter (with its Vietnamese subset) before measuring, or the first receipt uses a fallback font. */
export async function loadFonts(size = 24) {
  if (typeof document === "undefined" || !document.fonts) return
  await Promise.all([document.fonts.load(font(size), "Tiếng Việt ẮẰẲẴẶ"), document.fonts.load(font(size, true), "Tiếng Việt ẮẰẲẴẶ")])
}

type Placed = { height: number; draw: (ctx: CanvasRenderingContext2D, top: number) => void }

function place(block: Block, width: number, ctx: CanvasRenderingContext2D, baseSize: number): Placed {
  const inner = width - SIDE_MARGIN * 2
  switch (block.kind) {
    case "space":
      return { height: block.height, draw: () => {} }
    case "rule":
      return {
        height: 14,
        draw: (c, top) => {
          c.fillStyle = "#000"
          const y = top + 6
          if (!block.dashed) return c.fillRect(SIDE_MARGIN, y, inner, 2)
          for (let x = SIDE_MARGIN; x < width - SIDE_MARGIN; x += 12) c.fillRect(x, y, 7, 2)
        },
      }
    case "text": {
      const size = block.size ?? baseSize
      ctx.font = font(size, block.bold)
      const lines = wrapText(block.text, inner, (t) => ctx.measureText(t).width)
      const lineHeight = Math.ceil(size * LINE_HEIGHT)
      return {
        height: lines.length * lineHeight,
        draw: (c, top) => {
          c.font = font(size, block.bold)
          c.fillStyle = "#000"
          c.textBaseline = "alphabetic"
          const align = block.align ?? "left"
          c.textAlign = align
          const x = align === "left" ? SIDE_MARGIN : align === "right" ? width - SIDE_MARGIN : width / 2
          lines.forEach((line, i) => c.fillText(line, x, top + i * lineHeight + Math.round(size * 1.05)))
        },
      }
    }
    case "row": {
      const size = block.size ?? baseSize
      ctx.font = font(size, block.bold)
      const rightWidth = ctx.measureText(block.right).width
      const lines = wrapText(block.left, Math.max(inner - rightWidth - 12, inner / 3), (t) => ctx.measureText(t).width)
      const lineHeight = Math.ceil(size * LINE_HEIGHT)
      return {
        height: lines.length * lineHeight,
        draw: (c, top) => {
          c.font = font(size, block.bold)
          c.fillStyle = "#000"
          const baseline = Math.round(size * 1.05)
          c.textAlign = "left"
          lines.forEach((line, i) => c.fillText(line, SIDE_MARGIN, top + i * lineHeight + baseline))
          c.textAlign = "right"
          c.fillText(block.right, width - SIDE_MARGIN, top + baseline)
        },
      }
    }
    case "image": {
      const scale = Math.min(block.maxWidth / block.image.width, block.maxHeight / block.image.height, 1)
      const w = Math.max(1, Math.round(block.image.width * scale))
      const h = Math.max(1, Math.round(block.image.height * scale))
      return {
        height: h + 8,
        draw: (c, top) => {
          const x = Math.round((width - w) / 2)
          if (!block.dither) {
            c.imageSmoothingEnabled = false
            c.drawImage(block.image, x, top + 4, w, h)
            c.imageSmoothingEnabled = true
            return
          }
          const scratch = document.createElement("canvas")
          scratch.width = w
          scratch.height = h
          const s = scratch.getContext("2d")!
          s.drawImage(block.image, 0, 0, w, h)
          const pixels = s.getImageData(0, 0, w, h)
          const gray = toGray(pixels.data, w, h)
          ditherGray(gray, w, h)
          for (let i = 0; i < gray.length; i++) {
            const v = gray[i] < 128 ? 0 : 255
            pixels.data.set([v, v, v, 255], i * 4)
          }
          s.putImageData(pixels, 0, 0)
          c.drawImage(scratch, x, top + 4)
        },
      }
    }
  }
}

/** Draws the blocks one under the other on white paper and returns the 1-bit image for the printer. */
export async function renderBlocks(blocks: Block[], width: number): Promise<Bitmap> {
  const baseSize = width >= 576 ? 24 : 20
  await loadFonts(baseSize)
  const canvas = document.createElement("canvas")
  canvas.width = width
  canvas.height = 1
  const ctx = canvas.getContext("2d", { willReadFrequently: true })!
  const placed = blocks.map((b) => place(b, width, ctx, baseSize))
  const height = Math.max(1, placed.reduce((sum, p) => sum + p.height, 0) + 8)
  canvas.height = height // resets the context
  ctx.fillStyle = "#fff"
  ctx.fillRect(0, 0, width, height)
  let top = 4
  for (const p of placed) {
    p.draw(ctx, top)
    top += p.height
  }
  return packBits(ctx.getImageData(0, 0, width, height).data, width, height)
}

/** Loads an image from a data URL (QR codes, the logo fetched through Rust). */
export function loadImage(src: string): Promise<HTMLImageElement> {
  return new Promise((resolve, reject) => {
    const image = new Image()
    image.onload = () => resolve(image)
    image.onerror = () => reject(new Error("image could not be read"))
    image.src = src
  })
}

export function toBase64(bytes: Uint8Array) {
  let binary = ""
  for (let i = 0; i < bytes.length; i += 0x8000) binary += String.fromCharCode(...bytes.subarray(i, i + 0x8000))
  return btoa(binary)
}
