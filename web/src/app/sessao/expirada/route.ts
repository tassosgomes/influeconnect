import { NextResponse, type NextRequest } from "next/server";
import { clearSession, readSession, sessionFingerprint } from "../../current-session";

export async function GET(request: NextRequest) {
  const headers = { "Cache-Control": "private, no-store", "Referrer-Policy": "no-referrer" };
  // A document navigation reloads the shared layout after the cookie is cleared.
  if (request.headers.get("RSC") === "1") {
    return new NextResponse(null, { status: 204, headers });
  }

  const session = await readSession();
  if (session && request.nextUrl.searchParams.get("session") === sessionFingerprint(session)) {
    await clearSession();
  }

  return new NextResponse(null, { status: 303, headers: { ...headers, Location: "/entrar" } });
}
