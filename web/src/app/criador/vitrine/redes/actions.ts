"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import { getMyShowcase, positioningPath, readShowcaseProblem, showcasePath, showcaseResource, welcomePath, type Showcase } from "../../showcase-api";
import { previewPath } from "../../showcase-paths";
import { largestNetwork, networkLabels, networks, parseFollowers, type Network, type NetworkFieldErrors } from "../network-fields.mts";

export type NetworksFormState = {
  saved?: Showcase;
  revision: number;
  error?: { message: string; fields?: NetworkFieldErrors };
  decision?: { type: "minimum" } | { type: "pause"; network: Network; declaredFollowers: number };
};

export async function saveShowcaseNetworks(
  previous: NetworksFormState, form: FormData,
): Promise<NetworksFormState> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const entries = networks.filter((network) => form.has(`${network}.handle`)).map((network) => ({
    network,
    handle: String(form.get(`${network}.handle`) ?? ""),
    declaredFollowers: parseFollowers(String(form.get(`${network}.declaredFollowers`) ?? "")),
  }));

  const fields: NetworkFieldErrors = {};
  for (const { network, handle, declaredFollowers } of entries) {
    const errors: NetworkFieldErrors[typeof network] = {};
    if (!handle.trim()) errors.handle = ["Informe seu @ ou o endereço do perfil."];
    if (declaredFollowers === null) errors.declaredFollowers = ["Informe um número inteiro de 0 a 1 bilhão."];
    if (Object.keys(errors).length > 0) fields[network] = errors;
  }

  function fail(message: string, fields?: NetworkFieldErrors): NetworksFormState {
    return { saved: previous.saved, revision: previous.revision, error: { message, fields } };
  }

  const checkFields = "Confira os campos indicados e tente novamente.";
  if (Object.keys(fields).length > 0) return fail(checkFields, fields);

  const unavailable = "Não foi possível salvar suas redes. Tente novamente.";
  const response = await accountsApi(`${showcaseResource}/networks`, {
    networks: entries,
    confirmPause: form.get("confirmPause") === "true",
  }, {
    method: "PUT",
    accessToken: session.accessToken,
  }).catch(() => null);

  if (!response) return fail(unavailable);
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }

  if (response.ok) {
    const saved = await response.json().catch(() => null) as Showcase | null;
    if (!saved) return fail(unavailable);
    revalidatePath(showcasePath);
    revalidatePath(previewPath);

    if (saved.status !== "draft") redirect(showcasePath);
    if (form.get("continue") === "true" && saved.followersInRange) redirect(positioningPath);
    return { saved, revision: previous.revision + 1 };
  }

  const problem = await readShowcaseProblem(response);
  switch (problem?.code) {
    case "CREATORS_SHOWCASE_NOT_FOUND":
      redirect(welcomePath);
    case "CREATORS_HANDLE_INVALID":
    case "CREATORS_VALIDATION_ERROR":
      entries.forEach(({ network }, index) => {
        fields[network] = {
          handle: problem.errors?.[`networks[${index}].handle`],
          declaredFollowers: problem.errors?.[`networks[${index}].declaredFollowers`],
        };
      });
      return fail(checkFields, fields);
    case "CREATORS_NETWORK_IN_USE": {
      const latest = await getMyShowcase(session);
      if (latest.kind === "found") {
        const removed = latest.showcase.packages.filter(({ network }) => !entries.some((entry) => entry.network === network));
        if (removed.length > 0) {
          const names = new Intl.ListFormat("pt-BR").format(removed.map(({ title, network }) => `"${title}" (${networkLabels[network]})`));
          return fail(`Mude a rede ou exclua os pacotes antes de remover a rede: ${names}.`);
        }
      }
      return fail("Mude a rede ou exclua os pacotes ligados a ela antes de remover.");
    }
    case "CREATORS_NETWORK_DUPLICATED":
      return fail("Vincule apenas uma conta de cada rede.");
    case "CREATORS_PUBLISHED_MINIMUM_REQUIRED":
      return { saved: previous.saved, revision: previous.revision, decision: { type: "minimum" } };
    case "CREATORS_PAUSE_CONFIRMATION_REQUIRED": {
      const largest = largestNetwork(entries.flatMap(({ network, declaredFollowers }) =>
        declaredFollowers === null ? [] : [{ network, declaredFollowers }]));
      return largest
        ? { saved: previous.saved, revision: previous.revision, decision: { type: "pause", ...largest } }
        : fail(unavailable);
    }
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return fail("Sua conta está suspensa. Fale com contato@influeconnect.com.br.");
    case "CREATORS_FORBIDDEN":
      return fail("Apenas contas de criador podem editar a vitrine.");
    default:
      return fail(unavailable);
  }
}
