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
        <h2>Categorias proibidas para anunciantes</h2>
        <p>
          Ao aceitar estes termos como anunciante, você declara que não vai anunciar apostas e jogos de azar,
          bebidas alcoólicas, conteúdo adulto, medicamentos (inclusive os isentos de prescrição),
          suplementos, produtos com alegação
          terapêutica e procedimentos médicos ou estéticos invasivos.
          O descumprimento pode levar à suspensão da conta.
        </p>
      </article>
    </main>
  );
}
