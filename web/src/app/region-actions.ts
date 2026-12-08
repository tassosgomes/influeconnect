"use server";

import { loadCatalog } from "./catalog";
import type { RegionOption } from "./region-options";

export async function loadMunicipalities(stateCode: string) {
  return typeof stateCode === "string" && /^[A-Z]{2}$/.test(stateCode)
    ? loadCatalog<RegionOption>(`/regions/states/${stateCode}/municipalities`)
    : null;
}
