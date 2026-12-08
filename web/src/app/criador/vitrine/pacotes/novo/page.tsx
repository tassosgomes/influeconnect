import type { Metadata } from "next";
import { PackagesArea } from "../packages-area";
import { ShowcasePackageForm } from "../showcase-package-form";

export const metadata: Metadata = { title: "Novo pacote" };

export default function NewShowcasePackagePage() {
  return <PackagesArea step="Novo pacote" renderShowcase={(showcase) => <ShowcasePackageForm networks={showcase.networks} draft={showcase.status === "draft"} />} />;
}
