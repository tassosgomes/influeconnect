export type CurrentTerms = {
  version: string;
  publishedAt: string;
  url: string;
};

export type AccountProblem = {
  code?: string;
  errors?: Record<string, string[]>;
};

export const termsAcceptanceRequired = "ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED";

export async function accountsApi(
  path: string,
  body?: Record<string, unknown>,
  options?: { accessToken?: string; method?: "POST" | "PUT" },
) {
  const apiBase = process.env.API_BASE_URL || "http://localhost:8080";
  const headers = new Headers();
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
