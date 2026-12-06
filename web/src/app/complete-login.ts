import { accountDestination, getCurrentAccount, saveSession, type CurrentAccount } from "./current-session";
import { mfaPath, savePendingMfa, type MfaChallenge } from "./pending-mfa";
import type { Session } from "./session-cookie";

type CompletedLogin =
  | { kind: "accountProblem"; response: Response }
  | { kind: "destination"; destination: string };

export async function completeLogin(response: Response): Promise<CompletedLogin> {
  const result = await response.json() as
    { type: "mfaChallenge"; mfaChallenge: MfaChallenge } | { type: "session"; session: Session };
  if (result.type === "mfaChallenge") {
    await savePendingMfa(result.mfaChallenge);
    return { kind: "destination", destination: mfaPath };
  }

  return completeSession(result.session);
}

export async function completeSession(session: Session): Promise<CompletedLogin> {
  const accountResponse = await getCurrentAccount(session.accessToken);
  if (!accountResponse.ok) {
    return { kind: "accountProblem", response: accountResponse };
  }

  const account = await accountResponse.json() as CurrentAccount;
  await saveSession(session);
  return { kind: "destination", destination: accountDestination(account) };
}
