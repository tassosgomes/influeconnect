"use client";

import { useEffect, useState } from "react";
import { loadMunicipalities } from "./region-actions";
import type { MunicipalityCatalog } from "./region-options";

export function useMunicipalities(stateCode: string, initialCatalog: MunicipalityCatalog | null) {
  const [catalog, setCatalog] = useState(initialCatalog);
  const loadedState = catalog?.stateCode;
  const currentCatalog = loadedState === stateCode ? catalog : null;

  useEffect(() => {
    if (!stateCode || stateCode === loadedState) return;

    let ignore = false;
    loadMunicipalities(stateCode)
      .then((data) => {
        if (!ignore) setCatalog({ stateCode, data });
      })
      .catch(() => {
        if (!ignore) setCatalog({ stateCode, data: null });
      });

    return () => { ignore = true; };
  }, [stateCode, loadedState]);

  return {
    data: currentCatalog?.data,
    loading: Boolean(stateCode && !currentCatalog),
    error: Boolean(currentCatalog && !currentCatalog.data),
    retry: () => setCatalog(null),
  };
}
