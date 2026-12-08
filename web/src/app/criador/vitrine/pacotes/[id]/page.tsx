import type { Metadata } from "next";
import { PackagesArea } from "../packages-area";
import { ShowcasePackageForm } from "../showcase-package-form";

export const metadata: Metadata = { title: "Editar pacote" };

export default async function EditShowcasePackagePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <PackagesArea step="Editar pacote" renderShowcase={(showcase) => {
    const item = showcase.packages.find((entry) => entry.id === id.toLowerCase());
    return item
      ? <ShowcasePackageForm networks={showcase.networks} draft={showcase.status === "draft"} item={item} />
      : <><h1>Pacote indisponível</h1><p>Este pacote não está mais disponível na sua vitrine.</p></>;
  }} />;
}
