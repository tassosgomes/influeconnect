import type { ReactNode } from "react";

type TermsDocument = { publishedOn: string; publishedLabel: string; provisional?: boolean; content: ReactNode };

export const privacyContactEmail = "contato@tasso.dev.br";
export const provisionalTermsVersion = "2026-12-01";

export const termsDocuments = new Map<string, TermsDocument>([
  [provisionalTermsVersion, {
    publishedOn: provisionalTermsVersion,
    publishedLabel: "1 de dezembro de 2026",
    provisional: true,
    content: (
      <>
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
        <h2>Privacidade e dados pessoais</h2>
        <p>
          Para tratar dos seus dados pessoais, escreva para{" "}
          <a href={`mailto:${privacyContactEmail}`} className="text-action auth-link">{privacyContactEmail}</a>.
        </p>
      </>
    ),
  }],
]);
