import { expect, it, vi } from "vitest";
import { useRemovalPermission } from "./useRemovalPermission";

vi.mock("../store/hooks", () => ({ useAppSelector: vi.fn() }));

import { useAppSelector } from "../store/hooks";

it.each([
  ["Adult", null, true],
  ["Adult", "other", true],
  ["Child", "own", true],
  ["Child", "other", false],
  ["Child", null, false],
  ["Child", undefined, false],
  ["Pet", "own", false],
] as const)("checks the %s member against creator %s", (role, creator, expected) => {
  vi.mocked(useAppSelector).mockReturnValue({ role, memberId: "own" });
  expect(useRemovalPermission()(creator)).toBe(expected);
});

it("hides removal while the current member is unknown", () => {
  vi.mocked(useAppSelector).mockReturnValue(undefined);
  expect(useRemovalPermission()("own")).toBe(false);
});
