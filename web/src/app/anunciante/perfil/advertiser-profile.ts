export type RegionScope = "national" | "state" | "municipality";

export type AdvertiserSegment = { id: string; name: string };
export type RegionOption = { code: string; name: string };

export type AdvertiserProfile = {
  segment: AdvertiserSegment;
  targetRegion: {
    scope: RegionScope;
    stateCode?: string;
    municipalityCode?: string;
    label: string;
  };
};
