import { configureStore } from "@reduxjs/toolkit";
import { expect, it, vi } from "vitest";
import { domusmindApi } from "../api/domusmindApi";
import { updateHouseholdSettings, updateMember } from "./householdThunks";

vi.mock("../api/domusmindApi", () => ({
  domusmindApi: { updateFamilySettings: vi.fn(), updateMember: vi.fn() },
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

it("preserves the pet restriction code for a translated message", async () => {
  vi.mocked(domusmindApi.updateMember).mockRejectedValue({ code: "pet_conversion_restricted", message: "English fallback" });
  const store = configureStore({ reducer: () => ({}) });
  const result = await store.dispatch(updateMember({ familyId: "family", memberId: "member", name: "Pet", role: "Pet", isManager: false, birthDate: null }));
  expect(result.payload).toBe("pet_conversion_restricted");
});
