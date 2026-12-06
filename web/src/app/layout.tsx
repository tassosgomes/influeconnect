import type { Metadata } from "next";
import Link from "next/link";
import localFont from "next/font/local";
import "./globals.css";

const nunito = localFont({ src: "./fonts/nunito-latin.woff2", weight: "400 800", display: "swap" });

export const metadata: Metadata = {
  title: { default: "InflueConnect", template: "%s | InflueConnect" },
  description: "A InflueConnect aproxima pequenos negócios e criadores de conteúdo.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="pt-BR">
      <body className={nunito.className}>
        <header className="site-header">
          <div className="header-content">
            <Link href="/" className="wordmark">InflueConnect</Link>
          </div>
        </header>
        {children}
      </body>
    </html>
  );
}
