import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import type { ResourceOption, Scope } from "./types";

export function TelegramScopePicker({ value, onChange, options, allowAll = true }: { value: Scope | null; onChange: (scope: Scope) => void; options: ResourceOption[]; allowAll?: boolean }) {
  const { t } = useTranslation("telegram"); const id = useId(); const [filter, setFilter] = useState("");
  const visible = options.filter(x => x.label.toLocaleLowerCase().includes(filter.toLocaleLowerCase()));
  return <fieldset className="telegram-scope">
    <legend>{t("resources")}</legend>
    {allowAll && <label className="telegram-check"><input type="radio" name={id} checked={value?.allSharedResources === true} onChange={() => onChange({ allSharedResources: true, resourceIds: [] })} />{t("allShared")}</label>}
    <label className="telegram-check"><input type="radio" name={id} checked={value?.allSharedResources === false} onChange={() => onChange({ allSharedResources: false, resourceIds: [] })} />{t("selectedShared")}</label>
    {value?.allSharedResources === false && <>
      <label className="settings-field"><span>{t("filterResources")}</span><input type="search" value={filter} onChange={e => setFilter(e.target.value)} /></label>
      <div className="telegram-options">
        {visible.map(option => <label key={option.id} className="telegram-check"><input type="checkbox" checked={value.resourceIds.includes(option.id)} onChange={e => onChange({ ...value, resourceIds: e.target.checked ? [...value.resourceIds, option.id] : value.resourceIds.filter(x => x !== option.id) })} />{option.label}</label>)}
        {visible.length === 0 && <p>{t("noResources")}</p>}
      </div>
      <p>{t("selectedCount", { count: value.resourceIds.length })}</p>
    </>}
  </fieldset>;
}
