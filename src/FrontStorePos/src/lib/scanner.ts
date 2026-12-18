/*
  Keyboard-wedge barcode scanners type the code very fast and end with Enter. A burst of at least `minLength`
  characters, each less than `maxIntervalMs` after the previous one, followed by Enter is a scan; anything slower is
  a person typing. Both limits are machine settings (scanners differ).
*/

export type ScannerOptions = { minLength: number; maxIntervalMs: number }

export const DEFAULT_SCANNER: ScannerOptions = { minLength: 6, maxIntervalMs: 35 }

export class ScanDetector {
  private buffer = ""
  private last = -Infinity
  private options: ScannerOptions

  constructor(options: ScannerOptions = DEFAULT_SCANNER) {
    this.options = options
  }

  setOptions(options: ScannerOptions) {
    this.options = options
  }

  reset() {
    this.buffer = ""
    this.last = -Infinity
  }

  /** Feeds one key (`KeyboardEvent.key`) at time `at` (ms). Returns the code when this Enter ends a scan. */
  feed(key: string, at: number): string | null {
    const gap = at - this.last
    this.last = at
    if (key === "Enter") {
      const code = this.buffer
      this.buffer = ""
      return code.length >= this.options.minLength && gap < this.options.maxIntervalMs ? code : null
    }
    if (key.length !== 1) {
      // Shift, Alt… (scanners send Shift for capitals) do not break a burst; other keys do.
      if (key !== "Shift" && key !== "Alt" && key !== "Control") this.reset()
      return null
    }
    this.buffer = gap < this.options.maxIntervalMs ? this.buffer + key : key
    return null
  }

  /** True while the keys so far look like a scan in progress (used to keep them out of focused buttons). */
  get scanning() {
    return this.buffer.length >= 2
  }
}

/** Whether a key event happened in a field where the user types (a scan there belongs to that field). */
export function isTypingTarget(target: EventTarget | null) {
  if (!(target instanceof HTMLElement)) return false
  if (target.dataset.scanInput !== undefined) return false
  return target.isContentEditable || target instanceof HTMLTextAreaElement || (target instanceof HTMLInputElement && !["checkbox", "radio", "button", "submit"].includes(target.type)) || target instanceof HTMLSelectElement
}
