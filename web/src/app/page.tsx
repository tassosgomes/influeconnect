import Link from "next/link";

export default function HomePage() {
  return (
    <main className="shell home">
      <h1>Encontre criadores para o seu negócio</h1>
      <p>A InflueConnect aproxima pequenos negócios e criadores de conteúdo.</p>
      <Link className="button" href="/cadastro">Criar minha conta</Link>
    </main>
  );
}
