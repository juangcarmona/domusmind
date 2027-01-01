import { createSlice, type PayloadAction } from "@reduxjs/toolkit";
import type { FamilyResponse, FamilyMemberResponse } from "../api/domusmindApi";
import {
  bootstrapHousehold,
  createFamily,
  fetchMembers,
  addMember,
  linkMemberAccount,
  updateMemberProfile,
  updateMember,
  updateHouseholdSettings,
} from "./householdThunks";

export {
  getStoredFamilyId,
  storeFamilyId,
  clearStoredFamilyId,
  bootstrapHousehold,
  createFamily,
  fetchMembers,
  addMember,
  inviteMember,
  linkMemberAccount,
  provisionMemberAccess,
  regeneratePassword,
  disableMemberAccess,
  enableMemberAccess,
  updateMemberProfile,
  updateMember,
  completeOnboarding,
  updateHouseholdSettings,
} from "./householdThunks";

interface HouseholdState {
  family: FamilyResponse | null;
  members: FamilyMemberResponse[];
  bootstrapStatus: "idle" | "loading" | "ready" | "needsOnboarding" | "error";
  error: string | null;
}

const initialState: HouseholdState = {
  family: null,
  members: [],
  bootstrapStatus: "idle",
  error: null,
};

const householdSlice = createSlice({
  name: "household",
  initialState,
  reducers: {
    householdTimeZoneConfirmed(state, { payload }: PayloadAction<{ familyId: string; timeZoneId: string }>) {
      if (state.family?.familyId === payload.familyId) state.family.timeZoneId = payload.timeZoneId;
    },
    resetHousehold(state) {
      state.family = null;
      state.members = [];
      state.bootstrapStatus = "needsOnboarding";
      state.error = null;
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(bootstrapHousehold.pending, (state) => {
        state.bootstrapStatus = "loading";
        state.error = null;
      })
      .addCase(bootstrapHousehold.fulfilled, (state, action) => {
        if (action.payload) {
          state.family = action.payload.family;
          state.members = action.payload.members;
          state.bootstrapStatus = "ready";
        } else {
          state.bootstrapStatus = "needsOnboarding";
        }
      })
      .addCase(bootstrapHousehold.rejected, (state, action) => {
        state.bootstrapStatus = "error";
        state.error = action.error.message ?? "Failed to load household";
      })
      .addCase(createFamily.fulfilled, (state, action) => {
        state.family = action.payload;
        state.members = [];
        state.bootstrapStatus = "needsOnboarding";
        state.error = null;
      })
      .addCase(createFamily.rejected, (state, action) => {
        state.error = action.payload as string;
      })
      .addCase(fetchMembers.fulfilled, (state, action) => {
        state.members = action.payload;
      })
      .addCase(addMember.fulfilled, (_state, _action) => {
        // Re-fetch to get full server-computed fields; fetchMembers dispatched by the thunk.
      })
      .addCase(updateMember.fulfilled, (state, action) => {
        const idx = state.members.findIndex((m) => m.memberId === action.payload.memberId);
        if (idx !== -1) {
          state.members[idx] = {
            ...state.members[idx],
            name: action.payload.name,
            role: action.payload.role,
            isManager: action.payload.isManager,
            birthDate: action.payload.birthDate,
          };
        }
      })
      .addCase(updateMemberProfile.fulfilled, (state, action) => {
        const idx = state.members.findIndex((m) => m.memberId === action.payload.memberId);
        if (idx !== -1) {
          state.members[idx] = {
            ...state.members[idx],
            preferredName: action.payload.preferredName,
            avatarIconId: action.payload.avatarIconId,
            avatarColorId: action.payload.avatarColorId,
          };
        }
      })
      .addCase(linkMemberAccount.fulfilled, (state, action) => {
        const idx = state.members.findIndex((m) => m.memberId === action.payload.memberId);
        if (idx !== -1) {
          state.members[idx] = {
            ...state.members[idx],
            authUserId: action.payload.authUserId,
          };
        }
      })
      .addCase(updateHouseholdSettings.fulfilled, (state, action) => {
        if (state.family) {
          state.family.name = action.payload.name;
          state.family.primaryLanguageCode = action.payload.primaryLanguageCode;
          state.family.firstDayOfWeek = action.payload.firstDayOfWeek;
          state.family.dateFormatPreference = action.payload.dateFormatPreference;
          state.family.timeZoneId = action.payload.timeZoneId;
          state.family.quietHoursStart = action.payload.quietHoursStart;
          state.family.quietHoursEnd = action.payload.quietHoursEnd;
          if (action.payload.iconPng !== undefined) state.family.iconPng = action.payload.iconPng;
        }
      });
  },
});

export const { resetHousehold, householdTimeZoneConfirmed } = householdSlice.actions;
export default householdSlice.reducer;
