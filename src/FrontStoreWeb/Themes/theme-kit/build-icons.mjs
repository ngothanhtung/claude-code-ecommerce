// Builds a theme's Lucide bundle with only the icons its views reference (data-lucide="..."), so the browser
// loads a few KB instead of the full ~500 KB icon set. Icon names chosen in C# (e.g. portal menus) are marked
// /*lucide*/ "name" in the .cs file so they are picked up too.
// Usage (from a theme project): node ../theme-kit/build-icons.mjs <output file> <views folder>...
// (the theme's views plus the module and host views, which use Lucide too).
import { mkdirSync, readFileSync, readdirSync, statSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { build } from "esbuild";

const [outArg, ...viewArgs] = process.argv.slice(2);
if (!outArg || viewArgs.length === 0) {
  console.error("usage: build-icons.mjs <output file> <views folder>...");
  process.exit(1);
}

const outfile = resolve(outArg);
const skipped = new Set(["bin", "obj", "node_modules", "wwwroot"]);

function walk(dir) {
  return readdirSync(dir).flatMap((name) => {
    const full = join(dir, name);
    if (statSync(full).isDirectory()) {
      return skipped.has(name) ? [] : walk(full);
    }
    return [full];
  });
}

const used = new Set();
for (const file of viewArgs.flatMap((dir) => walk(resolve(dir))).filter((f) => f.endsWith(".cshtml") || f.endsWith(".cs"))) {
  const pattern = file.endsWith(".cs") ? /\/\*\s*lucide\s*\*\/\s*"([a-z0-9-]+)"/g : /data-lucide="([a-z0-9-]+)"/g;
  for (const m of readFileSync(file, "utf8").matchAll(pattern)) {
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

mkdirSync(dirname(outfile), { recursive: true });
await build({
  stdin: { contents: entry, resolveDir: process.cwd(), loader: "js" },
  bundle: true,
  minify: true,
  format: "iife",
  target: "es2018",
  outfile,
  logLevel: "warning",
});

console.log(`${outArg}: ${names.length} icons (${names.join(", ")})`);
