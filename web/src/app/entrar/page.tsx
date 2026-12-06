import type { Metadata } from "next";
import { connection } from "next/server";
import { GoogleAccess } from "../google-access";
import { getGoogleClientId } from "../google-config";
import { LoginForm } from "./login-form";

export const metadata: Metadata = { title: "Entrar" };

export default async function LoginPage() {
  await connection();
  const clientId = getGoogleClientId();
  const form = <LoginForm />;
  return (
    <main className="shell">
      <h1>Entre na sua conta</h1>
      {clientId ? <GoogleAccess clientId={clientId}>{form}</GoogleAccess> : form}
    </main>
  );
}
