// Builds the runtime vendor files served as-is (not bundled into site.css).
// Lucide: only the icons referenced via data-lucide="..." in the theme views are bundled,
// so the browser loads a few KB instead of the full ~500 KB icon set.
import { mkdirSync, readFileSync, readdirSync, statSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { build } from "esbuild";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const themeViews = resolve(root, "../../SimplCommerce.FrontStoreWeb/Themes/FashionStore");
const out = resolve(root, "../../SimplCommerce.FrontStoreWeb/wwwroot/themes/FashionStore/vendor");

function walk(dir) {
  return readdirSync(dir).flatMap((name) => {
    const full = join(dir, name);
    return statSync(full).isDirectory() ? walk(full) : [full];
  });
}

const used = new Set();
for (const file of walk(themeViews).filter((f) => f.endsWith(".cshtml"))) {
  for (const m of readFileSync(file, "utf8").matchAll(/data-lucide="([a-z0-9-]+)"/g)) {
    used.add(m[1]);
  }
}

const pascal = (s) => s.replace(/(^|-)([a-z0-9])/g, (_, __, c) => c.toUpperCase());
const names = [...used].sort();
const entry = `
import { createIcons, ${names.map(pascal).join(", ")} } from "lucide";
const icons = { ${names.map(pascal).join(", ")} };
window.lucide = { createIcons: (opts = {}) => createIcons({ icons, ...opts }) };
`;

mkdirSync(out, { recursive: true });
await build({
  stdin: { contents: entry, resolveDir: root, loader: "js" },
  bundle: true,
  minify: true,
  format: "iife",
  target: "es2018",
  outfile: join(out, "lucide.min.js"),
  logLevel: "warning",
});

console.log(`lucide.min.js: ${names.length} icons (${names.join(", ")})`);
