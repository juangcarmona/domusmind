import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { domusmindApi } from "../../../api/domusmindApi";
import { useDateFormatter } from "../../../hooks/useDateFormatter";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { fetchRoutines } from "../../../store/routinesSlice";

interface Props {
  familyId: string;
  memberId?: string;
  onRestored: () => Promise<void>;
}

export function SkippedRoutineDays({ familyId, memberId, onRestored }: Props) {
  const { t } = useTranslation("routines");
  const { t: common } = useTranslation("common");
  const { formatDate } = useDateFormatter();
  const dispatch = useAppDispatch();
  const routines = useAppSelector((s) => s.routines.items);
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    if (memberId) void dispatch(fetchRoutines(familyId));
  }, [dispatch, familyId, memberId]);

  const days = routines
    .filter((r) => r.familyId === familyId && (!memberId || r.targetMemberIds.includes(memberId)))
    .flatMap((routine) => (routine.skippedDays ?? []).map((date) => ({ routine, date })))
    .sort((a, b) => a.date.localeCompare(b.date));

  async function restore(id: string, date: string) {
    setBusy(true);
    setFailed(false);
    try {
      await domusmindApi.setRoutineSkipped(id, date, false);
      await onRestored();
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }

  if (!days.length) return null;
  return (
    <details className="agenda-paused">
      <summary className="agenda-paused__toggle">{t("skippedDays")} ({days.length})</summary>
      {days.map(({ routine, date }) => (
        <button
          key={routine.routineId + date}
          type="button"
          className="agenda-paused__row"
          disabled={busy}
          onClick={() => void restore(routine.routineId, date)}
        >
          {routine.name} · {formatDate(date)} · {t("undoSkip")}
        </button>
      ))}
      {failed && <p role="alert" className="error-msg">{common("failed")}</p>}
    </details>
  );
}
