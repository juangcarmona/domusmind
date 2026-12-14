import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../../store/hooks";
import { telegramApi } from "./telegramApi";
import type { Run, Snapshot } from "./types";

export function TelegramAudience({ data, run }: { data: Snapshot; run: Run }) {
  const { t } = useTranslation("telegram"); const members = useAppSelector(s => s.household.members);
  const [selected, setSelected] = useState<string[]>([]); const [complete, setComplete] = useState(false);
  return <section aria-labelledby="telegram-audience-title">
    <h3 id="telegram-audience-title">{t("audienceTitle")}</h3><p>{t("audienceHelp")}</p>
    <form className="telegram-form" onSubmit={e => { e.preventDefault(); void run(() => telegramApi.attest(data.familyId, selected)); }}>
      <fieldset><legend>{t("provedPeople")}</legend>
        {data.integration.bindings.map(binding => { const member = members.find(m => m.memberId === binding.personId); return <label className="telegram-check" key={binding.id}>
          <input type="checkbox" checked={selected.includes(binding.id)} onChange={e => { setSelected(e.target.checked ? [...selected, binding.id] : selected.filter(x => x !== binding.id)); setComplete(false); }} />
          {member?.preferredName || member?.name || t("householdPerson")} · {binding.telegramUserId}
        </label>; })}
        {!data.integration.bindings.length && <p>{t("noProvedPeople")}</p>}
      </fieldset>
      <label className="telegram-check"><input type="checkbox" checked={complete} onChange={e => setComplete(e.target.checked)} />{t("completeAudience")}</label>
      <button className="btn btn-primary" type="submit" disabled={!complete || selected.length === 0 || !data.setup.receiverConnected || data.setup.botAdministrator !== true}>{t("verifyAudience")}</button>
    </form>
  </section>;
}
