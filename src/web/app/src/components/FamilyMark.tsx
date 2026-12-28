import { familyInitials, familyIconUrl } from "./familyIdentity";
import "./family-mark.css";

export function FamilyMark({ name, iconPng, size = 24, className }: {
  name: string;
  iconPng?: string | null;
  size?: number;
  className?: string;
}) {
  if (iconPng) {
    return <img alt="" width={size} height={size} className={`family-mark ${className ?? ""}`}
      src={familyIconUrl(iconPng)} />;
  }
  return <span aria-hidden="true" className={`family-mark family-mark-initials ${className ?? ""}`}
    style={{ width: size, height: size, fontSize: Math.floor(size * .45) }}>
    {familyInitials(name)}
  </span>;
}
