const contact = "contato@influeconnect.com.br";

export function SuspensionNotice() {
  return <>Sua conta está suspensa. Fale com <a className="text-action" href={`mailto:${contact}`}>{contact}</a>.</>;
}
