import { useTranslation } from "react-i18next";

export type SelectableListKind = "General" | "shopping";

interface ListKindFieldProps {
  kind: string;
  saving?: boolean;
  onChange: (kind: SelectableListKind) => void;
}

export function ListKindField({ kind, saving, onChange }: ListKindFieldProps) {
  const { t } = useTranslation("lists");
  const normalized = kind.toLowerCase();
  const standard = normalized === "general" || normalized === "shopping";
  const value = normalized === "general" ? "General" : normalized === "shopping" ? "shopping" : kind;

  return (
    <label className="form-group">
      {t("kindLabel")}
      <select className="form-control" value={value} disabled={saving} onChange={(event) => {
        const selected = event.target.value;
        if (selected === "General" || selected === "shopping") onChange(selected);
      }}>
        {!standard && <option value={value}>{kind}</option>}
        <option value="General">{t("kindGeneral")}</option>
        <option value="shopping">{t("kindGroceries")}</option>
      </select>
    </label>
  );
}
