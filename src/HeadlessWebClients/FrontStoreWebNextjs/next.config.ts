import type { NextConfig } from "next";

const storeApi = new URL(process.env.STORE_API_URL ?? "https://localhost:7300");
const isDev = process.env.NODE_ENV !== "production";

const nextConfig: NextConfig = {
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
  images: {
    // Product and news images are served by FrontStoreApi at /user-content.
    remotePatterns: [
      {
        protocol: storeApi.protocol.replace(":", "") as "http" | "https",
        hostname: storeApi.hostname,
        port: storeApi.port,
        pathname: "/user-content/**",
      },
    ],
    // In development the API runs on localhost, which the optimizer refuses by default.
    dangerouslyAllowLocalIP: isDev,
  },
};

export default nextConfig;
