import { headers as requestHeaders } from "next/headers";

export type CurrentTerms = {
  version: string;
  publishedAt: string;
  url: string;
};

export type AccountProblem = {
  code?: string;
  errors?: Record<string, string[]>;
  missing?: string[];
};

export const termsAcceptanceRequired = "ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED";

export async function accountsApi(
  path: string,
  body?: Record<string, unknown>,
  options?: { accessToken?: string; method?: "POST" | "PUT" | "DELETE"; incomingHeaders?: Headers },
) {
  const apiBase = process.env.API_BASE_URL || "http://localhost:8080";
  const headers = new Headers();
  const incoming = options?.incomingHeaders ?? await requestHeaders();
  const forwardedFor = incoming.get("x-forwarded-for");
  // Caddy sets both headers to the client IP. Next.js can supply X-Forwarded-For on direct connections.
  if (forwardedFor && forwardedFor === incoming.get("x-real-ip")) {
    headers.set("X-Forwarded-For", forwardedFor);
  }
  if (body) {
    headers.set("Content-Type", "application/json");
  }
  if (options?.accessToken) {
    headers.set("Authorization", `Bearer ${options.accessToken}`);
  }

  return fetch(new URL(`/api/v1${path}`, apiBase), {
    cache: "no-store",
    signal: AbortSignal.timeout(10000),
    method: options?.method || (body ? "POST" : "GET"),
    headers,
    body: body ? JSON.stringify(body) : undefined,
  });
}
