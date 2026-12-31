import { NavLink } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useOperatorAccess } from "../features/administration/useOperatorAccess";

/** The entries of the account menu, by whom a change affects: me, my family or the installation. */
export function AccountMenuLinks({ className, onSelect }: { className: string; onSelect: () => void }) {
  const { t } = useTranslation("nav");
  const access = useOperatorAccess();
  const link = (to: string, label: string) =>
    <NavLink to={to} className={className} role="menuitem" onClick={onSelect}>{label}</NavLink>;

  return <>
    {link("/account", t("account"))}
    {link("/family-settings", t("familySettings"))}
    {(access?.installation || access?.machines) && link("/administration", t("administration"))}
    {link("/about", t("about"))}
  </>;
}
