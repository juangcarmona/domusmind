import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { domusmindApi, type RoutineReminder, type RoutineReminderTime } from "../../../api/domusmindApi";
import { validReminder } from "../routineReminder";

interface Props {
  familyId: string;
  start: string;
  value: RoutineReminder | null;
  onChange: (value: RoutineReminder | null) => void;
}

export function RoutineReminderFields({ familyId, start, value, onChange }: Props) {
  const { t, i18n } = useTranslation("routines");
  const { t: plan } = useTranslation("plans");
  const [response, setResponse] = useState<{ query: string; timing: RoutineReminderTime } | null>(null);
  const [failed, setFailed] = useState(false);
  const valid = value && validReminder(value, start);
  const lead = value?.minutesBefore != null;
  const params = new URLSearchParams({ familyId, previousDay: String(!!value?.previousDay) });
  if (start) params.set("start", start);
  if (lead) params.set("minutesBefore", String(value.minutesBefore));
  if (value?.at) params.set("at", value.at);
  const query = valid ? params.toString() : "";
  const preview = response?.query === query ? response.timing : null;

  useEffect(() => {
    if (!query) return;
    const controller = new AbortController();
    domusmindApi.getRoutineReminderTime(new URLSearchParams(query), controller.signal)
      .then(result => {
        if (!controller.signal.aborted) {
          setResponse({ query, timing: result });
          setFailed(false);
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) setFailed(true);
      });
    return () => controller.abort();
  }, [query]);

  function change(next: RoutineReminder | null) {
    setResponse(null);
    setFailed(false);
    onChange(next);
  }

  return (
    <div className="form-group">
      <label>
        <input type="checkbox" checked={!!value} onChange={e => change(e.target.checked ? { at: "" } : null)} />
        {t("reminder.enable")}
      </label>
      {value && (
        <>
          <p className="settings-description">{t("reminder.channel")}</p>
          <select className="form-control" aria-label={t("reminder.enable")}
            value={lead ? "lead" : value.previousDay ? "previous" : "same"}
            onChange={e => change(e.target.value === "lead" ? { minutesBefore: 60 } :
              { at: value.at ?? "", previousDay: e.target.value === "previous" })}>
            {start && <option value="lead">{t("reminder.before")}</option>}
            <option value="same">{t("reminder.same")}</option>
            <option value="previous">{t("reminder.previous")}</option>
          </select>
          {lead ? (
            <label>{t("reminder.minutes")}
              <input className="form-control" required type="number" min={1} max={2147483647}
                value={value.minutesBefore || ""} onChange={e => change({ minutesBefore: Number(e.target.value) })} />
            </label>
          ) : (
            <input className="form-control" required type="time" step="any" aria-label={t("reminder.time")}
              value={value.at ?? ""} onChange={e => change({ at: e.target.value, previousDay: value.previousDay })} />
          )}
          {!valid && (lead || value.at) && <p className="error-msg">{t("reminder.invalid")}</p>}
          {failed && <p className="error-msg">{t("reminder.unavailable")}</p>}
          {valid && preview?.inQuietHours && (
            <>
              {!value.atItsOwnTime && <p>{t("reminder.quiet", {
                time: preview.fallsAt, sent: preview.sentAt,
                day: preview.daysBefore === 0 ? t("reminder.same") :
                  preview.daysBefore === 1 ? t("reminder.previous") :
                  plan("reminders.before", { time: new Intl.NumberFormat(i18n.language, { style: "unit", unit: "day", unitDisplay: "long" }).format(preview.daysBefore) }),
              })}</p>}
              {preview.canChooseOwnTime ? (
                <>
                  <label>
                    <input type="checkbox" checked={!!value.atItsOwnTime}
                      onChange={e => onChange({ ...value, atItsOwnTime: e.target.checked, ownTimeDate: null })} />
                    {plan("reminders.ownTime", { time: preview.fallsAt })}
                  </label>
                  {value.atItsOwnTime && (
                    <label>{t("reminder.ownTimeDate")}
                      <input className="form-control" type="date" required value={value.ownTimeDate ?? ""}
                        onChange={e => onChange({ ...value, ownTimeDate: e.target.value })} />
                    </label>
                  )}
                </>
              ) : <p>{plan("reminders.askAdult")}</p>}
            </>
          )}
        </>
      )}
    </div>
  );
}
