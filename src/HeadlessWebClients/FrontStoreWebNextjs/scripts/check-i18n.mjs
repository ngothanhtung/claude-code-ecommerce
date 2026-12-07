// Fails when a t("…") key has no English entry in src/locales/en.ts.
import { readFileSync, readdirSync, statSync } from "node:fs";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..", "src");
const files = [];
const walk = (dir) => {
  for (const name of readdirSync(dir)) {
    const p = path.join(dir, name);
    if (statSync(p).isDirectory()) walk(p);
    else if (/\.tsx?$/.test(name)) files.push(p);
  }
};
walk(root);

const keys = new Set();
for (const file of files) {
  const text = readFileSync(file, "utf8");
  for (const m of text.matchAll(/\bt\("((?:[^"\\]|\\.)*)"/g)) keys.add(m[1]);
  if (file.endsWith("order-status.tsx") || file.endsWith("shipment-tracking.tsx")) for (const m of text.matchAll(/label: "([^"]+)"/g)) keys.add(m[1]);
}

const en = readFileSync(path.join(root, "locales", "en.ts"), "utf8");
const missing = [...keys].filter((k) => !en.includes(`"${k}"`) && !new RegExp(`^\\s*${k.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")}:`, "m").test(en));
if (missing.length) {
  console.error(`Missing English strings in src/locales/en.ts:\n${missing.map((k) => `  ${k}`).join("\n")}`);
  process.exit(1);
}
console.log(`i18n: ${keys.size} keys, all translated.`);
