import type { Metadata } from "next";
import { LoginForm } from "./login-form";

export const metadata: Metadata = { title: "Entrar" };

export default function LoginPage() {
  return (
    <main className="shell">
      <h1>Entre na sua conta</h1>
      <LoginForm />
    </main>
  );
}
