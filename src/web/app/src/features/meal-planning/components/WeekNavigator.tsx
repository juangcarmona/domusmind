import { useTranslation } from "react-i18next";

/** Format a "YYYY-MM-DD" date as a short localized label. */
// eslint-disable-next-line react-refresh/only-export-components -- the file exports shared constants next to its component; owner: juangcarmona; review: 2027-03-31
export function formatShortDate(iso: string): string {
  try {
    const d = new Date(iso + "T00:00:00");
    return d.toLocaleDateString(undefined, { month: "short", day: "numeric" });
  } catch {
    return iso;
  }
}

interface WeekNavigatorProps {
  weekStart: string;
  isCurrentWeek: boolean;
  onPrev: () => void;
  onCurrent: () => void;
  onNext: () => void;
}

/**
 * WeekNavigator — compact previous, week, next and current week control for the meal planning header.
 */
export function WeekNavigator({ weekStart, isCurrentWeek, onPrev, onCurrent, onNext }: WeekNavigatorProps) {
  const { t } = useTranslation("mealPlanning");
  const label = t("weekOf", { date: formatShortDate(weekStart) });

  return (
    <div className="mp-week-nav">
      <button
        type="button"
        className="mp-week-nav-btn"
        onClick={onPrev}
        aria-label={t("prevWeek")}
      >
        ‹
      </button>
      <span className="mp-week-nav-label">{label}</span>
      <button
        type="button"
        className="mp-week-nav-btn"
        onClick={onNext}
        aria-label={t("nextWeek")}
      >
        ›
      </button>
      {!isCurrentWeek && (
        <button type="button" className="btn btn-sm btn-ghost" onClick={onCurrent}>
          {t("currentWeek")}
        </button>
      )}
    </div>
  );
}
