import { ShowcasePhoto } from "../../showcase-photo";
import { ages, genders } from "../midia-kit/media-kit";
import { formatFollowers, networkLabels } from "../network-fields.mts";
import { NetworkIcon } from "../network-icon";
import { formatPackagePrice } from "../pacotes/package-price.mts";
import type { ShowcasePreviewContent } from "./preview";
import styles from "./showcase-preview.module.css";

const joinCities = new Intl.ListFormat("pt-BR");

export function ShowcasePreview({ content }: { content: ShowcasePreviewContent }) {
  const { profile, networks, packages, works, audience } = content;
  return (
    <div className={styles.content}>
      {profile && <Profile profile={profile} />}
      {networks && <Networks networks={networks} />}
      {packages && <Packages packages={packages} />}
      {works && <Works works={works} />}
      {audience && <Audience audience={audience} />}
    </div>
  );
}

function Profile({ profile }: { profile: NonNullable<ShowcasePreviewContent["profile"]> }) {
  const { photo, publicName, niches, baseCity, bio } = profile;
  return (
    <div className={styles.profile}>
      {photo && <ShowcasePhoto photo={photo} size={560} />}
      {publicName && <h1>{publicName}</h1>}
      {niches.length > 0 && <p className={styles.niches}>{niches.map(({ name }) => name).join(" · ")}</p>}
      {baseCity && (
        <p className={styles.city}>
          <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
            <path d="M20 10c0 5-8 11-8 11s-8-6-8-11a8 8 0 1 1 16 0Z" />
            <circle cx="12" cy="10" r="2.5" />
          </svg>
          <span>{baseCity.name}, {baseCity.stateCode}</span>
        </p>
      )}
      {bio && <p className={styles.bio}>{bio}</p>}
    </div>
  );
}

function Networks({ networks }: { networks: NonNullable<ShowcasePreviewContent["networks"]> }) {
  return (
    <section className={styles.card}>
      <h2>Redes{networks.size && ` · porte ${networks.size}`}</h2>
      <dl className={styles.rows}>
        {networks.links.map(({ network, declaredFollowers }) => (
          <div className={styles.pair} key={network}>
            <dt>Seguidores no {networkLabels[network]}</dt>
            <dd className={styles.metric}>
              <NetworkIcon network={network} /> <strong>{formatFollowers(declaredFollowers)}</strong>
              <small>declarado</small>
            </dd>
          </div>
        ))}
      </dl>
    </section>
  );
}

function Packages({ packages }: { packages: NonNullable<ShowcasePreviewContent["packages"]> }) {
  return (
    <section className={styles.card}>
      <h2>Pacotes</h2>
      <ul className={styles.rows}>
        {packages.map(({ id, title, priceInCents, description, network }) => (
          <li key={id}>
            <div className={styles.pair}>
              <strong>{title}</strong>
              <strong className={styles.price}>{formatPackagePrice(priceInCents)}<span className="creator-sr-only">, valor de referência</span></strong>
            </div>
            <p className={styles.description}>{description}</p>
            <span className={styles.packageNetwork}><NetworkIcon network={network} /> {networkLabels[network]}</span>
          </li>
        ))}
      </ul>
      <p className={styles.caption}>Valor de referência, combinado direto com o criador.</p>
    </section>
  );
}

function Works({ works }: { works: NonNullable<ShowcasePreviewContent["works"]> }) {
  return (
    <section className={styles.card}>
      <h2>Trabalhos</h2>
      <ul className={`${styles.rows} ${styles.workRows}`}>
        {works.map(({ network, title, url }, index) => (
          <li key={index}>
            <a className={styles.work} href={url} target="_blank" rel="noopener noreferrer nofollow">
              <NetworkIcon network={network} />
              <span><strong>{title}</strong><small>Ver no {networkLabels[network]}</small></span>
              <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M13 5h6v6m0-6-9 9m7-1v5a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1h5" />
              </svg>
            </a>
          </li>
        ))}
      </ul>
    </section>
  );
}

function Audience({ audience }: { audience: NonNullable<ShowcasePreviewContent["audience"]> }) {
  const { ageRanges, predominantGender, municipalities } = audience;
  const details = [
    ["Idade", ageRanges.map((range) => ages[range]).join(" e ")],
    ["Gênero", predominantGender && genders[predominantGender]],
    ["Cidades", joinCities.format(municipalities.map(({ name }) => name))],
  ];
  return (
    <section className={`${styles.card} ${styles.audience}`}>
      <h2>Público</h2>
      <dl className={styles.rows}>
        {details.map(([label, value]) => value && (
          <div className={styles.pair} key={label}><dt>{label}</dt><dd>{value}</dd></div>
        ))}
      </dl>
      <p className={styles.caption}>Informado pelo criador.</p>
    </section>
  );
}
