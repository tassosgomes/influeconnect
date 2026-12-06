"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import { loadMunicipalities, saveAdvertiserProfile } from "./actions";
import type { AdvertiserProfile, AdvertiserSegment, RegionOption, RegionScope } from "./advertiser-profile";

type MunicipalityCatalog = { stateCode: string; data: RegionOption[] | null };

type ProfileFormProps = {
  profile?: AdvertiserProfile | null;
  segments: AdvertiserSegment[];
  states: RegionOption[];
  initialMunicipalities: MunicipalityCatalog | null;
};

export function AdvertiserProfileForm({ profile, segments, states, initialMunicipalities }: ProfileFormProps) {
  const initialRegion = profile?.targetRegion;
  const [segmentId, setSegmentId] = useState(profile?.segment.id ?? "");
  const [scope, setScope] = useState<RegionScope>(initialRegion?.scope ?? "national");
  const [stateCode, setStateCode] = useState(initialRegion?.stateCode ?? "");
  const [municipalityCode, setMunicipalityCode] = useState(initialRegion?.municipalityCode ?? "");
  const [municipalities, setMunicipalities] = useState(initialMunicipalities);
  const [result, submit, saving] = useActionState(saveAdvertiserProfile, { kind: "idle" });
  const feedback = useRef<HTMLDivElement>(null);
  const municipalityState = scope === "municipality" ? stateCode : "";
  const loadedState = municipalities?.stateCode;
  const currentCatalog = loadedState === municipalityState ? municipalities : null;
  const loadingMunicipalities = Boolean(municipalityState && !currentCatalog);
  const municipalityError = Boolean(currentCatalog && !currentCatalog.data);

  useEffect(() => {
    if (!municipalityState || municipalityState === loadedState) return;

    let ignore = false;
    loadMunicipalities(municipalityState).catch(() => null).then((data) => {
      if (!ignore) setMunicipalities({ stateCode: municipalityState, data });
    });

    return () => { ignore = true; };
  }, [municipalityState, loadedState]);

  useEffect(() => {
    if (result.kind === "error") feedback.current?.focus();
  }, [result]);

  const saved = result.kind === "saved" ? result.profile : profile;
  const validSegment = segments.some((segment) => segment.id === segmentId);
  const validMunicipality = currentCatalog?.data?.some((municipality) => municipality.code === municipalityCode);

  return (
    <form action={submit} aria-busy={saving}>
      <div className="surface registration-fields">
        {saved && (
          <p className="notice" role="status">
            {result.kind === "saved" ? "Perfil salvo. " : ""}
            Região alvo salva: <strong>{saved.targetRegion.label}</strong>
          </p>
        )}
        {result.kind === "error" && (
          <div className="error-summary" role="alert" tabIndex={-1} ref={feedback}>{result.message}</div>
        )}

        <label className="field">
          Segmento
          <select name="segmentId" value={segmentId} onChange={(event) => setSegmentId(event.target.value)}
            required disabled={saving}>
            <option value="" disabled>Selecione seu segmento</option>
            {!validSegment && saved?.segment.id === segmentId && (
              <option value={segmentId} disabled>{saved.segment.name} (indisponível)</option>
            )}
            {segments.map((segment) => <option key={segment.id} value={segment.id}>{segment.name}</option>)}
          </select>
        </label>

        <label className="field">
          Região alvo
          <select name="scope" value={scope} required disabled={saving} onChange={(event) => {
            const nextScope = event.target.value as RegionScope;
            setScope(nextScope);
            if (nextScope === "national") setStateCode("");
            if (nextScope !== "municipality") setMunicipalityCode("");
          }}>
            <option value="national">Nacional</option>
            <option value="state">Uma UF</option>
            <option value="municipality">Um município</option>
          </select>
        </label>

        {scope !== "national" && (
          <label className="field">
            UF
            <select name="stateCode" value={stateCode} required disabled={saving} onChange={(event) => {
              setStateCode(event.target.value);
              setMunicipalityCode("");
            }}>
              <option value="" disabled>Selecione a UF</option>
              {states.map((state) => <option key={state.code} value={state.code}>{state.name}</option>)}
            </select>
          </label>
        )}

        {scope === "municipality" && (
          <label className="field">
            Município
            <select name="municipalityCode" value={municipalityCode} required
              disabled={saving || !currentCatalog?.data?.length}
              onChange={(event) => setMunicipalityCode(event.target.value)}>
              <option value="" disabled>Selecione o município</option>
              {currentCatalog?.data?.map((municipality) => (
                <option key={municipality.code} value={municipality.code}>{municipality.name}</option>
              ))}
            </select>
          </label>
        )}
        {loadingMunicipalities && <p className="field-help" role="status">Carregando municípios…</p>}
        {municipalityError && (
          <div className="error-summary" role="alert">
            Não foi possível carregar os municípios.
            {" "}<button type="button" className="text-action auth-link" onClick={() => setMunicipalities(null)}>
              Tentar novamente
            </button>
          </div>
        )}
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={
          saving || !validSegment || (scope !== "national" && !stateCode) || (scope === "municipality" && !validMunicipality)
        }>{saving ? "Salvando…" : "Salvar perfil"}</button>
      </div>
    </form>
  );
}
