import "server-only";

import { accountsApi } from "../../accounts-api";

export async function loadCatalog<T>(path: string): Promise<T[] | null> {
  try {
    const response = await accountsApi(path);
    if (!response.ok) return null;

    const { data } = await response.json() as { data: T[] };
    return data;
  } catch {
    return null;
  }
}
