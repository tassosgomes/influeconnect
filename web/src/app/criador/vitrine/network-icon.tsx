import type { Network } from "./network-fields.mts";

export function NetworkIcon({ network }: { network: Network }) {
  if (network === "instagram") {
    return (
      <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
        <rect x="2" y="2" width="20" height="20" rx="5" />
        <circle cx="12" cy="12" r="4" />
        <circle cx="18" cy="6" r="1" fill="currentColor" stroke="none" />
      </svg>
    );
  }

  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" fill="currentColor">
      <path d="M19.59 6.69a4.83 4.83 0 0 1-3.77-4.25V2h-3.45v13.67a2.9 2.9 0 1 1-2-2.75V9.4a6.34 6.34 0 1 0 5.45 6.27V8.74a8.18 8.18 0 0 0 4.77 1.52V6.82c-.33 0-.67-.04-1-.13Z" />
    </svg>
  );
}
