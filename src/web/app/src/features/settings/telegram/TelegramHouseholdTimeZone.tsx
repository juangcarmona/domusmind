import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { householdTimeZoneConfirmed } from "../../../store/householdSlice";
import { useAppDispatch } from "../../../store/hooks";
import { telegramApi } from "./telegramApi";
import type { Run } from "./types";

export function TelegramHouseholdTimeZone({ familyId, suggestedZone, run }: {
  familyId: string;
  suggestedZone?: string;
  run: Run;
}) {
  const { t } = useTranslation("telegram");
  const inputId = useId();
  const dispatch = useAppDispatch();
  const [selectedZone, setSelectedZone] = useState(suggestedZone ?? "");
  const zone = selectedZone.trim();
  return (
    <form className="telegram-form" onSubmit={(event) => {
      event.preventDefault();
      if (zone) void run(async () => {
        const confirmed = await telegramApi.confirmHouseholdTimeZone(familyId, zone);
        dispatch(householdTimeZoneConfirmed({ familyId, timeZoneId: confirmed.timeZoneId }));
      }, "sharedAgenda.zoneSaved");
    }}>
      {suggestedZone && <p>{t("sharedAgenda.zoneSuggested", { zone: suggestedZone })}</p>}
      <label htmlFor={inputId}>{t("sharedAgenda.householdZone")}</label>
      <input id={inputId} type="text" list={`${inputId}-options`} required maxLength={100}
        value={selectedZone} onChange={(event) => setSelectedZone(event.target.value)}
        aria-describedby={`${inputId}-help`} />
      <datalist id={`${inputId}-options`}>
        {(Intl.supportedValuesOf?.("timeZone") ?? []).map(option => <option value={option} key={option} />)}
      </datalist>
      <p id={`${inputId}-help`}>{t("sharedAgenda.chooseZone")}</p>
      <button className="btn btn-primary" type="submit" disabled={!zone}>
        {t("sharedAgenda.confirmZone", { zone })}
      </button>
    </form>
  );
}
