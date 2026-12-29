import { describe, expect, it } from "vitest";
import { skippedDays } from "./routineMonthDays";

describe("skippedDays", () => {
  it("finds the days that some months do not have", () => {
    expect(skippedDays("1, 15, 28", null)).toEqual({ days: [], never: false });
    expect(skippedDays("31, 1, 30", null)).toEqual({ days: [30, 31], never: false });
  });

  it("looks only at the month of a yearly routine", () => {
    expect(skippedDays("31", 5)).toEqual({ days: [], never: false });
    expect(skippedDays("29", 2)).toEqual({ days: [29], never: false });
    expect(skippedDays("31", 4)).toEqual({ days: [31], never: true });
  });
});
