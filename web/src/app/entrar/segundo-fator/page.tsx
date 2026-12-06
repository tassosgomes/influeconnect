import type { Metadata } from "next";
import Image from "next/image";
import Link from "next/link";
import { redirect } from "next/navigation";
import QRCode from "qrcode";
import { accountsApi, type AccountProblem } from "../../accounts-api";
import { mfaPath, readPendingMfa, type MfaChallenge } from "../../pending-mfa";
import { VerifyForm } from "./verify-form";

export const metadata: Metadata = { title: "Verificação em duas etapas" };

type Enrollment =
  | { kind: "ready"; secret: string; qrCode: string }
  | { kind: "enrolled" | "expired" | "unavailable" };

async function loadEnrollment(challenge: MfaChallenge): Promise<Enrollment> {
  try {
    const response = await accountsApi("/auth/mfa/enroll", { challengeToken: challenge.challengeToken });
    if (response.ok) {
      const { secret, otpauthUri } = await response.json() as { secret: string; otpauthUri: string };
      return { kind: "ready", secret, qrCode: await QRCode.toDataURL(otpauthUri, { width: 264 }) };
    }

    const problem = await response.json().catch(() => ({})) as AccountProblem;
    if (problem.code === "ACCOUNTS_MFA_ALREADY_ENROLLED") return { kind: "enrolled" };
    if (problem.code === "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED") return { kind: "expired" };
  } catch {
    return { kind: "unavailable" };
  }

  return { kind: "unavailable" };
}

export default async function SecondFactorPage() {
  const challenge = await readPendingMfa();
  if (!challenge) redirect("/entrar");

  const enrollment: Enrollment = challenge.enrollmentRequired ? await loadEnrollment(challenge) : { kind: "enrolled" };
  if (enrollment.kind === "expired") redirect("/entrar");

  return (
    <main className="shell">
      <h1>Verificação em duas etapas</h1>
      {enrollment.kind === "unavailable" ? (
        <div className="surface message">
          <p role="alert">Não foi possível carregar o QR code agora.</p>
          <a className="text-action auth-link" href={mfaPath}>Tentar de novo</a>
          <Link className="text-action auth-link" href="/entrar">Voltar para entrar</Link>
        </div>
      ) : (
        <VerifyForm>
          {enrollment.kind === "ready" ? (
            <section className="mfa-setup">
              <h2>Configure seu autenticador</h2>
              <p>Escaneie o QR code com seu aplicativo autenticador e digite o código que ele mostrar.</p>
              <Image className="mfa-qr" src={enrollment.qrCode} alt="QR code da conta no autenticador"
                width={220} height={220} unoptimized />
              <details>
                <summary className="text-action">Digitar a chave no aplicativo</summary>
                <code className="mfa-secret">{enrollment.secret}</code>
              </details>
            </section>
          ) : <p>Digite o código de seis números do seu aplicativo autenticador.</p>}
        </VerifyForm>
      )}
    </main>
  );
}
