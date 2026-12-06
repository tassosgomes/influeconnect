import type { Metadata } from "next";
import { InvalidResetLink, ResetPasswordForm } from "./reset-password-form";

export const metadata: Metadata = { title: "Redefinir senha", robots: { index: false } };

export default async function ResetPasswordPage({
  searchParams,
}: {
  searchParams: Promise<{ token?: string | string[] }>;
}) {
  const { token } = await searchParams;
  return (
    <main className="shell">
      <h1>Redefina sua senha</h1>
      {typeof token === "string" && token.trim() && token.length <= 256
        ? <ResetPasswordForm token={token} />
        : <div className="surface message"><InvalidResetLink /></div>}
    </main>
  );
}
