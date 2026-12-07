const maximumPriceInCents = 100_000_000;
const groupedPrice = /^(?:R\$\s*)?(\d+|\d{1,3}(?:\.\d{3})+)(?:,(\d{1,2}))?$/;
const currency = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

export function parsePackagePrice(value: string) {
  const match = groupedPrice.exec(value.trim());
  if (!match) return null;

  const reais = Number(match[1].replaceAll(".", ""));
  const cents = reais * 100 + Number((match[2] ?? "").padEnd(2, "0"));
  return cents > 0 && cents <= maximumPriceInCents ? cents : null;
}

export function formatPackagePrice(cents: number) {
  const fullPrice = currency.format(cents / 100);
  return cents % 100 === 0 ? fullPrice.slice(0, -3) : fullPrice;
}
