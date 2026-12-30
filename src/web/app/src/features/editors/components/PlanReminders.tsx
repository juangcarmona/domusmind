import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { calendarApi } from "../../../api/calendarApi";
import type { PlanReminder, ReminderTime, ReminderTimes } from "../../../api/types/calendarTypes";

const OFFSETS = [10, 30, 60, 120, 1440, 2880, 10080];

/** A length of time as a person says it, for example "2 hours". */
function duration(minutes: number, language: string): string {
  const [unit, size] = minutes % 10080 === 0 ? ["week", 10080] : minutes % 1440 === 0 ? ["day", 1440] : minutes % 60 === 0 ? ["hour", 60] : ["minute", 1];
  return new Intl.NumberFormat(language, { style: "unit", unit: unit as string, unitDisplay: "long" }).format(minutes / (size as number));
}

function moment(iso: string, language: string): string {
  return new Date(iso).toLocaleString(language, { weekday: "long", day: "numeric", month: "long", hour: "2-digit", minute: "2-digit" });
}

interface PlanRemindersProps {
  familyId: string;
  /** The start of the Plan as it is written in the form, YYYY-MM-DD and HH:mm. */
  date: string;
  time: string;
  value: PlanReminder[];
  onChange: (value: PlanReminder[]) => void;
  /** A child cannot have a reminder sent in quiet hours. */
  isChild: boolean;
}

/** The reminders of a Plan: how long before, and when each one is sent under the quiet hours of the household. */
export function PlanReminders({ familyId, date, time, value, onChange, isChild }: PlanRemindersProps) {
  const { t, i18n } = useTranslation("plans");
  const [times, setTimes] = useState<ReminderTimes | null>(null);
  const asked = value.map((reminder) => reminder.minutesBefore).join(",");

  useEffect(() => {
    if (!asked || !date) return;
    const controller = new AbortController();
    calendarApi.getReminderTimes(familyId, date, time || undefined, asked, controller.signal)
      .then((result) => { if (!controller.signal.aborted) setTimes(result); })
      .catch(() => { if (!controller.signal.aborted) setTimes(null); });
    return () => controller.abort();
  }, [familyId, date, time, asked]);

  const set = (minutes: number, atItsOwnTime: boolean) =>
    onChange(value.map((reminder) => reminder.minutesBefore === minutes ? { ...reminder, atItsOwnTime } : reminder));

  function explain(reminder: PlanReminder, when: ReminderTime) {
    const waits = when.inQuietHours && !reminder.atItsOwnTime;
    const sentAt = waits ? when.sentAt : when.fallsAt;
    return (
      <>
        <span>{t(waits ? "reminders.waits" : "reminders.sent", { sentAt: moment(sentAt, i18n.language), fallsAt: moment(when.fallsAt, i18n.language) })}</span>
        {new Date(sentAt) < new Date() && <strong>{t("reminders.past")}</strong>}
        {when.inQuietHours && (isChild
          ? waits && <span>{t("reminders.askAdult")}</span>
          : (
            <label className="plan-reminder-own-time">
              <input type="checkbox" checked={reminder.atItsOwnTime} onChange={(e) => set(reminder.minutesBefore, e.target.checked)} />
              {t("reminders.ownTime", { time: when.fallsAt.slice(11) })}
            </label>
          ))}
      </>
    );
  }

  return (
    <div className="form-group" role="group" aria-label={t("reminders.title")}>
      <label htmlFor="plan-form-reminder">{t("reminders.title")}</label>
      {value.length > 0 && (
        <ul className="plan-reminders">
          {value.map((reminder) => {
            const name = t("reminders.before", { time: duration(reminder.minutesBefore, i18n.language) });
            const when = date ? times?.reminders.find((item) => item.minutesBefore === reminder.minutesBefore) : undefined;
            return (
              <li key={reminder.minutesBefore}>
                <strong>{name}</strong>
                {when && explain(reminder, when)}
                <button
                  type="button"
                  className="btn btn-ghost btn-sm"
                  aria-label={t("reminders.remove", { name })}
                  onClick={() => onChange(value.filter((item) => item !== reminder))}
                >
                  ✕
                </button>
              </li>
            );
          })}
        </ul>
      )}
      <select
        id="plan-form-reminder"
        className="form-control"
        value=""
        onChange={(e) => onChange([...value, { minutesBefore: Number(e.target.value), atItsOwnTime: false }].sort((a, b) => a.minutesBefore - b.minutesBefore))}
      >
        <option value="">{t("reminders.add")}</option>
        {OFFSETS.filter((minutes) => !value.some((reminder) => reminder.minutesBefore === minutes)).map((minutes) => (
          <option key={minutes} value={minutes}>{t("reminders.before", { time: duration(minutes, i18n.language) })}</option>
        ))}
      </select>
      {value.length > 0 && <p className="settings-description">{t("reminders.where")}</p>}
    </div>
  );
}
