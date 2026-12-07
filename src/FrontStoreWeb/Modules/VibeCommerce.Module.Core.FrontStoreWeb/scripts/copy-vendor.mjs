// Copies the browser builds of the storefront libraries into wwwroot/vendor (served at
// /_content/VibeCommerce.Module.Core.FrontStoreWeb/vendor/…). The files are committed, so the storefront builds without Node.
import { copyFileSync, mkdirSync } from "node:fs";
import { createRequire } from "node:module";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const require = createRequire(import.meta.url);
const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const out = join(root, "wwwroot", "vendor");
mkdirSync(out, { recursive: true });

const pkgDir = (name) => dirname(require.resolve(`${name}/package.json`));
const files = [
  ["alpinejs", "dist/cdn.min.js", "alpine.min.js"],
  ["aspnet-client-validation", "dist/aspnet-validation.min.js", "aspnet-validation.min.js"],
  ["nouislider", "dist/nouislider.min.js", "nouislider.min.js"],
  ["leaflet", "dist/leaflet.js", "leaflet.min.js"],
];

for (const [pkg, from, to] of files) {
  copyFileSync(join(pkgDir(pkg), from), join(out, to));
  console.log(`vendor/${to} <- ${pkg}/${from}`);
}
