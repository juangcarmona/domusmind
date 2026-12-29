import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { useDateFormatter } from "../../../hooks/useDateFormatter";
import { fetchRoutines } from "../../../store/routinesSlice";
import type { CalendarEntry } from "../../agenda-today/utils/calendarEntry";

interface PausedRoutinesProps {
  familyId: string;
  onSelect: (entry: CalendarEntry) => void;
}

/** The paused routines are on no day of the Agenda, so a person finds them here to resume them. */
export function PausedRoutines({ familyId, onSelect }: PausedRoutinesProps) {
  const { t } = useTranslation("agenda");
  const { t: tRoutines } = useTranslation("routines");
  const { formatDate } = useDateFormatter();
  const dispatch = useAppDispatch();
  const paused = useAppSelector((s) => s.routines.items).filter((routine) => routine.status === "Paused");
  const [open, setOpen] = useState(false);

  useEffect(() => { void dispatch(fetchRoutines(familyId)); }, [dispatch, familyId]);

  if (paused.length === 0) return null;

  return (
    <section className="agenda-paused">
      <button type="button" className="agenda-paused__toggle" aria-expanded={open} onClick={() => setOpen((o) => !o)}>
        <span aria-hidden="true">{open ? "▼" : "▶"}</span> {t("pausedRoutines", { count: paused.length })}
      </button>
      {open && paused.map((routine) => (
        <button
          key={routine.routineId}
          type="button"
          className="agenda-paused__row"
          onClick={() => onSelect({
            id: routine.routineId, sourceType: "routine", displayType: "routine", title: routine.name, time: null,
            subtitle: null, status: routine.status, color: routine.color, isCompleted: false, isOverdue: false,
          })}
        >
          {routine.name}
          {routine.pausedUntil && <small> · {tRoutines("pausedUntil", { date: formatDate(routine.pausedUntil) })}</small>}
        </button>
      ))}
    </section>
  );
}
