import { accountsApi } from "./accounts-api";
import type { Session } from "./session-cookie";

const inFlight = new Map<string, Promise<Session | null>>();

export async function refreshSession(refreshToken: string, incomingHeaders?: Headers): Promise<Session | null> {
  const pending = inFlight.get(refreshToken);
  if (pending) {
    return pending;
  }

  const refresh = requestRefresh(refreshToken, incomingHeaders);
  inFlight.set(refreshToken, refresh);
  try {
    return await refresh;
  } finally {
    inFlight.delete(refreshToken);
  }
}

async function requestRefresh(refreshToken: string, incomingHeaders?: Headers): Promise<Session | null> {
  try {
    const response = await accountsApi("/auth/refresh", { refreshToken }, { incomingHeaders });
    return response.ok ? await response.json() as Session : null;
  } catch {
    return null;
  }
}
