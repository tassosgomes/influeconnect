import { randomUUID } from "node:crypto";
import { cookies } from "next/headers";
import { clearSession } from "./current-session";
import { sessionCookieOptions } from "./session-cookie";

export type MfaChallenge = {
  challengeToken: string;
  enrollmentRequired: boolean;
  expiresAt: string;
};

export const mfaPath = "/entrar/segundo-fator";
const cookieName = "influeconnect_pending_mfa";
const legacyCookieName = "influeconnect_mfa";
const legacyCookieOptions = { ...sessionCookieOptions, path: mfaPath };

// Route bundles in the same Next.js process share the challenge created by the login action.
const processState = globalThis as typeof globalThis & {
  influeConnectMfaChallenges?: Map<string, MfaChallenge & { expiryTimer?: NodeJS.Timeout }>;
};
const challenges = processState.influeConnectMfaChallenges ??= new Map();

function removeChallenge(id?: string) {
  if (!id) return;

  clearTimeout(challenges.get(id)?.expiryTimer);
  challenges.delete(id);
}

export async function savePendingMfa(challenge: MfaChallenge) {
  const expiresAt = Date.parse(challenge.expiresAt);
  const remaining = expiresAt - Date.now();
  if (!Number.isFinite(remaining) || remaining <= 0) {
    throw new Error("The second-factor challenge has expired.");
  }

  const id = randomUUID();
  const jar = await cookies();
  await clearSession();
  removeChallenge(jar.get(cookieName)?.value);
  removeChallenge(jar.get(legacyCookieName)?.value);
  const expiryTimer = setTimeout(() => removeChallenge(id), remaining).unref();
  challenges.set(id, { ...challenge, expiryTimer });
  jar.set(cookieName, id, { ...sessionCookieOptions, expires: new Date(expiresAt) });
  jar.set(legacyCookieName, "", { ...legacyCookieOptions, maxAge: 0 });
}

export async function readPendingMfa(): Promise<MfaChallenge | undefined> {
  const jar = await cookies();
  const id = jar.get(cookieName)?.value ?? jar.get(legacyCookieName)?.value;
  const challenge = id ? challenges.get(id) : undefined;
  return challenge && Date.parse(challenge.expiresAt) > Date.now() ? challenge : undefined;
}

export async function clearPendingMfa() {
  const jar = await cookies();
  removeChallenge(jar.get(cookieName)?.value);
  removeChallenge(jar.get(legacyCookieName)?.value);
  jar.set(cookieName, "", { ...sessionCookieOptions, maxAge: 0 });
  jar.set(legacyCookieName, "", { ...legacyCookieOptions, maxAge: 0 });
}
