import type { Metadata } from "next";
import { notFound } from "next/navigation";

export const metadata: Metadata = { title: "Termos de uso" };

export function generateStaticParams() {
  return [{ versao: "2026-12-01" }];
}

export default async function TermsPage({ params }: { params: Promise<{ versao: string }> }) {
  const { versao } = await params;
  if (versao !== "2026-12-01") {
    notFound();
  }

  return (
    <main className="shell">
      <article className="surface message">
        <h1>Termos de uso</h1>
        <p>Versão provisória de <time dateTime={versao}>1 de dezembro de 2026</time>.</p>
        <p>O cadastro na InflueConnect é destinado a pessoas com 18 anos ou mais.</p>
        <p>
          A InflueConnect aproxima anunciantes e criadores.
          As partes combinam diretamente o preço, a entrega e o pagamento de cada trabalho.
        </p>
      </article>
    </main>
  );
}
