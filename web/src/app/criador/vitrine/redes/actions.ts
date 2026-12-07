"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import { positioningPath, readShowcaseProblem, showcasePath, showcaseResource, welcomePath, type Showcase } from "../../showcase-api";
import { networks, parseFollowers, type NetworkFieldErrors } from "../network-fields.mts";

export type NetworksFormState = {
  saved?: Showcase;
  revision: number;
  error?: { message: string; fields?: NetworkFieldErrors };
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
    return { ...previous, error: { message, fields } };
  }

  const checkFields = "Confira os campos indicados e tente novamente.";
  if (Object.keys(fields).length > 0) return fail(checkFields, fields);

  const unavailable = "Não foi possível salvar suas redes. Tente novamente.";
  const response = await accountsApi(`${showcaseResource}/networks`, { networks: entries }, {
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
    case "CREATORS_NETWORK_DUPLICATED":
      return fail("Vincule apenas uma conta de cada rede.");
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return fail("Sua conta está suspensa. Fale com contato@influeconnect.com.br.");
    case "CREATORS_FORBIDDEN":
      return fail("Apenas contas de criador podem editar a vitrine.");
    default:
      return fail(unavailable);
  }
}
