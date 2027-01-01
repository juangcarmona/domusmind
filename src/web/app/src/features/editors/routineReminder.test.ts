import { describe, expect, it } from "vitest";
import { validReminder } from "./routineReminder";

describe("routine reminders", () => {
  it("only allows a lead time with a start and a positive interval", () => {
    expect(validReminder({ minutesBefore: 60 }, "17:00")).toBe(true);
    expect(validReminder({ minutesBefore: 60 }, "")).toBe(false);
    expect(validReminder({ minutesBefore: 0 }, "17:00")).toBe(false);
  });

  it("compares API times at their original precision", () => {
    expect(validReminder({ at: "16:00:00" }, "17:00")).toBe(true);
    expect(validReminder({ at: "17:00:00" }, "17:00:30")).toBe(true);
    expect(validReminder({ at: "17:00:00" }, "17:00")).toBe(false);
    expect(validReminder({ at: "17:00" }, "17:00:00")).toBe(false);
  });

  it("checks a same-day time against the edited start", () => {
    expect(validReminder({ at: "16:00" }, "17:00")).toBe(true);
    expect(validReminder({ at: "16:00" }, "16:00")).toBe(false);
    expect(validReminder({ at: "16:00" }, "15:00")).toBe(false);
    expect(validReminder({ at: "16:00", previousDay: true }, "15:00")).toBe(true);
    expect(validReminder({ at: "16:00" }, "")).toBe(true);
  });
});
