// Fails when a t("…") key used in src/ has no entry in src/locales/en.json (and lists unused entries).
import { readFileSync, readdirSync, statSync } from "node:fs"
import path from "node:path"

const root = path.resolve(import.meta.dirname, "..", "src")
const en = JSON.parse(readFileSync(path.join(root, "locales", "en.json"), "utf8"))

function* files(dir) {
  for (const name of readdirSync(dir)) {
    const full = path.join(dir, name)
    if (statSync(full).isDirectory()) yield* files(full)
    else if (/\.(ts|tsx)$/.test(name) && !name.endsWith(".test.ts")) yield full
  }
}

// t("…") / t('…') with a plain literal; a lookbehind keeps set("…"), get("…") out.
const pattern = /(?<![A-Za-z0-9_$.])t\(\s*(["'])((?:\\.|(?!\1).)*)\1/g
const used = new Map()
for (const file of files(root)) {
  // Comments may quote t("…") as an example: drop block comments and comment-only lines first.
  const text = readFileSync(file, "utf8")
    .replace(/\/\*[\s\S]*?\*\//g, "")
    .split("\n")
    .filter((line) => !/^\s*(\/\/|\*)/.test(line))
    .join("\n")
  for (const match of text.matchAll(pattern)) {
    const raw = match[2]
    const key = JSON.parse(match[1] === '"' ? `"${raw}"` : `"${raw.replace(/\\'/g, "'").replace(/(^|[^\\])"/g, '$1\\"')}"`)
    if (!used.has(key)) used.set(key, path.relative(root, file))
  }
}

const missing = [...used].filter(([key]) => !(key in en))
const unused = Object.keys(en).filter((key) => !used.has(key))
for (const key of unused) console.warn(`unused: ${JSON.stringify(key)}`)
for (const [key, file] of missing) console.error(`missing: ${JSON.stringify(key)} (${file})`)
if (missing.length) {
  console.error(`${missing.length} string(s) without an English entry in src/locales/en.json`)
  process.exit(1)
}
console.log(`i18n ok: ${used.size} strings`)
