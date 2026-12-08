export const networks = ["instagram", "tiktok"] as const;
export type Network = (typeof networks)[number];
export type NetworkField = "handle" | "declaredFollowers";
export type NetworkFieldErrors = Partial<Record<Network, Partial<Record<NetworkField, string[]>>>>;

export const networkLabels = { instagram: "Instagram", tiktok: "TikTok" } as const;

const followerFormat = new Intl.NumberFormat("pt-BR", { minimumFractionDigits: 0 });

export function formatFollowers(followers: number) {
  return followerFormat.format(followers);
}

export function largestNetwork<T extends { declaredFollowers: number }>(entries: readonly T[]) {
  return entries.reduce<T | undefined>(
    (largest, entry) => !largest || entry.declaredFollowers > largest.declaredFollowers ? entry : largest, undefined);
}

export function followerRangeIssue(followers: number) {
  if (followers < 1_000) return "below";
  if (followers > 100_000) return "above";
}

export function parseFollowers(value: string) {
  const input = value.trim();
  if (!/^\d+$|^\d{1,3}(?:\.\d{3})+$/.test(input)) return null;

  const number = Number(input.replaceAll(".", ""));
  return number <= 1_000_000_000 ? number : null;
}
