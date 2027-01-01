import { renderToStaticMarkup } from "react-dom/server";
import { expect, it, vi } from "vitest";
import { RoutineReminderFields } from "./components/RoutineReminderFields";
import { reminderForSave } from "./routineReminder";

vi.mock("react-i18next", () => ({
  useTranslation: () => ({ t: (key: string) => key, i18n: { language: "en" } }),
}));

const value = { at: "07:00", atItsOwnTime: true, ownTimeDate: "2027-01-07" };
const preview = { inQuietHours: true, fallsAt: "07:00", sentAt: "08:00", daysBefore: 0, canChooseOwnTime: true };

it("shows the usual delivery time alongside the one-day choice", () => {
  const view = renderToStaticMarkup(<RoutineReminderFields start="10:00" value={value}
    onChange={() => {}} timing={{ preview, failed: false }} />);
  expect(view).toContain("reminder.quiet");
  expect(view).toContain(value.ownTimeDate);
});

it("drops a hidden quiet hours exception when saving after quiet hours change", () => {
  expect(reminderForSave(value, false)).toEqual({ at: "07:00", atItsOwnTime: false, ownTimeDate: null });
  expect(reminderForSave(value, true)).toEqual(value);
});
