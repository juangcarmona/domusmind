import { useTranslation } from "react-i18next";
import { parseDaysOfMonth, skippedDays } from "../routineMonthDays";

export interface MonthDays {
  /** The days as the person wrote them, for example "1, 15". */
  text: string;
  /** Also the last day of the month, whichever it is. */
  lastDay: boolean;
  /** The person knows that the months without these days are skipped. */
  skipAccepted: boolean;
}

interface RoutineMonthDaysProps {
  value: MonthDays;
  /** The month of a yearly routine, 1 to 12, or null for a monthly one. */
  month: number | null;
  onChange: (value: MonthDays) => void;
}

/** The days of the month of a routine. It asks what to do when a day does not come every time, and never decides it alone. */
export function RoutineMonthDays({ value, month, onChange }: RoutineMonthDaysProps) {
  const { t } = useTranslation("routines");
  const skipped = skippedDays(value.text, month);
  const days = skipped.days.join(", ");

  return (
    <>
      <div className="form-group">
        <label htmlFor="routine-form-days-of-month">{t("daysOfMonthLabel")}</label>
        <input
          id="routine-form-days-of-month"
          className="form-control"
          type="text"
          value={value.text}
          onChange={(e) => onChange({ ...value, text: e.target.value, skipAccepted: false })}
          placeholder={t("daysOfMonthPlaceholder")}
        />
        <label className="routine-last-day">
          <input type="checkbox" checked={value.lastDay} onChange={(e) => onChange({ ...value, lastDay: e.target.checked })} />
          {t("lastDayOfMonth")}
        </label>
      </div>
      {skipped.days.length > 0 && (
        <fieldset className="form-group routine-short-months">
          <legend>{t("shortMonthQuestion", { days })}</legend>
          <label>
            <input
              type="radio"
              name="routine-short-months"
              required
              checked={false}
              onChange={() => onChange({
                text: parseDaysOfMonth(value.text).filter((day) => !skipped.days.includes(day)).join(", "),
                lastDay: true,
                skipAccepted: false,
              })}
            />
            {t("shortMonthLastDay")}
          </label>
          {!skipped.never && (
            <label>
              <input
                type="radio"
                name="routine-short-months"
                required
                checked={value.skipAccepted}
                onChange={() => onChange({ ...value, skipAccepted: true })}
              />
              {t("shortMonthSkip", { days })}
            </label>
          )}
        </fieldset>
      )}
    </>
  );
}
