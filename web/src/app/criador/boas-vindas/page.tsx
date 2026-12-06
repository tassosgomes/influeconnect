import type { Metadata } from "next";
import { AccountArea } from "../../account-area";

export const metadata: Metadata = { title: "Boas-vindas" };

export default function CreatorWelcomePage() {
  return <AccountArea role="creator" />;
}
