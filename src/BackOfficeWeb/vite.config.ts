import path from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig } from "vite"

// Keep browser requests same-origin by proxying to the separate API in development.
const backend = process.env.VIBE_BACKEND ?? "https://localhost:7200"

export default defineConfig({
  base: "/",
  plugins: [react(), tailwindcss()],
  resolve: { alias: { "@": path.resolve(__dirname, "./src") } },
  build: {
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
