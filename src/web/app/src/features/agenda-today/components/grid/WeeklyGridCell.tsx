import { sortEntries } from "../../utils/todayPanelHelpers";
import type { WeeklyGridCell as WeeklyGridCellType } from "../../types";
import { normalizeCellItems } from "../../utils/calendarEntry";
import { CalendarEntryItem } from "../shared/CalendarEntryItem";

interface WeeklyGridCellProps {
  cell: WeeklyGridCellType;
  isToday?: boolean;
  compact?: boolean;
  /** Starts something new on this day. The label names the day and the person for a screen reader. */
  onAdd?: () => void;
  addLabel?: string;
  onItemClick?: (type: "event" | "task" | "routine" | "list-item" | "meal", id: string, date?: string | null) => void;
}

export function WeeklyGridCell({ cell, isToday, onAdd, addLabel, onItemClick }: WeeklyGridCellProps) {
  const entries = sortEntries(normalizeCellItems(cell));
  const hasItems = entries.length > 0;

  const classes = [
    "wg-cell",
    !hasItems ? "wg-cell--empty" : "",
    isToday ? "wg-cell--today" : "",
  ]
    .filter(Boolean)
    .join(" ");

  return (
    <div className={classes}>
      {entries.map((entry) => (
        <CalendarEntryItem
          key={entry.id}
          entry={entry}
          onClick={entry.sourceType === "meal" ? undefined : () => onItemClick?.(entry.sourceType, entry.id, entry.date)}
        />
      ))}
      {onAdd && <button type="button" className="wg-cell-add" aria-label={addLabel} title={addLabel} onClick={onAdd}>+</button>}
    </div>
  );
}

