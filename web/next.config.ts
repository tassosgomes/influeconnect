import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "standalone",
  poweredByHeader: false,
  logging: {
    incomingRequests: {
      ignore: [/^\/(confirmar-email|redefinir-senha|admin)(?:[/?]|$)/],
    },
  },
  async headers() {
    return ["/confirmar-email", "/redefinir-senha", "/entrar/segundo-fator"].map((source) => ({
      source,
      headers: [
        { key: "Referrer-Policy", value: "no-referrer" },
        { key: "Cache-Control", value: "private, no-store" },
      ],
    }));
  },
};

export default nextConfig;
