import { accountsApi } from "./accounts-api";
import type { Session } from "./session-cookie";

const inFlight = new Map<string, Promise<Session | null>>();

export async function refreshSession(refreshToken: string): Promise<Session | null> {
  const pending = inFlight.get(refreshToken);
  if (pending) {
    return pending;
  }

  const refresh = requestRefresh(refreshToken);
  inFlight.set(refreshToken, refresh);
  try {
    return await refresh;
  } finally {
    inFlight.delete(refreshToken);
  }
}

async function requestRefresh(refreshToken: string): Promise<Session | null> {
  try {
    const response = await accountsApi("/auth/refresh", { refreshToken });
    return response.ok ? await response.json() as Session : null;
  } catch {
    return null;
  }
}
