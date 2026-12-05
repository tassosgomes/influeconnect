import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "InflueConnect",
  description: "Fundação (Fase 0) do InflueConnect.",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="pt-BR">
      <body>{children}</body>
    </html>
  );
}
