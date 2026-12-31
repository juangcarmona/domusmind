import { NavLink } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useIsOperator } from "../features/administration/useIsOperator";

/** The entries of the account menu, by whom a change affects: me, my family or the installation. */
export function AccountMenuLinks({ className, onSelect }: { className: string; onSelect: () => void }) {
  const { t } = useTranslation("nav");
  const operator = useIsOperator();
  const link = (to: string, label: string) =>
    <NavLink to={to} className={className} role="menuitem" onClick={onSelect}>{label}</NavLink>;

  return <>
    {link("/account", t("account"))}
    {link("/family-settings", t("familySettings"))}
    {operator && link("/administration", t("administration"))}
    {link("/about", t("about"))}
  </>;
}
