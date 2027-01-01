import { useTranslation } from "react-i18next";
import type { RoutineReminder } from "../../../api/domusmindApi";
import { validReminder } from "../routineReminder";
import type { useRoutineReminderPreview } from "../useRoutineReminderPreview";

interface Props {
  start: string;
  value: RoutineReminder | null;
  onChange: (value: RoutineReminder | null) => void;
  timing: ReturnType<typeof useRoutineReminderPreview>;
  approval?: ReturnType<typeof useRoutineReminderPreview>;
}

export function RoutineReminderFields({ start, value, onChange, timing, approval = timing }: Props) {
  const { t } = useTranslation("routines");
  const { t: plan } = useTranslation("plans");
  const valid = value && validReminder(value, start);
  const lead = value?.minutesBefore != null;
  const { preview, failed } = timing;

  return (
    <div className="form-group">
      <label>
        <input type="checkbox" checked={!!value} onChange={e => onChange(e.target.checked ? { at: "" } : null)} />
        {t("reminder.enable")}
      </label>
      {value && (
        <>
          <p className="settings-description">{t("reminder.channel")}</p>
          <select className="form-control" aria-label={t("reminder.enable")}
            value={lead ? "lead" : value.previousDay ? "previous" : "same"}
            onChange={e => onChange(e.target.value === "lead" ? { minutesBefore: 60 } :
              { at: value.at ?? "", previousDay: e.target.value === "previous" })}>
            {start && <option value="lead">{t("reminder.before")}</option>}
            <option value="same">{t("reminder.same")}</option>
            <option value="previous">{t("reminder.previous")}</option>
          </select>
          {lead ? (
            <label>{t("reminder.minutes")}
              <input className="form-control" required type="number" min={1} max={2147483647}
                value={value.minutesBefore || ""} onChange={e => onChange({ minutesBefore: Number(e.target.value) })} />
            </label>
          ) : (
            <input className="form-control" required type="time" step="any" aria-label={t("reminder.time")}
              value={value.at ?? ""} onChange={e => onChange({ at: e.target.value, previousDay: value.previousDay })} />
          )}
          {!valid && (lead || value.at) && <p className="error-msg">{t("reminder.invalid")}</p>}
          {(failed || approval.failed) && <p className="error-msg">{t("reminder.unavailable")}</p>}
          {valid && preview?.inQuietHours && <RoutineQuietHours preview={preview} />}
          {valid && approval.preview?.inQuietHours && (
            <>
              {approval.preview.canChooseOwnTime ? (
                <>
                  <label>
                    <input type="checkbox" checked={!!value.atItsOwnTime}
                      onChange={e => onChange({ ...value, atItsOwnTime: e.target.checked, ownTimeDate: null })} />
                    {plan("reminders.ownTime", { time: approval.preview.fallsAt })}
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

export function RoutineQuietHours({ preview }: {
  preview: NonNullable<Props["timing"]["preview"]>;
}) {
  const { t, i18n } = useTranslation("routines");
  const { t: plan } = useTranslation("plans");
  const days = preview.daysBefore;
  const day = days === 0 ? t("reminder.same") : days === 1 ? t("reminder.previous") :
    plan("reminders.before", { time: new Intl.NumberFormat(i18n.language, {
      style: "unit", unit: "day", unitDisplay: "long",
    }).format(days) });
  return <p>{t("reminder.quiet", { time: preview.fallsAt, sent: preview.sentAt, day })}</p>;
}
