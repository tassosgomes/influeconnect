import type { Metadata } from "next";
import { PackagesArea } from "./packages-area";
import { ShowcasePackageList } from "./showcase-package-list";

export const metadata: Metadata = { title: "Pacotes da vitrine" };

export default function ShowcasePackagesPage() {
  return <PackagesArea renderShowcase={(showcase) => (
    <ShowcasePackageList packages={showcase.packages} status={showcase.status} />
  )} />;
}
