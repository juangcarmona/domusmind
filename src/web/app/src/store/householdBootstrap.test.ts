import { configureStore } from "@reduxjs/toolkit";
import { beforeEach, expect, it, vi } from "vitest";
import { domusmindApi, type FamilyResponse, type FamilyMemberResponse } from "../api/domusmindApi";
import household, { bootstrapHousehold, completeOnboarding } from "./householdSlice";

vi.mock("../api/domusmindApi", () => ({ domusmindApi: {
  getMyFamily: vi.fn(), getMembers: vi.fn(), completeOnboarding: vi.fn(),
} }));
const family: FamilyResponse = {
  familyId: "fixture-family", name: "Fixture household", primaryLanguageCode: null,
  createdAtUtc: "2027-01-01T00:00:00Z", memberCount: 1,
  firstDayOfWeek: null, dateFormatPreference: null,
};
const founder: FamilyMemberResponse = {
  memberId: "founder", familyId: family.familyId, name: "Alex", preferredName: null,
  role: "Adult", isManager: true, birthDate: null, joinedAtUtc: family.createdAtUtc,
  authUserId: "fixture-user", accessStatus: "Active", linkedEmail: null,
  isCurrentUser: true, hasAccount: true, canGrantAccess: false, canEdit: true,
  avatarInitial: "A", avatarIconId: null, avatarColorId: null,
};
const makeStore = () => configureStore({ reducer: { household } });
beforeEach(() => {
  vi.resetAllMocks();
  vi.stubGlobal("localStorage", { setItem: vi.fn() });
  vi.mocked(domusmindApi.getMyFamily).mockResolvedValue(family);
  vi.mocked(domusmindApi.getMembers).mockResolvedValue([founder]);
});
it.each([new TypeError("Failed to fetch"), { status: 401 }, { status: 403 }, { status: 500 }])(
  "shows an error for a family lookup failure: %o", async (error) => {
    vi.mocked(domusmindApi.getMyFamily).mockRejectedValue(error);
    const store = makeStore();
    await store.dispatch(bootstrapHousehold());
    expect(store.getState().household.bootstrapStatus).toBe("error");
    expect(domusmindApi.getMembers).not.toHaveBeenCalled();
  },
);
it("only a family lookup 404 starts onboarding", async () => {
  vi.mocked(domusmindApi.getMyFamily).mockRejectedValue({ status: 404 });
  const store = makeStore();
  await store.dispatch(bootstrapHousehold());
  expect(store.getState().household.bootstrapStatus).toBe("needsOnboarding");
});
it.each([{ status: 404 }, { status: 500 }, new TypeError("Offline")])(
  "keeps a member lookup failure out of onboarding: %o", async (error) => {
    vi.mocked(domusmindApi.getMembers).mockRejectedValue(error);
    const store = makeStore();
    await store.dispatch(bootstrapHousehold());
    expect(store.getState().household.bootstrapStatus).toBe("error");
  },
);
it("can retry bootstrap after a network failure", async () => {
  vi.mocked(domusmindApi.getMyFamily).mockRejectedValueOnce(new TypeError("Offline"));
  const store = makeStore();
  await store.dispatch(bootstrapHousehold());
  expect(store.getState().household.bootstrapStatus).toBe("error");
  await store.dispatch(bootstrapHousehold());
  expect(store.getState().household).toMatchObject({ bootstrapStatus: "ready", family, members: [founder], error: null });
});
// SB-FAMILY-HOUSEHOLD-CREATED: the creator remains the household's first manager.
it("reloads server-computed founder identity and access after onboarding", async () => {
  vi.mocked(domusmindApi.completeOnboarding).mockResolvedValue({ familyId: family.familyId, familyName: family.name, members: [] });
  const store = makeStore();
  await store.dispatch(completeOnboarding({ familyId: family.familyId, selfName: founder.name }));
  expect(domusmindApi.getMembers).toHaveBeenCalledWith(family.familyId);
  expect(store.getState().household.members).toEqual([founder]);
  expect(store.getState().household.bootstrapStatus).toBe("ready");
});

it("retries a failed post-onboarding read without completing onboarding twice", async () => {
  vi.mocked(domusmindApi.completeOnboarding).mockResolvedValue({ familyId: family.familyId, familyName: family.name, members: [] });
  vi.mocked(domusmindApi.getMembers).mockRejectedValueOnce(new TypeError("Offline"));
  const store = makeStore();
  await store.dispatch(completeOnboarding({ familyId: family.familyId, selfName: founder.name }));
  expect(store.getState().household.bootstrapStatus).toBe("error");
  await store.dispatch(bootstrapHousehold());
  expect(store.getState().household.members).toEqual([founder]);
  expect(store.getState().household.bootstrapStatus).toBe("ready");
  expect(domusmindApi.completeOnboarding).toHaveBeenCalledTimes(1);
});
