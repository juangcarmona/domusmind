import { createSlice, createAsyncThunk } from "@reduxjs/toolkit";
import {
  domusmindApi,
  type HouseholdAreaItem,
} from "../api/domusmindApi";

interface AreasState {
  items: HouseholdAreaItem[];
  status: "idle" | "loading" | "success" | "error";
  error: string | null;
}

const initialState: AreasState = {
  items: [],
  status: "idle",
  error: null,
};

export const fetchAreas = createAsyncThunk(
  "areas/fetch",
  async (request: string | { familyId: string; archivedOnly?: boolean }, { rejectWithValue }) => {
    try {
      const familyId = typeof request === "string" ? request : request.familyId;
      const archivedOnly = typeof request === "string" ? false : request.archivedOnly ?? false;
      const res = await domusmindApi.getAreas(familyId, archivedOnly);
      return res.areas;
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to load areas",
      );
    }
  },
);

export const updateAreaColor = createAsyncThunk(
  "areas/updateColor",
  async (
    { areaId, color }: { areaId: string; color: string },
    { rejectWithValue },
  ) => {
    try {
      const res = await domusmindApi.updateAreaColor(areaId, { color });
      return { areaId: res.responsibilityDomainId, color: res.color };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to update area color",
      );
    }
  },
);
export const createArea = createAsyncThunk(
  "areas/create",
  async (
    { familyId, name, color, owner }: { familyId: string; name: string; color?: string; owner?: { memberId: string; name: string } | null },
    { rejectWithValue },
  ) => {
    try {
      const res = await domusmindApi.createArea({ name, familyId, color, primaryOwnerId: owner?.memberId ?? null });
      return {
        areaId: res.responsibilityDomainId,
        name: res.name,
        color: res.color,
        primaryOwnerId: owner?.memberId ?? null,
        primaryOwnerName: owner?.name ?? null,
        secondaryOwnerIds: [],
        isArchived: false,
      } as HouseholdAreaItem;
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to create area",
      );
    }
  },
);

export const archiveArea = createAsyncThunk(
  "areas/archive",
  async ({ areaId, familyId }: { areaId: string; familyId: string }, { dispatch, rejectWithValue }) => {
    try {
      await domusmindApi.archiveArea(areaId);
      await dispatch(fetchAreas(familyId));
      return areaId;
    } catch (err: unknown) {
      return rejectWithValue((err as { message?: string }).message ?? "Failed to archive area");
    }
  },
);

export const restoreArea = createAsyncThunk(
  "areas/restore",
  async (areaId: string, { rejectWithValue }) => {
    try {
      await domusmindApi.restoreArea(areaId);
      return areaId;
    } catch (err: unknown) {
      return rejectWithValue((err as { message?: string }).message ?? "Failed to restore area");
    }
  },
);

export const assignPrimaryOwner = createAsyncThunk(
  "areas/assignPrimary",
  async (
    { areaId, memberId, familyId }: { areaId: string; memberId: string; familyId: string },
    { rejectWithValue, dispatch },
  ) => {
    try {
      await domusmindApi.assignPrimaryOwner(areaId, { memberId });
      dispatch(fetchAreas(familyId));
      return { areaId, memberId };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to assign owner",
      );
    }
  },
);

export const assignSecondaryOwner = createAsyncThunk(
  "areas/assignSecondary",
  async (
    { areaId, memberId, familyId }: { areaId: string; memberId: string; familyId: string },
    { rejectWithValue, dispatch },
  ) => {
    try {
      await domusmindApi.assignSecondaryOwner(areaId, { memberId });
      dispatch(fetchAreas(familyId));
      return { areaId, memberId };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to assign supporter",
      );
    }
  },
);

export const removeSecondaryOwner = createAsyncThunk(
  "areas/removeSecondary",
  async (
    { areaId, memberId, familyId }: { areaId: string; memberId: string; familyId: string },
    { rejectWithValue, dispatch },
  ) => {
    try {
      await domusmindApi.removeSecondaryOwner(areaId, memberId);
      dispatch(fetchAreas(familyId));
      return { areaId, memberId };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to remove supporter",
      );
    }
  },
);

export const transferArea = createAsyncThunk(
  "areas/transfer",
  async (
    {
      areaId,
      newPrimaryOwnerId,
      familyId,
    }: { areaId: string; newPrimaryOwnerId: string; familyId: string },
    { rejectWithValue, dispatch },
  ) => {
    try {
      await domusmindApi.transferArea(areaId, { newPrimaryOwnerId });
      dispatch(fetchAreas(familyId));
      return { areaId, newPrimaryOwnerId };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to transfer area",
      );
    }
  },
);

export const renameArea = createAsyncThunk(
  "areas/rename",
  async (
    { areaId, name }: { areaId: string; name: string },
    { rejectWithValue },
  ) => {
    try {
      const res = await domusmindApi.renameArea(areaId, { name });
      return { areaId: res.responsibilityDomainId, name: res.name };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to rename area",
      );
    }
  },
);

const areasSlice = createSlice({
  name: "areas",
  initialState,
  reducers: {},
  extraReducers: (builder) => {
    builder
      .addCase(fetchAreas.pending, (state) => {
        state.status = "loading";
        state.error = null;
      })
      .addCase(fetchAreas.fulfilled, (state, action) => {
        state.items = action.payload;
        state.status = "success";
      })
      .addCase(fetchAreas.rejected, (state, action) => {
        state.status = "error";
        state.error = action.payload as string;
      })
      .addCase(createArea.fulfilled, (state, action) => {
        state.items.push(action.payload);
      })
      .addCase(renameArea.fulfilled, (state, action) => {
        const { areaId, name } = action.payload;
        const item = state.items.find((a) => a.areaId === areaId);
        if (item) item.name = name;
      })
      .addCase(updateAreaColor.fulfilled, (state, action) => {
        const { areaId, color } = action.payload;
        const item = state.items.find((a) => a.areaId === areaId);
        if (item) item.color = color;
      })
      .addCase(archiveArea.fulfilled, (state, action) => {
        const item = state.items.find((a) => a.areaId === action.payload);
        if (item) item.isArchived = true;
      });
  },
});

export default areasSlice.reducer;
