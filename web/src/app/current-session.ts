import { createHash } from "node:crypto";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { cache } from "react";
import type { AdvertiserProfile } from "./anunciante/perfil/advertiser-profile";
import { accountsApi } from "./accounts-api";
import { openSession, sealSession, sessionCookieName, sessionCookieOptions, type Session } from "./session-cookie";

export type CurrentAccount = {
  id: string;
  role: "advertiser" | "creator" | "admin";
  name: string;
  email: string;
  emailConfirmed: boolean;
  terms: { upToDate: boolean };
  advertiserProfile?: AdvertiserProfile | null;
};

export const termsAcceptancePath = "/termos/aceitar";

export const readSession = cache(async () => openSession((await cookies()).get(sessionCookieName)?.value));

export async function saveSession(session: Session) {
  (await cookies()).set(sessionCookieName, sealSession(session), {
    ...sessionCookieOptions,
    expires: new Date(session.refreshTokenExpiresAt),
  });
}

export async function clearSession() {
  (await cookies()).set(sessionCookieName, "", { ...sessionCookieOptions, maxAge: 0 });
}

export function sessionFingerprint(session: Session) {
  return createHash("sha256").update(session.accessToken).digest("base64url");
}

export function redirectExpiredSession(session: Session): never {
  // Server Components need a Route Handler to expire the rejected session cookie.
  redirect(`/sessao/expirada?session=${sessionFingerprint(session)}`);
}

export async function getCurrentAccount(accessToken: string) {
  return accountsApi("/accounts/me", undefined, { accessToken });
}

export function accountDestination(account: CurrentAccount) {
  if (!account.terms.upToDate) return termsAcceptancePath;

  switch (account.role) {
    case "advertiser": return "/anunciante/perfil";
    case "creator": return "/criador/boas-vindas";
    case "admin": return "/admin/contas";
  }
}
