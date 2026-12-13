import { configureStore } from "@reduxjs/toolkit";
import { expect, it, vi } from "vitest";
import { domusmindApi } from "../api/domusmindApi";
import { updateHouseholdSettings } from "./householdThunks";

vi.mock("../api/domusmindApi", () => ({
  domusmindApi: { updateFamilySettings: vi.fn() },
}));

it("sends the manager's official timezone to the settings API", async () => {
  const response = {
    familyId: "owned-fixture-household",
    name: "Fixture household",
    primaryLanguageCode: null,
    firstDayOfWeek: null,
    dateFormatPreference: null,
    timeZoneId: "Europe/Madrid",
  };
  vi.mocked(domusmindApi.updateFamilySettings).mockResolvedValue(response);
  const store = configureStore({ reducer: () => ({}) });
  const result = await store.dispatch(updateHouseholdSettings({
    familyId: response.familyId,
    name: response.name,
    timeZoneId: "Europe/Madrid",
  }));

  expect(domusmindApi.updateFamilySettings).toHaveBeenCalledWith(
    response.familyId, expect.objectContaining({ timeZoneId: "Europe/Madrid" }),
  );
  expect(updateHouseholdSettings.fulfilled.match(result)).toBe(true);
  expect(result.payload).toEqual(response);
});
