import type { Metadata } from "next";
import { RequestPasswordResetForm } from "./request-password-reset-form";

export const metadata: Metadata = { title: "Recuperar senha" };

export default function ForgotPasswordPage() {
  return (
    <main className="shell">
      <h1>Recupere sua senha</h1>
      <RequestPasswordResetForm />
    </main>
  );
}
