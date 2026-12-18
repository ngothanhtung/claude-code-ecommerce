/** Short beeps (WebAudio): a high one when a scan is added, a low double one when a code is unknown. */
let context: AudioContext | null = null

function tone(frequency: number, start: number, duration: number) {
  context ??= new AudioContext()
  const oscillator = context.createOscillator()
  const gain = context.createGain()
  oscillator.type = "square"
  oscillator.frequency.value = frequency
  gain.gain.value = 0.08
  oscillator.connect(gain).connect(context.destination)
  const at = context.currentTime + start
  oscillator.start(at)
  oscillator.stop(at + duration)
}

export function beepOk() {
  try {
    tone(1800, 0, 0.06)
  } catch {
    // no audio device
  }
}

export function beepError() {
  try {
    tone(320, 0, 0.15)
    tone(320, 0.22, 0.15)
  } catch {
    // no audio device
  }
}
