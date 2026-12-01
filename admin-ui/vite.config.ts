import path from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig } from "vite"

// The admin app is served by SimplCommerce.WebHost at /admin; its static assets live in
// wwwroot/admin-app. In dev, run the WebHost and proxy API calls to it.
const backend = process.env.SIMPL_BACKEND ?? "https://localhost:49206"

export default defineConfig({
  base: "/admin-app/",
  plugins: [react(), tailwindcss()],
  resolve: { alias: { "@": path.resolve(__dirname, "./src") } },
  build: {
    outDir: "../src/SimplCommerce.WebHost/wwwroot/admin-app",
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
