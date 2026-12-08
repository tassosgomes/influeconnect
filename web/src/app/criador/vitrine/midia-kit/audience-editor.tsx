import { useState } from "react";
import type { RegionOption } from "../../../region-options";
import { useMunicipalities } from "../../../use-municipalities";
import { ages, genders, maxAges, maxCities, type Audience, type City } from "./media-kit";
import styles from "./media-kit.module.css";

export function AudienceEditor({ draft, onChange, states, pending }: {
  draft: Audience;
  onChange: (audience: Audience) => void;
  states: RegionOption[] | null;
  pending: boolean;
}) {
  const [stateCode, setStateCode] = useState("");
  const cities = useMunicipalities(stateCode, null);

  function toggleAge(age: keyof typeof ages) {
    const ageRanges = draft.ageRanges.includes(age) ? draft.ageRanges.filter(value => value !== age)
      : [...draft.ageRanges, age];
    onChange({ ...draft, ageRanges });
  }

  function addCity(code: string) {
    const city = cities.data?.find(item => item.code === code);
    if (city && draft.municipalities.length < maxCities && !draft.municipalities.some(item => item.code === city.code)) {
      onChange({ ...draft, municipalities: [...draft.municipalities, { ...city, stateCode }] });
    }
  }

  return (
    <div className={styles.audienceFields}>
      <fieldset>
        <legend>Idade, até duas faixas</legend>
        <div className={styles.chips}>
          {(Object.keys(ages) as (keyof typeof ages)[]).map(age => {
            const selected = draft.ageRanges.includes(age);
            return <label className={styles.age} key={age}>
              <input type="checkbox" checked={selected}
                disabled={pending || (!selected && draft.ageRanges.length === maxAges)} onChange={() => toggleAge(age)} />
              <span>{selected && <i aria-hidden="true" />}{ages[age]}</span>
            </label>;
          })}
        </div>
      </fieldset>

      <label className={styles.field}>
        Gênero predominante
        <select value={draft.predominantGender ?? ""} disabled={pending}
          onChange={event => onChange({ ...draft, predominantGender: (event.target.value || null) as Audience["predominantGender"] })}>
          <option value="">Não informado</option>
          {Object.entries(genders).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
        </select>
      </label>

      <div className={styles.field}>
        <span id="media-kit-city-label">Cidades, até três</span>
        <details className={styles.cities}>
          <summary aria-labelledby="media-kit-city-label media-kit-city-value">
            <span id="media-kit-city-value">{draft.municipalities.map(city => city.name).join(", ") || "Escolher cidades"}</span>
          </summary>
          <div className={styles.cityFields}>
            {draft.municipalities.length > 0 && <ul className={styles.chips} aria-label="Cidades escolhidas">
              {draft.municipalities.map((city: City) => <li key={city.code}>
                <button type="button" disabled={pending} aria-label={`Remover ${city.name}, ${city.stateCode}`}
                  onClick={() => onChange({ ...draft, municipalities: draft.municipalities.filter(item => item.code !== city.code) })}>
                  {city.name}, {city.stateCode} <span aria-hidden="true" className={styles.removeCity}>×</span>
                </button>
              </li>)}
            </ul>}
            {draft.municipalities.length < maxCities && (states ? <>
              <label className={styles.field}>
                Estado
                <select value={stateCode} disabled={pending} onChange={event => setStateCode(event.target.value)}>
                  <option value="">Escolher estado</option>
                  {states.map(state => <option key={state.code} value={state.code}>{state.name}</option>)}
                </select>
              </label>
              {stateCode && <label className={styles.field}>
                Cidade
                <select value="" disabled={pending || !cities.data} onChange={event => addCity(event.target.value)}>
                  <option value="">{cities.loading ? "Carregando cidades…" : "Escolher cidade"}</option>
                  {cities.data?.map(city => <option key={city.code} value={city.code}
                    disabled={draft.municipalities.some(item => item.code === city.code)}>{city.name}</option>)}
                </select>
              </label>}
              {cities.error && <p role="alert">Não foi possível carregar as cidades.{" "}
                <button className={styles.retry} type="button" onClick={cities.retry}>Tentar novamente</button>
              </p>}
            </> : <p role="alert">Não foi possível carregar os estados. Recarregue a página para tentar novamente.</p>)}
          </div>
        </details>
      </div>
      <p className={styles.hint}>Aparece como informado por você.</p>
    </div>
  );
}
