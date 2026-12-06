import { NextResponse, type NextRequest } from "next/server";
import { accountsApi } from "./app/accounts-api";
import { termsAcceptancePath, type CurrentAccount } from "./app/current-session";
import { refreshSession } from "./app/refresh-session";
import {
  openSession, sealSession, sessionCookieName, sessionCookieOptions, sessionNeedsRefresh,
} from "./app/session-cookie";

export async function proxy(request: NextRequest) {
  const value = request.cookies.get(sessionCookieName)?.value;
  const session = openSession(value);
  if (!session) {
    return toLogin(request);
  }

  const pathname = request.nextUrl.pathname;
  const isAdmin = pathname === "/admin" || pathname.startsWith("/admin/");
  const prefetch = request.headers.has("next-router-prefetch") || request.headers.get("purpose") === "prefetch";
  const refresh = sessionNeedsRefresh(session) && !prefetch;
  const activeSession = refresh ? await refreshSession(session.refreshToken, request.headers) : session;
  if (!activeSession) return toLogin(request);

  const response = isAdmin ? await authorizeAdmin(request, activeSession.accessToken) : NextResponse.next();
  if (isAdmin || refresh) response.headers.set("Cache-Control", "private, no-store");
  if (refresh && !response.cookies.has(sessionCookieName)) {
    response.cookies.set(sessionCookieName, sealSession(activeSession), {
      ...sessionCookieOptions,
      expires: new Date(activeSession.refreshTokenExpiresAt),
    });
  }
  return response;
}

async function authorizeAdmin(request: NextRequest, accessToken: string) {
  const response = await accountsApi("/accounts/me", undefined, {
    accessToken, incomingHeaders: request.headers,
  }).catch(() => null);
  if (response?.status === 401) return toLogin(request);
  if (response?.status === 403) {
    return new NextResponse("Sua conta não pode acessar a área administrativa.", { status: 403 });
  }
  if (!response?.ok) {
    return new NextResponse("A área administrativa está indisponível agora. Tente de novo.", { status: 503 });
  }

  const account = await response.json() as CurrentAccount;
  if (account.role !== "admin") {
    return new NextResponse("Sua conta não pode acessar a área administrativa.", { status: 403 });
  }
  if (!account.terms.upToDate) return NextResponse.redirect(new URL(termsAcceptancePath, request.url), 303);

  return request.nextUrl.pathname === "/admin"
    ? NextResponse.redirect(new URL("/admin/contas", request.url), 303)
    : NextResponse.next();
}

function toLogin(request: NextRequest) {
  const response = NextResponse.redirect(new URL("/entrar", request.url), 303);
  response.headers.set("Cache-Control", "private, no-store");
  response.cookies.set(sessionCookieName, "", { ...sessionCookieOptions, maxAge: 0 });
  return response;
}

export const config = {
  matcher: ["/anunciante/:path*", "/criador/:path*", "/admin/:path*", "/termos/aceitar"],
};
