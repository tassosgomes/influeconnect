import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { termsDocuments } from "../terms-documents";

export const metadata: Metadata = { title: "Termos de uso" };

export function generateStaticParams() {
  return Array.from(termsDocuments.keys(), (versao) => ({ versao }));
}

export default async function TermsPage({ params }: { params: Promise<{ versao: string }> }) {
  const { versao } = await params;
  const document = termsDocuments.get(versao);
  if (!document) notFound();

  return (
    <main className="shell">
      <article className="surface message">
        <h1>Termos de uso</h1>
        <p>Versão{document.provisional ? " provisória" : ""} de <time dateTime={document.publishedOn}>{document.publishedLabel}</time>.</p>
        {document.content}
      </article>
    </main>
  );
}
