export function getGoogleClientId() {
  // Read the public ID at server runtime so Compose can configure an already-built image.
  const env = process.env;
  return env.NEXT_PUBLIC_GOOGLE_CLIENT_ID?.trim();
}
