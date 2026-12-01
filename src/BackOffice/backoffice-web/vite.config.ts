import path from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig } from "vite"

// The back office app is served by SimplCommerce.BackOfficeHost (same origin as its APIs) from
// ../SimplCommerce.BackOfficeHost/wwwroot. In dev, run the host and proxy API calls to it.
const backend = process.env.SIMPL_BACKEND ?? "https://localhost:7200"

export default defineConfig({
  base: "/",
  plugins: [react(), tailwindcss()],
  resolve: { alias: { "@": path.resolve(__dirname, "./src") } },
  build: {
    outDir: "../SimplCommerce.BackOfficeHost/wwwroot",
    emptyOutDir: true,
    chunkSizeWarningLimit: 900,
  },
  server: {
    proxy: {
      "/api": { target: backend, changeOrigin: true, secure: false },
      "/user-content": { target: backend, changeOrigin: true, secure: false },
    },
  },
})
