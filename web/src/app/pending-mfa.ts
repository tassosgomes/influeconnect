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
const cookieName = "influeconnect_mfa";
const cookieOptions = { ...sessionCookieOptions, path: mfaPath };

// Route bundles in the same Next.js process share the challenge created by the login action.
const processState = globalThis as typeof globalThis & {
  influeConnectMfaChallenges?: Map<string, MfaChallenge>;
};
const challenges = processState.influeConnectMfaChallenges ??= new Map();

export async function savePendingMfa(challenge: MfaChallenge) {
  const expiresAt = Date.parse(challenge.expiresAt);
  const remaining = expiresAt - Date.now();
  if (!Number.isFinite(remaining) || remaining <= 0) {
    throw new Error("The second-factor challenge has expired.");
  }

  const id = randomUUID();
  const jar = await cookies();
  await clearSession();
  challenges.set(id, challenge);
  setTimeout(() => challenges.delete(id), remaining).unref();
  jar.set(cookieName, id, { ...cookieOptions, expires: new Date(expiresAt) });
}

export async function readPendingMfa() {
  const id = (await cookies()).get(cookieName)?.value;
  const challenge = id && challenges.get(id);
  return challenge && Date.parse(challenge.expiresAt) > Date.now() ? challenge : undefined;
}

export async function clearPendingMfa() {
  const jar = await cookies();
  const id = jar.get(cookieName)?.value;
  if (id) challenges.delete(id);
  jar.set(cookieName, "", { ...cookieOptions, maxAge: 0 });
}
