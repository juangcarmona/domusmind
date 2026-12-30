import { describe, expect, it } from "vitest";
import { buildCalendarGrid } from "../../agenda/utils/agendaDateGrid";
import { addMonths } from "./dateUtils";

describe("the months of the Agenda", () => {
  it("goes through every month from a day that some of them do not have", () => {
    expect(addMonths("2027-01-31", 1)).toBe("2027-02-28");
    expect(addMonths("2027-03-31", -1)).toBe("2027-02-28");
    expect(addMonths("2026-12-30", 2)).toBe("2027-02-28");
    expect(addMonths("2026-12-30", 1)).toBe("2027-01-30");
    expect(addMonths("2028-01-30", 1)).toBe("2028-02-29");
  });

  it("puts each day under its day of the week", () => {
    const weeks = buildCalendarGrid(2027, 0, "monday");

    expect(weeks[0][0]).toBe("2026-12-28");
    expect(weeks[2][2]).toBe("2027-01-13");
    expect(weeks.at(-1)!.at(-1)).toBe("2027-01-31");
    expect(buildCalendarGrid(2027, 0, "sunday")[0][0]).toBe("2026-12-27");
  });
});
