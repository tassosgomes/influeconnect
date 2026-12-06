import { createCipheriv, createDecipheriv, randomBytes } from "node:crypto";

export type Session = {
  tokenType: "Bearer";
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
};

export const sessionCookieName = "influeconnect_session";
const ivLength = 12;
const tagLength = 16;
const associatedData = Buffer.from("influeconnect_session:v1");

export const sessionCookieOptions = {
  httpOnly: true,
  secure: process.env.NODE_ENV !== "development",
  sameSite: "lax",
  path: "/",
} as const;

function key() {
  const secret = Buffer.from(process.env.SESSION_SECRET ?? "", "base64");
  if (secret.length !== 32) {
    throw new Error("SESSION_SECRET must contain a 32-byte, base64-encoded key.");
  }
  return secret;
}

export function sealSession(session: Session) {
  const iv = randomBytes(ivLength);
  const cipher = createCipheriv("aes-256-gcm", key(), iv);
  cipher.setAAD(associatedData);
  const ciphertext = Buffer.concat([cipher.update(JSON.stringify(session), "utf8"), cipher.final()]);
  return Buffer.concat([iv, cipher.getAuthTag(), ciphertext]).toString("base64url");
}

export function openSession(value?: string): Session | null {
  if (!value) {
    return null;
  }

  try {
    const data = Buffer.from(value, "base64url");
    const tagEnd = ivLength + tagLength;
    if (data.length < tagEnd) return null;

    const decipher = createDecipheriv("aes-256-gcm", key(), data.subarray(0, ivLength), { authTagLength: tagLength });
    decipher.setAAD(associatedData);
    decipher.setAuthTag(data.subarray(ivLength, tagEnd));
    const decoded = Buffer.concat([decipher.update(data.subarray(tagEnd)), decipher.final()]);
    const session = JSON.parse(decoded.toString("utf8")) as Session;
    return Date.parse(session.refreshTokenExpiresAt) > Date.now() ? session : null;
  } catch {
    return null;
  }
}

export function sessionNeedsRefresh(session: Session) {
  const refreshLeadTime = 60_000;
  return Date.parse(session.accessTokenExpiresAt) <= Date.now() + refreshLeadTime;
}
