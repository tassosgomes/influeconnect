import type { ShowcasePhoto as Photo } from "./showcase-api";

export function ShowcasePhoto({ photo, size }: { photo: Photo; size: number }) {
  // The signed image is private and must go directly from storage to the browser.
  // eslint-disable-next-line @next/next/no-img-element
  return <img src={photo.url} width={size} height={size} referrerPolicy="no-referrer"
    alt="Foto da vitrine" className="creator-photo" />;
}
