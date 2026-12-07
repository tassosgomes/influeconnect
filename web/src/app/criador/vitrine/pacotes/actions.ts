"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi, type AccountProblem } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import { getMyShowcase, networksPath, packagesPath, readShowcaseProblem, showcasePath, showcaseResource, welcomePath } from "../../showcase-api";
import { parsePackagePrice } from "./package-price.mts";

const resource = `${showcaseResource}/packages`;
const unavailable = "Não foi possível salvar a alteração. Tente novamente.";
const packageIdPattern = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

export type PackageFormState = { error?: string; fields?: Record<string, string[]> };
export type PackageActionState = { error?: string; publishedMinimum?: true; updated?: "pause" | "reactivate" | "delete" };

export async function saveShowcasePackage(id: string | null, _previous: PackageFormState, form: FormData): Promise<PackageFormState> {
  if (id !== null && !packageIdPattern.test(id)) return { error: "Este pacote não está mais disponível." };

  const priceInCents = parsePackagePrice(String(form.get("price") ?? ""));
  if (priceInCents === null) {
    return { fields: { priceInCents: ["Informe um valor maior que zero. É uma referência, você combina o final."] } };
  }

  const problem = await sendPackageRequest(id ? `${resource}/${id}` : resource, id ? "PUT" : "POST", {
    title: String(form.get("title") ?? ""),
    network: String(form.get("network") ?? ""),
    description: String(form.get("description") ?? ""),
    priceInCents,
  });

  if (problem) return { error: packageError(problem), fields: problem.errors };
  const session = await readSession();
  if (!session) redirect("/entrar");
  const current = await getMyShowcase(session);
  redirect(current.kind === "found" && current.showcase.status !== "draft" ? showcasePath : packagesPath);
}

export async function changeShowcasePackage(_previous: PackageActionState, form: FormData): Promise<PackageActionState> {
  const id = String(form.get("packageId") ?? "");
  const operation = form.get("operation");
  if (!packageIdPattern.test(id) || (operation !== "pause" && operation !== "reactivate" && operation !== "delete")) {
    return { error: unavailable };
  }

  const path = `${resource}/${id}`;
  const problem = operation === "delete"
    ? await sendPackageRequest(path, "DELETE")
    : await sendPackageRequest(`${path}/${operation}`, "POST");

  if (problem?.code === "CREATORS_PUBLISHED_MINIMUM_REQUIRED") return { publishedMinimum: true };
  return problem ? { error: packageError(problem) } : { updated: operation };
}

async function sendPackageRequest(path: string, method: "POST" | "PUT" | "DELETE", body?: Record<string, unknown>) {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi(path, body, { method, accessToken: session.accessToken }).catch(() => null);
  if (response?.status === 401) {
    await clearSession();
    redirect("/entrar");
  }

  if (response?.ok) {
    revalidatePath(showcasePath);
    revalidatePath(packagesPath);
    revalidatePath(networksPath);
    return null;
  }

  const problem = response ? await readShowcaseProblem(response) : null;
  if (problem?.code === "CREATORS_SHOWCASE_NOT_FOUND") redirect(welcomePath);
  return problem ?? {};
}

function packageError(problem: AccountProblem) {
  switch (problem.code) {
    case "CREATORS_VALIDATION_ERROR": return "Confira os campos indicados e tente novamente.";
    case "CREATORS_CONTACT_INFO_NOT_ALLOWED": return "Remova os dados de contato indicados.";
    case "CREATORS_PACKAGE_NETWORK_NOT_LINKED": return "Escolha uma rede vinculada à sua vitrine.";
    case "CREATORS_PACKAGE_LIMIT_REACHED": return "Você chegou ao limite de 10 pacotes, incluindo os pausados. Edite ou exclua um pacote para liberar espaço.";
    case "CREATORS_PACKAGE_NOT_FOUND": return "Este pacote não está mais disponível.";
    case "ACCOUNTS_ACCOUNT_SUSPENDED": return "Sua conta está suspensa. Fale com contato@influeconnect.com.br.";
    default: return unavailable;
  }
}
