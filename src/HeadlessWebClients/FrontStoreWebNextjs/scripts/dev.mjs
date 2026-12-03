// Starts `next dev` trusting the ASP.NET Core development certificate of a local FrontStoreApi, so server-side
// fetches to https://localhost:7300 work without turning TLS checks off. The (public) certificate is read from
// the API's TLS handshake and saved to .certs/aspnet-dev.pem, then given to Node as NODE_EXTRA_CA_CERTS.
// Only done for localhost APIs; remote APIs must have a real certificate.
import { spawn } from "node:child_process";
import { existsSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { createRequire } from "node:module";
import path from "node:path";
import tls from "node:tls";

const root = path.resolve(import.meta.dirname, "..");
const certFile = path.join(root, ".certs", "aspnet-dev.pem");

function readEnvFile(name) {
  const file = path.join(root, name);
  if (!existsSync(file)) return {};
  return Object.fromEntries(
    readFileSync(file, "utf8")
      .split(/\r?\n/)
      .map((line) => line.match(/^\s*([A-Z0-9_]+)\s*=\s*(.*)\s*$/))
      .filter(Boolean)
      .map((m) => [m[1], m[2].replace(/^["']|["']$/g, "")]),
  );
}

const apiUrl = new URL(process.env.STORE_API_URL ?? readEnvFile(".env.local").STORE_API_URL ?? readEnvFile(".env").STORE_API_URL ?? "https://localhost:7300");
const isLocal = ["localhost", "127.0.0.1", "::1", "[::1]"].includes(apiUrl.hostname);

function fetchServerCertificate() {
  return new Promise((resolve) => {
    const socket = tls.connect({ host: apiUrl.hostname, port: Number(apiUrl.port || 443), servername: "localhost", rejectUnauthorized: false, timeout: 3000 }, () => {
      const cert = socket.getPeerCertificate();
      socket.end();
      if (!cert?.raw) return resolve(null);
      const base64 = cert.raw.toString("base64").match(/.{1,64}/g).join("\n");
      resolve(`-----BEGIN CERTIFICATE-----\n${base64}\n-----END CERTIFICATE-----\n`);
    });
    socket.on("error", () => resolve(null));
    socket.on("timeout", () => {
      socket.destroy();
      resolve(null);
    });
  });
}

const env = { ...process.env };
if (apiUrl.protocol === "https:" && isLocal && !env.NODE_EXTRA_CA_CERTS) {
  const pem = await fetchServerCertificate();
  if (pem) {
    mkdirSync(path.dirname(certFile), { recursive: true });
    writeFileSync(certFile, pem);
  } else if (!existsSync(certFile)) {
    console.warn(`[dev] ${apiUrl.origin} is not reachable yet: start FrontStoreApi, then restart \`npm run dev\` so HTTPS calls trust its certificate.`);
  }
  if (existsSync(certFile)) env.NODE_EXTRA_CA_CERTS = certFile;
}

const require = createRequire(import.meta.url);
const nextBin = require.resolve("next/dist/bin/next");
const child = spawn(process.execPath, [nextBin, "dev", ...process.argv.slice(2)], { stdio: "inherit", env, cwd: root });
child.on("exit", (code) => process.exit(code ?? 0));
