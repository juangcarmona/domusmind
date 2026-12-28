import { useEffect } from "react";
import { familyIconUrl, familyInitials } from "./familyIdentity";

export function useFamilyTabIdentity(name?: string, iconPng?: string | null) {
  useEffect(() => {
    if (!name) return;
    const link = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
    const originalTitle = document.title;
    const originalIcon = link?.href;
    const originalType = link?.type;
    document.title = name;
    if (link) {
      link.href = iconPng ? familyIconUrl(iconPng) : initialsIcon(name);
      link.type = "image/png";
    }
    return () => {
      document.title = originalTitle;
      if (link && originalIcon) {
        link.href = originalIcon;
        link.type = originalType ?? "";
      }
    };
  }, [name, iconPng]);
}

function initialsIcon(name: string) {
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 64;
  const context = canvas.getContext("2d");
  if (!context) return "/favicon.svg";
  const style = getComputedStyle(document.documentElement);
  context.fillStyle = style.getPropertyValue("--primary").trim();
  context.fillRect(0, 0, 64, 64);
  context.fillStyle = style.getPropertyValue("--color-on-action").trim();
  context.font = "700 29px system-ui";
  context.textAlign = "center";
  context.textBaseline = "middle";
  context.fillText(familyInitials(name), 32, 32, 56);
  return canvas.toDataURL("image/png");
}
