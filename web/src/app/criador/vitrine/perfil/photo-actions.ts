"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import {
  profilePath, readShowcaseProblem, showcasePath, showcaseResource, welcomePath, type Showcase, type ShowcasePhoto,
} from "../../showcase-api";
import type { PhotoCrop } from "./photo-crop.mts";

type UploadAuthorization = { uploadId: string; uploadUrl: string; headers: Record<string, string> };
type PhotoResult<T> = { ok: true; value: T } | { ok: false; message: string };

const messages: Record<string, string> = {
  CREATORS_PHOTO_FORMAT_NOT_SUPPORTED: "Escolha uma foto JPG, PNG ou WebP válida.",
  CREATORS_PHOTO_TOO_LARGE: "A foto precisa ter até 5 MB e 50 megapixels.",
  CREATORS_PHOTO_TOO_SMALL: "A foto precisa ter pelo menos 400 × 400 pixels.",
  CREATORS_PHOTO_CROP_INVALID: "Ajuste o enquadramento e tente novamente.",
  CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE: "O envio ficou indisponível. Tente de novo.",
  CREATORS_TOO_MANY_REQUESTS: "Você fez muitos envios. Espere um minuto e tente de novo.",
  ACCOUNTS_ACCOUNT_SUSPENDED: "Sua conta está suspensa. Fale com contato@influeconnect.com.br.",
};

const unavailable = { ok: false, message: "Não foi possível salvar a foto. Tente de novo." } as const;

async function photoRequest(operation: "authorize" | "apply", body: Record<string, unknown>): Promise<PhotoResult<Response>> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const authorize = operation === "authorize";
  const response = await accountsApi(`${showcaseResource}/${authorize ? "photo-uploads" : "photo"}`, body, {
    method: authorize ? "POST" : "PUT", accessToken: session.accessToken,
  }).catch(() => null);
  if (!response) return unavailable;
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (response.ok) return { ok: true, value: response };

  const problem = await readShowcaseProblem(response);
  if (problem?.code === "CREATORS_SHOWCASE_NOT_FOUND") redirect(welcomePath);
  return { ok: false, message: messages[problem?.code ?? ""] ?? unavailable.message };
}

export async function authorizeShowcasePhoto(contentType: string, sizeInBytes: number): Promise<PhotoResult<UploadAuthorization>> {
  const result = await photoRequest("authorize", { contentType, sizeInBytes });
  if (!result.ok) return result;
  const value = await result.value.json().catch(() => null) as UploadAuthorization | null;
  return value ? { ok: true, value } : unavailable;
}

export async function applyShowcasePhoto(uploadId: string, crop: PhotoCrop): Promise<PhotoResult<ShowcasePhoto>> {
  const result = await photoRequest("apply", { uploadId, crop });
  if (!result.ok) return result;
  const value = await result.value.json().catch(() => null) as Showcase | null;
  if (!value?.photo) return unavailable;

  revalidatePath(showcasePath);
  revalidatePath(profilePath);
  return { ok: true, value: value.photo };
}
