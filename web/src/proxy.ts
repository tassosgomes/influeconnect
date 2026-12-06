import { NextResponse, type NextRequest } from "next/server";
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

  if (!sessionNeedsRefresh(session) || request.headers.has("next-router-prefetch")
      || request.headers.get("purpose") === "prefetch") {
    return NextResponse.next();
  }

  const updated = await refreshSession(session.refreshToken);
  if (!updated) {
    return toLogin(request);
  }

  const response = NextResponse.next();
  response.headers.set("Cache-Control", "private, no-store");
  response.cookies.set(sessionCookieName, sealSession(updated), {
    ...sessionCookieOptions,
    expires: new Date(updated.refreshTokenExpiresAt),
  });
  return response;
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
