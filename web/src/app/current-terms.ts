import { accountsApi, type CurrentTerms } from "./accounts-api";

export async function getCurrentTerms(): Promise<CurrentTerms | null> {
  try {
    const response = await accountsApi("/terms/current");
    return response.ok ? await response.json() as CurrentTerms : null;
  } catch {
    return null;
  }
}
