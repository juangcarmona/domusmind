import { buildCalendarGrid } from "../../agenda/utils/agendaDateGrid";
import { DAY_ORDER } from "../utils/dateUtils";
import { useTranslation } from "react-i18next";
import type { DayTypeSummary } from "../types";

interface MonthViewProps {
  selectedDate: string; // ISO YYYY-MM-DD - day to highlight as selected
  today: string; // ISO YYYY-MM-DD
  firstDayOfWeek?: string | null;
  displayAnchor?: string; // ISO YYYY-MM-DD - which month to show (defaults to selectedDate)
  /** Per-day item-type summary for density pips (event/task/routine/list-item). */
  daySummary?: Record<string, DayTypeSummary>;
  onSelectDay: (date: string) => void;
  onPrevMonth: () => void;
  onNextMonth: () => void;
}

export function MonthView({
  selectedDate,
  today,
  firstDayOfWeek,
  displayAnchor,
  daySummary,
  onSelectDay,
  onPrevMonth,
  onNextMonth,
}: MonthViewProps) {
  const { t, i18n } = useTranslation("today");

  // Use displayAnchor to decide which month to show, falling back to selectedDate
  const anchorIso = displayAnchor ?? selectedDate;
  const anchor = new Date(anchorIso + "T00:00:00");
  const year = anchor.getFullYear();
  const month = anchor.getMonth();

  const effectiveFirstDay = firstDayOfWeek ?? "monday";
  const firstDayIdx = Math.max(
    0,
    DAY_ORDER.indexOf(effectiveFirstDay.toLowerCase()),
  );

  const weeks = buildCalendarGrid(year, month, effectiveFirstDay);

  // Ordered weekday labels starting from firstDayOfWeek
  const weekdayKeys: (keyof ReturnType<typeof t>)[] = [
    "month.weekdays.sun",
    "month.weekdays.mon",
    "month.weekdays.tue",
    "month.weekdays.wed",
    "month.weekdays.thu",
    "month.weekdays.fri",
    "month.weekdays.sat",
  ];
  const orderedWeekdayKeys = [
    ...weekdayKeys.slice(firstDayIdx),
    ...weekdayKeys.slice(0, firstDayIdx),
  ];

  const monthLabel = new Date(year, month, 1).toLocaleDateString(i18n.language, {
    month: "long",
    year: "numeric",
  });

  return (
    <div className="coord-month">
      <div className="coord-month-nav">
        <button
          className="btn btn-ghost btn-sm"
          onClick={onPrevMonth}
          type="button"
          aria-label={t("nav.prevMonth")}
        >
          ‹
        </button>
        <span className="coord-month-label">{monthLabel}</span>
        <button
          className="btn btn-ghost btn-sm"
          onClick={onNextMonth}
          type="button"
          aria-label={t("nav.nextMonth")}
        >
          ›
        </button>
      </div>

      <div className="coord-month-grid">
        {/* Weekday header row */}
        <div className="coord-month-weekdays">
          {orderedWeekdayKeys.map((key) => (
            <div key={key as string} className="coord-month-weekday">
              {t(key as never)}
            </div>
          ))}
        </div>

        {/* Calendar rows */}
        {weeks.map((week, wi) => (
          <div key={wi} className="coord-month-row">
            {week.map((iso) => {
              const isCurrentMonth = new Date(iso + "T00:00:00").getMonth() === month;
              const isToday = iso === today;
              const isSelected = iso === selectedDate;

              const cellClass = [
                "coord-month-cell",
                !isCurrentMonth ? "coord-month-cell--other" : "",
                isToday ? "coord-month-cell--today" : "",
                isSelected ? "coord-month-cell--selected" : "",
              ]
                .filter(Boolean)
                .join(" ");

              const dayNum = new Date(iso + "T00:00:00").getDate();

              return (
                <button
                  key={iso}
                  className={cellClass}
                  onClick={() => onSelectDay(iso)}
                  type="button"
                  aria-label={new Date(iso + "T00:00:00").toLocaleDateString(i18n.language, {
                    weekday: "long", day: "numeric", month: "long", year: "numeric",
                  })}
                  aria-pressed={isSelected}
                >
                  <span className="coord-month-day-num">{dayNum}</span>
                  {(() => {
                    const s = daySummary?.[iso];
                    if (!s || (s.events === 0 && s.tasks === 0 && s.routines === 0 && s.listItems === 0)) return null;
                    return (
                      <div className="month-cell-pips">
                        {s.events > 0 && (
                          <span className="month-cell-pip month-cell-pip--event">
                            <span className="month-cell-pip-glyph">◆</span>{s.events}
                          </span>
                        )}
                        {s.tasks > 0 && (
                          <span className="month-cell-pip month-cell-pip--task">
                            <span className="month-cell-pip-glyph">□</span>{s.tasks}
                          </span>
                        )}
                        {s.routines > 0 && (
                          <span className="month-cell-pip month-cell-pip--routine" aria-hidden="true" />
                        )}
                        {s.listItems > 0 && (
                          <span className="month-cell-pip month-cell-pip--list-item">
                            <span className="month-cell-pip-glyph">◇</span>{s.listItems}
                          </span>
                        )}
                      </div>
                    );
                  })()}
                </button>
              );
            })}
          </div>
        ))}
      </div>
    </div>
  );
}
