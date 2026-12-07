import type { RegionOption } from "../../../region-options";
import type { Network } from "../network-fields.mts";

export const maxWorks = 6;
export const maxAges = 2;
export const maxCities = 3;

export const ages = {
  "13-17": "13–17", "18-24": "18–24", "25-34": "25–34",
  "35-44": "35–44", "45-54": "45–54", "55+": "55 ou mais",
} as const;
export const genders = {
  women: "Maioria mulheres", men: "Maioria homens", balanced: "Equilibrado",
} as const;

export type WorkInput = { title: string; url: string };
export type Work = WorkInput & { network: Network };
export type City = RegionOption & { stateCode: string };
export type Audience = {
  ageRanges: (keyof typeof ages)[];
  predominantGender: keyof typeof genders | null;
  municipalities: City[];
};
export type MediaKit = { works: Work[]; audience: Audience | null };

export const emptyAudience: Audience = { ageRanges: [], predominantGender: null, municipalities: [] };
