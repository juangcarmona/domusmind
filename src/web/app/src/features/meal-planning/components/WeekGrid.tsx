import { useTranslation } from "react-i18next";
import type { MealPlanDetail, MealSlotDetail } from "../../../api/types/mealPlanningTypes";
import { addDays, toIsoDate } from "../../agenda-today/utils/dateUtils";
import { MealSlotCell } from "./MealSlotCell";

interface WeekGridProps {
  plan: MealPlanDetail;
  selectedSlotKey: string | null; // "DayOfWeek:MealType" composite
  onSlotClick: (slot: MealSlotDetail) => void;
}

/**
 * WeekGrid — 7-column grid of meal slots, one column per day.
 * The plan lists its slots from the first day of its week and by meal, and the grid keeps that order.
 */
export function WeekGrid({ plan, selectedSlotKey, onSlotClick }: WeekGridProps) {
  const { t } = useTranslation("mealPlanning");
  const today = toIsoDate(new Date());
  const days = [...new Set(plan.slots.map((slot) => slot.dayOfWeek))]
    .map((name, index) => ({ name, isToday: addDays(plan.weekStart, index) === today }));

  return (
    <div className="mp-week-grid">
      {/* Day header row */}
      <div className="mp-week-grid-header">
        {days.map(({ name, isToday }) => (
          <div
            key={name}
            className={`mp-week-grid-day-header${isToday ? " mp-week-grid-day-header--today" : ""}`}
            aria-current={isToday ? "date" : undefined}
          >
            <span className="mp-week-grid-day-label-full">
              {t(`days.${name}` as Parameters<typeof t>[0])}
            </span>
            <span className="mp-week-grid-day-label-short">
              {t(`daysShort.${name}` as Parameters<typeof t>[0])}
            </span>
          </div>
        ))}
      </div>

      {/* Slot columns */}
      <div className="mp-week-grid-body">
        {days.map(({ name, isToday }) => (
          <div key={name} className={`mp-week-grid-day-col${isToday ? " mp-week-grid-day-col--today" : ""}`}>
            <div className="mp-week-grid-mobile-day" aria-current={isToday ? "date" : undefined}>
              {t(`days.${name}` as Parameters<typeof t>[0])}
            </div>
            {plan.slots.filter((slot) => slot.dayOfWeek === name).map((slot) => {
              const key = `${slot.dayOfWeek}:${slot.mealType}`;
              return (
                <MealSlotCell
                  key={key}
                  slot={slot}
                  selected={key === selectedSlotKey}
                  onClick={onSlotClick}
                />
              );
            })}
          </div>
        ))}
      </div>
    </div>
  );
}
