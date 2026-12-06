import { accountDestination, getCurrentAccount, saveSession, type CurrentAccount } from "./current-session";
import type { Session } from "./session-cookie";

export const mfaRequired = "O acesso de administrador exige a verificação em duas etapas.";

type CompletedLogin =
  | { kind: "mfa" }
  | { kind: "accountProblem"; response: Response }
  | { kind: "session"; destination: string };

export async function completeLogin(response: Response): Promise<CompletedLogin> {
  const result = await response.json() as { type: "mfaChallenge" } | { type: "session"; session: Session };
  if (result.type === "mfaChallenge") {
    return { kind: "mfa" };
  }

  const accountResponse = await getCurrentAccount(result.session.accessToken);
  if (!accountResponse.ok) {
    return { kind: "accountProblem", response: accountResponse };
  }

  const account = await accountResponse.json() as CurrentAccount;
  await saveSession(result.session);
  return { kind: "session", destination: accountDestination(account) };
}
