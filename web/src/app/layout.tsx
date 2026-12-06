import type { Metadata } from "next";
import Link from "next/link";
import localFont from "next/font/local";
import { readSession } from "./current-session";
import { SignOutForm } from "./sign-out-form";
import { privacyContactEmail, provisionalTermsVersion } from "./termos/terms-documents";
import "./globals.css";

const nunito = localFont({ src: "./fonts/nunito-latin.woff2", weight: "400 800", display: "swap" });

export const metadata: Metadata = {
  title: { default: "InflueConnect", template: "%s | InflueConnect" },
  description: "A InflueConnect aproxima pequenos negócios e criadores de conteúdo.",
};

export default async function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const session = await readSession();
  return (
    <html lang="pt-BR">
      <body className={nunito.className}>
        <header className="site-header">
          <div className="header-content">
            <Link href="/" className="wordmark">InflueConnect</Link>
            {session ? <SignOutForm /> : <Link href="/entrar" className="text-action auth-link">Entrar</Link>}
          </div>
        </header>
        {children}
        <footer className="site-footer">
          <div className="footer-content">
            <p>
              Privacidade e dados pessoais:{" "}
              <a href={`mailto:${privacyContactEmail}`} className="text-action auth-link">{privacyContactEmail}</a>
            </p>
            <Link href={`/termos/${provisionalTermsVersion}`} className="text-action auth-link">Termos de uso</Link>
          </div>
        </footer>
      </body>
    </html>
  );
}
