import { useState } from "react";
import { useTranslation } from "react-i18next";
import { domusmindApi, type RoutineListItem } from "../../../api/domusmindApi";
import { useDateFormatter } from "../../../hooks/useDateFormatter";
import type { CalendarEntry } from "../../agenda-today/utils/calendarEntry";
import { validReminder } from "../routineReminder";
import { useRoutineReminderPreview } from "../useRoutineReminderPreview";
import { RoutineQuietHours } from "./RoutineReminderFields";

interface Props {
  routine: RoutineListItem;
  original: string;
  entry: CalendarEntry;
  onSaved: () => void | Promise<void>;
  onClose: () => void;
}

export function RoutineDayEditor({ routine, original, entry, onSaved, onClose }: Props) {
  const { t } = useTranslation("routines");
  const { t: plan } = useTranslation("plans");
  const { t: common } = useTranslation("common");
  const { formatDate } = useDateFormatter();
  const [date, setDate] = useState(entry.date ?? original);
  const [time, setTime] = useState(entry.time ?? "");
  const [endTime, setEndTime] = useState(entry.endTime ?? "");
  const [approval, setApproval] = useState(false);
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  const reminder = routine.reminder;
  const invalid = reminder && !validReminder(reminder, time);
  const { preview, failed: previewFailed } = useRoutineReminderPreview(routine.familyId, time, reminder ?? null);
  const approved = routine.quietHoursExceptionDates?.includes(original) ||
    (reminder?.atItsOwnTime && reminder.ownTimeDate === original);
  const ownTime = approved && date === entry.date && (reminder?.minutesBefore == null || time === entry.time);
  const changed = date !== entry.date || time !== (entry.time ?? "") || endTime !== (entry.endTime ?? "");

  const canApprove = !!preview?.inQuietHours && preview.canChooseOwnTime && !ownTime;

  async function save(undo: boolean) {
    setBusy(true);
    setFailed(false);
    try {
      await domusmindApi.moveRoutineDay(routine.routineId, original, undo ? null : {
        date, time: time || null, endTime: endTime || null,
        atItsOwnTime: canApprove && approval,
      });
      await onSaved();
      onClose();
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }

  return (
    <details className="form-group">
      <summary>{t("changeDay", { date: formatDate(entry.date ?? original) })}</summary>
      <form onSubmit={event => { event.preventDefault(); void save(false); }}>
        <label>{t("newDate")}
          <input className="form-control" type="date" required min={routine.householdToday}
            value={date} onChange={event => { setDate(event.target.value); setApproval(false); }} />
        </label>
        <label>{t("timeLabel")}
          <input className="form-control" type="time" required={!!entry.time}
            value={time} onChange={event => { setTime(event.target.value); setApproval(false); }} />
        </label>
        {entry.endTime && (
          <label>{t("endTimeLabel")}
            <input className="form-control" type="time" required min={time}
              value={endTime} onChange={event => setEndTime(event.target.value)} />
          </label>
        )}
        {invalid && <p role="alert">{t("reminder.invalid")}</p>}
        {previewFailed && <p role="alert">{t("reminder.unavailable")}</p>}
        {preview?.inQuietHours && ownTime && <p>{plan("reminders.sent", { sentAt: preview.fallsAt })}</p>}
        {preview?.inQuietHours && !ownTime && <RoutineQuietHours preview={preview} />}
        {preview?.inQuietHours && !ownTime && !preview.canChooseOwnTime && <p>{plan("reminders.askAdult")}</p>}
        {canApprove && (
          <label>
            <input type="checkbox" checked={approval} onChange={event => setApproval(event.target.checked)} />
            {plan("reminders.ownTime", { time: preview.fallsAt })}
          </label>
        )}
        {failed && <p role="alert">{common("failed")}</p>}
        <button type="submit" className="btn btn-primary"
          disabled={busy || (!changed && !(canApprove && approval)) || !!invalid || (!!reminder && !preview) || (!!endTime && endTime <= time)}>
          {t("saveDay")}
        </button>
        {entry.moved && original >= (routine.householdToday ?? "") && (
          <button type="button" className="btn btn-ghost" disabled={busy} onClick={() => void save(true)}>
            {t("undoMove")}
          </button>
        )}
      </form>
    </details>
  );
}
