import type { NextConfig } from "next";

const protectedPaths = ["/anunciante/:path*", "/criador/:path*", "/admin/:path*", "/termos/aceitar"];
const prefetchHeaders = [
  { type: "header" as const, key: "next-router-prefetch" },
  { type: "header" as const, key: "next-router-segment-prefetch" },
  { type: "header" as const, key: "purpose", value: "prefetch" },
  { type: "header" as const, key: "sec-purpose", value: ".*prefetch.*" },
];

const nextConfig: NextConfig = {
  output: "standalone",
  poweredByHeader: false,
  logging: {
    incomingRequests: {
      ignore: [/^\/(confirmar-email|redefinir-senha|admin)(?:[/?]|$)/],
    },
  },
  async headers() {
    const noStore = { key: "Cache-Control", value: "private, no-store" };
    return [
      ...["/confirmar-email", "/redefinir-senha", "/entrar/segundo-fator"].map((source) => ({
        source,
        headers: [{ key: "Referrer-Policy", value: "no-referrer" }, noStore],
      })),
      { source: "/criador/:path*", headers: [noStore] },
    ];
  },
  async rewrites() {
    return {
      beforeFiles: protectedPaths.flatMap((source) =>
        prefetchHeaders.map((header) => ({
          source,
          has: [header],
          destination: "/sessao/prefetch",
        })),
      ),
    };
  },
};

export default nextConfig;
