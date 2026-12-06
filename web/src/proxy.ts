import { NextResponse, type NextRequest } from "next/server";
import { accountsApi } from "./app/accounts-api";
import { termsAcceptancePath, type CurrentAccount } from "./app/current-session";
import { refreshSession } from "./app/refresh-session";
import {
  openSession, sealSession, sessionCookieName, sessionCookieOptions, sessionNeedsRefresh,
} from "./app/session-cookie";

export async function proxy(request: NextRequest) {
  const prefetch = isPrefetch(request);
  const value = request.cookies.get(sessionCookieName)?.value;
  const session = openSession(value);
  if (!session) {
    return prefetch ? skipPrefetch() : toLogin(request);
  }

  const needsRefresh = sessionNeedsRefresh(session);
  if (prefetch && needsRefresh) {
    return skipPrefetch();
  }

  const pathname = request.nextUrl.pathname;
  const isAdmin = pathname === "/admin" || pathname.startsWith("/admin/");
  const activeSession = needsRefresh ? await refreshSession(session.refreshToken, request.headers) : session;
  if (!activeSession) return toLogin(request);

  const response = isAdmin
    ? await authorizeAdmin(request, activeSession.accessToken, prefetch)
    : NextResponse.next();
  if (isAdmin || needsRefresh) response.headers.set("Cache-Control", "private, no-store");
  if (needsRefresh && !response.cookies.has(sessionCookieName)) {
    response.cookies.set(sessionCookieName, sealSession(activeSession), {
      ...sessionCookieOptions,
      expires: new Date(activeSession.refreshTokenExpiresAt),
    });
  }
  return response;
}

async function authorizeAdmin(request: NextRequest, accessToken: string, prefetch: boolean) {
  const response = await accountsApi("/accounts/me", undefined, {
    accessToken, incomingHeaders: request.headers,
  }).catch(() => null);
  if (response?.status === 401) return prefetch ? skipPrefetch() : toLogin(request);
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

function isPrefetch(request: NextRequest) {
  const purpose = request.headers.get("purpose");
  const secPurpose = request.headers.get("sec-purpose");
  return request.headers.has("next-router-prefetch")
    || request.headers.has("next-router-segment-prefetch")
    || purpose === "prefetch"
    || Boolean(secPurpose?.includes("prefetch"));
}

function skipPrefetch() {
  return new NextResponse(null, { status: 204, headers: { "Cache-Control": "private, no-store" } });
}

function toLogin(request: NextRequest) {
  // Force a document navigation on client router transitions so RootLayout clears "Sair".
  const response = request.headers.has("next-url")
    ? new NextResponse(null, { status: 204 })
    : NextResponse.redirect(new URL("/entrar", request.url), 303);
  response.headers.set("Cache-Control", "private, no-store");
  response.cookies.set(sessionCookieName, "", { ...sessionCookieOptions, maxAge: 0 });
  return response;
}

export const config = {
  matcher: [
    {
      source: "/anunciante/:path*",
      missing: [
        { type: "header", key: "next-router-prefetch" },
        { type: "header", key: "next-router-segment-prefetch" },
        { type: "header", key: "purpose", value: "prefetch" },
        { type: "header", key: "sec-purpose", value: ".*prefetch.*" },
      ],
    },
    {
      source: "/criador/:path*",
      missing: [
        { type: "header", key: "next-router-prefetch" },
        { type: "header", key: "next-router-segment-prefetch" },
        { type: "header", key: "purpose", value: "prefetch" },
        { type: "header", key: "sec-purpose", value: ".*prefetch.*" },
      ],
    },
    {
      source: "/admin/:path*",
      missing: [
        { type: "header", key: "next-router-prefetch" },
        { type: "header", key: "next-router-segment-prefetch" },
        { type: "header", key: "purpose", value: "prefetch" },
        { type: "header", key: "sec-purpose", value: ".*prefetch.*" },
      ],
    },
    {
      source: "/termos/aceitar",
      missing: [
        { type: "header", key: "next-router-prefetch" },
        { type: "header", key: "next-router-segment-prefetch" },
        { type: "header", key: "purpose", value: "prefetch" },
        { type: "header", key: "sec-purpose", value: ".*prefetch.*" },
      ],
    },
  ],
};
