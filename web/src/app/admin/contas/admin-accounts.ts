export const accountsPath = "/admin/contas";
export const accountsApiPath = "/admin/accounts";

export const roleLabels = { advertiser: "Anunciante", creator: "Criador", admin: "Administrador" };
export const statusLabels = { active: "Ativa", suspended: "Suspensa" };
export const actionLabels = { suspend: "Suspensão", reactivate: "Reativação" };

type AccountSummary = {
  id: string;
  role: keyof typeof roleLabels;
  name: string;
  email: string;
  status: keyof typeof statusLabels;
  emailConfirmed: boolean;
  loginMethods: ("password" | "google")[];
  createdAt: string;
};

export type AdminAccountsPageData = {
  data: AccountSummary[];
  pagination: { page: number; size: number; total: number; totalPages: number };
};

export type AdminAccountDetail = AccountSummary & {
  terms: { acceptedVersion: string; acceptedAt: string; currentVersion: string; upToDate: boolean };
  adminActions: {
    action: keyof typeof actionLabels;
    reason: string;
    performedBy: string;
    performedAt: string;
  }[];
};

const dateFormat = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeZone: "America/Fortaleza" });
const dateTimeFormat = new Intl.DateTimeFormat("pt-BR", {
  dateStyle: "short",
  timeStyle: "short",
  timeZone: "America/Fortaleza",
});

export function formatAccountDate(date: string) {
  return dateFormat.format(new Date(date));
}

export function formatAccountDateTime(date: string) {
  return dateTimeFormat.format(new Date(date));
}
