import { createSlice, createAsyncThunk, type PayloadAction } from "@reduxjs/toolkit";
import { listsApi } from "../api/listsApi";
import type { ApiError } from "../api/request";
import type { AppDispatch, RootState } from "./index";
import type {
  SharedListSummary,
  SharedListItemDetail,
  GetSharedListDetailResponse,
} from "../api/types/listTypes";
// ── State ────────────────────────────────────────────────────────────────────

interface SharedListsState {
  // Index: all lists for the current family
  lists: SharedListSummary[];
  listsStatus: "idle" | "loading" | "success" | "error";
  listsError: string | null;

  // Detail: currently open list
  detail: GetSharedListDetailResponse | null;
  detailStatus: "idle" | "loading" | "success" | "error";
  detailError: string | null;
  detailListId: string | null;
  detailRequestId: string | null;
  itemWrites: Record<string, string>;
  itemWriteError: { listId: string; operation: "toggle" | "remove" | "edit" } | null;

  // Mutation ops
  createStatus: "idle" | "loading" | "error";
  addItemStatus: "idle" | "loading" | "error";
}

const initialState: SharedListsState = {
  lists: [],
  listsStatus: "idle",
  listsError: null,

  detail: null,
  detailStatus: "idle",
  detailError: null,
  detailListId: null,
  detailRequestId: null,
  itemWrites: {},
  itemWriteError: null,

  createStatus: "idle",
  addItemStatus: "idle",
};

// ── Thunks ───────────────────────────────────────────────────────────────────

export const fetchFamilySharedLists = createAsyncThunk(
  "sharedLists/fetchAll",
  async (familyId: string, { rejectWithValue }) => {
    try {
      const res = await listsApi.getFamilyLists(familyId);
      return res.lists;
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to load shared lists",
      );
    }
  },
);

export const fetchSharedListDetail = createAsyncThunk(
  "sharedLists/fetchDetail",
  async (listId: string, { rejectWithValue }) => {
    try {
      return await listsApi.getSharedListDetail(listId);
    } catch (err: unknown) {
      const { message, status } = err as Partial<ApiError>;
      return rejectWithValue({ message: message ?? "Failed to load list detail", status });
    }
  },
);

export const refreshSharedListDetail = (listId: string) =>
  (dispatch: AppDispatch, getState: () => RootState) => {
    if (getState().lists.detailListId === listId)
      return dispatch(fetchSharedListDetail(listId));
  };

export const createSharedList = createAsyncThunk(
  "sharedLists/create",
  async (
    { familyId, name, kind }: { familyId: string; name: string; kind: string },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.createSharedList({ familyId, name, kind });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to create list",
      );
    }
  },
);

export const addItemToSharedList = createAsyncThunk(
  "sharedLists/addItem",
  async (
    { listId, name }: { listId: string; name: string },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.addItemToSharedList(listId, { name });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to add item",
      );
    }
  },
);

type ItemTarget = { listId: string; itemId: string };

function canWriteItem({ listId, itemId }: ItemTarget, { getState }: { getState: () => RootState }) {
  const state = getState().lists;
  return state.detailListId === listId && !state.itemWrites[itemId];
}

function reconcileItemWrite(listId: string, dispatch: AppDispatch, getState: () => RootState) {
  void dispatch(refreshSharedListDetail(listId));
  const familyId = getState().household.family?.familyId;
  if (familyId) void dispatch(fetchFamilySharedLists(familyId));
}

export const toggleSharedListItem = createAsyncThunk<
  Awaited<ReturnType<typeof listsApi.toggleSharedListItem>>,
  ItemTarget & { checked: boolean },
  { state: RootState; dispatch: AppDispatch }
>(
  "sharedLists/toggleItem",
  async ({ listId, itemId, checked }, { dispatch, getState }) => {
    try {
      return await listsApi.toggleSharedListItem(listId, itemId, { checked });
    } catch (error) {
      reconcileItemWrite(listId, dispatch, getState);
      throw error;
    }
  },
  { condition: canWriteItem },
);

type ItemWriteThunkConfig = { state: RootState; dispatch: AppDispatch };

export const updateSharedListItem = createAsyncThunk<
  Awaited<ReturnType<typeof listsApi.updateSharedListItem>>,
  ItemTarget & { name: string; quantity?: string | null; note?: string | null },
  ItemWriteThunkConfig
>(
  "sharedLists/updateItem",
  async ({ listId, itemId, name, quantity, note }, { dispatch, getState }) => {
    try {
      return await listsApi.updateSharedListItem(listId, itemId, { name, quantity, note });
    } catch (error) {
      reconcileItemWrite(listId, dispatch, getState);
      throw error;
    }
  },
  { condition: canWriteItem },
);

export const removeSharedListItem = createAsyncThunk<
  ItemTarget, ItemTarget, { state: RootState; dispatch: AppDispatch }
>(
  "sharedLists/removeItem",
  async ({ listId, itemId }, { dispatch, getState }) => {
    try {
      await listsApi.removeSharedListItem(listId, itemId);
      return { listId, itemId };
    } catch (error) {
      reconcileItemWrite(listId, dispatch, getState);
      throw error;
    }
  },
  { condition: canWriteItem },
);

export const renameSharedList = createAsyncThunk(
  "sharedLists/rename",
  async (
    { listId, name }: { listId: string; name: string },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.renameSharedList(listId, { name });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to rename list",
      );
    }
  },
);

export const deleteSharedList = createAsyncThunk(
  "sharedLists/delete",
  async (listId: string, { rejectWithValue }) => {
    try {
      await listsApi.deleteSharedList(listId);
      return listId;
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to delete list",
      );
    }
  },
);

export const updateSharedListMetadata = createAsyncThunk(
  "sharedLists/updateMetadata",
  async (
    {
      listId,
      name,
      areaId,
      clearArea,
      linkedPlanId,
      clearLinkedPlan,
      kind,
      color,
      clearColor,
    }: {
      listId: string;
      name?: string | null;
      areaId?: string | null;
      clearArea?: boolean;
      linkedPlanId?: string | null;
      clearLinkedPlan?: boolean;
      kind?: string | null;
      color?: string | null;
      clearColor?: boolean;
    },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.updateSharedList(listId, {
        name,
        areaId,
        clearArea,
        linkedPlanId,
        clearLinkedPlan,
        kind,
        color,
        clearColor,
      });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to update list",
      );
    }
  },
);

export const linkSharedListToEvent = createAsyncThunk(
  "sharedLists/linkToEvent",
  async (
    { listId, eventId }: { listId: string; eventId: string },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.linkSharedList(listId, {
        linkedEntityType: "CalendarEvent",
        linkedEntityId: eventId,
      });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to link list",
      );
    }
  },
);

export const unlinkSharedList = createAsyncThunk(
  "sharedLists/unlink",
  async (listId: string, { rejectWithValue }) => {
    try {
      await listsApi.unlinkSharedList(listId);
      return listId;
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to unlink list",
      );
    }
  },
);

export const reorderSharedListItems = createAsyncThunk(
  "sharedLists/reorderItems",
  async (
    { listId, itemIds }: { listId: string; itemIds: string[] },
    { rejectWithValue },
  ) => {
    try {
      await listsApi.reorderSharedListItems(listId, { itemIds });
      return { itemIds };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to reorder items",
      );
    }
  },
);

export const setItemImportance = createAsyncThunk<
  Awaited<ReturnType<typeof listsApi.setItemImportance>>,
  ItemTarget & { importance: boolean },
  ItemWriteThunkConfig
>(
  "sharedLists/setItemImportance",
  async ({ listId, itemId, importance }, { dispatch, getState }) => {
    try {
      return await listsApi.setItemImportance(listId, itemId, { importance });
    } catch (error) {
      reconcileItemWrite(listId, dispatch, getState);
      throw error;
    }
  },
  { condition: canWriteItem },
);

export const setItemTemporal = createAsyncThunk(
  "sharedLists/setItemTemporal",
  async (
    { listId, itemId, dueDate, reminder, repeat, clearDueDate, clearReminder, clearRepeat }: {
      listId: string; itemId: string;
      dueDate?: string | null; reminder?: string | null; repeat?: string | null;
      clearDueDate?: boolean; clearReminder?: boolean; clearRepeat?: boolean;
    },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.setItemTemporal(listId, itemId, {
        dueDate, reminder, repeat, clearDueDate, clearReminder, clearRepeat,
      });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to set temporal fields",
      );
    }
  },
);

export const clearItemTemporal = createAsyncThunk(
  "sharedLists/clearItemTemporal",
  async (
    { listId, itemId }: { listId: string; itemId: string },
    { rejectWithValue },
  ) => {
    try {
      const res = await listsApi.clearItemTemporal(listId, itemId);
      return { ...res, itemId };
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to clear temporal fields",
      );
    }
  },
);

export const setItemContext = createAsyncThunk(
  "sharedLists/setItemContext",
  async (
    { listId, itemId, itemAreaId, targetMemberId }: {
      listId: string;
      itemId: string;
      itemAreaId?: string | null;
      targetMemberId?: string | null;
    },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.setItemContext(listId, itemId, { itemAreaId, targetMemberId });
    } catch (err: unknown) {
      return rejectWithValue(
        (err as { message?: string }).message ?? "Failed to set item context",
      );
    }
  },
);

// ── Slice ────────────────────────────────────────────────────────────────────

const listsSlice = createSlice({
  name: "lists",
  initialState,
  reducers: {
    // Optimistic temporal: update temporal fields immediately
    optimisticSetTemporal(state, action: PayloadAction<{
      itemId: string;
      dueDate?: string | null;
      reminder?: string | null;
      repeat?: string | null;
    }>) {
      if (!state.detail) return;
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (!item) return;
      if (action.payload.dueDate !== undefined) item.dueDate = action.payload.dueDate;
      if (action.payload.reminder !== undefined) item.reminder = action.payload.reminder;
      if (action.payload.repeat !== undefined) item.repeat = action.payload.repeat;
    },
    // Optimistic clear temporal
    optimisticClearTemporal(state, action: PayloadAction<{ itemId: string }>) {
      if (!state.detail) return;
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (item) { item.dueDate = null; item.reminder = null; item.repeat = null; }
    },
    // Optimistic set item context (area + member)
    optimisticSetItemContext(state, action: PayloadAction<{ itemId: string; itemAreaId?: string | null; targetMemberId?: string | null }>) {
      if (!state.detail) return;
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (!item) return;
      if (action.payload.itemAreaId !== undefined) item.itemAreaId = action.payload.itemAreaId;
      if (action.payload.targetMemberId !== undefined) item.targetMemberId = action.payload.targetMemberId;
    },
    // Optimistic reorder: update item orders immediately in detail
    optimisticReorderItems(state, action: PayloadAction<{ itemIds: string[] }>) {
      if (!state.detail) return;
      action.payload.itemIds.forEach((id, index) => {
        const item = state.detail!.items.find((i) => i.itemId === id);
        if (item) item.order = index + 1;
      });
    },
    clearDetail(state) {
      state.detail = null;
      state.detailStatus = "idle";
      state.detailError = null;
      state.detailListId = null;
      state.detailRequestId = null;
      state.itemWriteError = null;
    },
  },
  extraReducers: (builder) => {
    // fetchFamilySharedLists
    builder
      .addCase(fetchFamilySharedLists.pending, (state) => {
        state.listsStatus = "loading";
        state.listsError = null;
      })
      .addCase(fetchFamilySharedLists.fulfilled, (state, action) => {
        state.listsStatus = "success";
        state.lists = action.payload;
      })
      .addCase(fetchFamilySharedLists.rejected, (state, action) => {
        state.listsStatus = "error";
        state.listsError = action.payload as string;
      });

    // fetchSharedListDetail
    builder
      .addCase(fetchSharedListDetail.pending, (state, action) => {
        if (state.detailListId !== action.meta.arg) {
          state.detail = null;
          state.itemWriteError = null;
        }
        state.detailListId = action.meta.arg;
        state.detailRequestId = action.meta.requestId;
        state.detailStatus = "loading";
        state.detailError = null;
      })
      .addCase(fetchSharedListDetail.fulfilled, (state, action) => {
        if (state.detailRequestId !== action.meta.requestId) return;
        state.detailRequestId = null;
        state.detailStatus = "success";
        state.detail = action.payload;
      })
      .addCase(fetchSharedListDetail.rejected, (state, action) => {
        if (state.detailRequestId !== action.meta.requestId) return;
        state.detailRequestId = null;
        state.detailStatus = "error";
        const error = action.payload as { message?: string; status?: number } | undefined;
        state.detailError = error?.message ?? "Failed to load list detail";
        if (error?.status === 401 || error?.status === 403 || error?.status === 404)
          state.detail = null;
      });

    // createSharedList - add to index on success
    builder
      .addCase(createSharedList.pending, (state) => {
        state.createStatus = "loading";
      })
      .addCase(createSharedList.fulfilled, (state, action) => {
        state.createStatus = "idle";
        state.lists.push({
          id: action.payload.listId,
          name: action.payload.name,
          kind: action.payload.kind,
          areaId: action.payload.areaId,
          linkedPlanId: action.payload.linkedPlanId,
          linkedEntityType: action.payload.linkedPlanId ? "CalendarEvent" : null,
          linkedEntityId: action.payload.linkedPlanId,
          itemCount: 0,
          uncheckedCount: 0,
        });
      })
      .addCase(createSharedList.rejected, (state) => {
        state.createStatus = "error";
      });

    // addItemToSharedList - append to detail on success
    builder
      .addCase(addItemToSharedList.pending, (state) => {
        state.addItemStatus = "loading";
      })
      .addCase(addItemToSharedList.fulfilled, (state, action) => {
        state.addItemStatus = "idle";
        if (state.detail?.listId === action.payload.listId) {
          if (state.detail.items.some((item) => item.itemId === action.payload.itemId)) return;
          const newItem: SharedListItemDetail = {
            itemId: action.payload.itemId,
            name: action.payload.name,
            checked: action.payload.checked,
            quantity: action.payload.quantity,
            note: action.payload.note,
            order: action.payload.order,
            importance: action.payload.importance,
            dueDate: action.payload.dueDate,
            reminder: action.payload.reminder,
            repeat: action.payload.repeat,
            updatedAtUtc: new Date().toISOString(),
            updatedByMemberId: null,
            itemAreaId: null,
            targetMemberId: null,
          };
          state.detail.items.push(newItem);
        }
        // Update index summary counts
        const summary = state.lists.find((l) => l.id === action.payload.listId);
        if (summary) {
          summary.itemCount += 1;
          if (!action.payload.checked) summary.uncheckedCount += 1;
        }
      })
      .addCase(addItemToSharedList.rejected, (state) => {
        state.addItemStatus = "error";
      });

    builder
      .addCase(toggleSharedListItem.pending, (state, action) => {
        state.itemWrites[action.meta.arg.itemId] = action.meta.requestId;
        state.itemWriteError = null;
      })
      .addCase(toggleSharedListItem.rejected, (state, action) => {
        const { itemId, listId } = action.meta.arg;
        if (state.itemWrites[itemId] !== action.meta.requestId) return;
        delete state.itemWrites[itemId];
        if (state.detailListId === listId) state.itemWriteError = { listId, operation: "toggle" };
      })
      .addCase(toggleSharedListItem.fulfilled, (state, action) => {
        const { itemId, listId } = action.meta.arg;
        delete state.itemWrites[itemId];
        if (state.detail?.listId === listId) {
          const item = state.detail.items.find((candidate) => candidate.itemId === itemId);
          if (item) item.checked = action.payload.checked;
          state.detail.uncheckedCount = action.payload.uncheckedCount;
          state.detailRequestId = null;
          state.detailStatus = "success";
        }
        const summary = state.lists.find((list) => list.id === listId);
        if (summary) summary.uncheckedCount = action.payload.uncheckedCount;
      });

    // updateSharedListItem - sync confirmed name from server
    builder
      .addCase(updateSharedListItem.pending, (state, action) => {
        state.itemWrites[action.meta.arg.itemId] = action.meta.requestId;
        state.itemWriteError = null;
      })
      .addCase(updateSharedListItem.rejected, (state, action) => {
        const { listId, itemId } = action.meta.arg;
        if (state.itemWrites[itemId] !== action.meta.requestId) return;
        delete state.itemWrites[itemId];
        if (state.detailListId === listId) state.itemWriteError = { listId, operation: "edit" };
      })
      .addCase(updateSharedListItem.fulfilled, (state, action) => {
        const { listId, itemId } = action.meta.arg;
        delete state.itemWrites[itemId];
        if (state.detail?.listId !== listId) return;
        state.detailRequestId = null;
        state.detailStatus = "success";
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (item) {
        item.name = action.payload.name;
        item.quantity = action.payload.quantity;
        item.note = action.payload.note;
        item.importance = action.payload.importance;
        item.dueDate = action.payload.dueDate;
        item.reminder = action.payload.reminder;
        item.repeat = action.payload.repeat;
        item.updatedAtUtc = action.payload.updatedAtUtc;
      }
    });

    builder
      .addCase(removeSharedListItem.pending, (state, action) => {
        state.itemWrites[action.meta.arg.itemId] = action.meta.requestId;
        state.itemWriteError = null;
      })
      .addCase(removeSharedListItem.rejected, (state, action) => {
        const { itemId, listId } = action.meta.arg;
        if (state.itemWrites[itemId] !== action.meta.requestId) return;
        delete state.itemWrites[itemId];
        if (state.detailListId === listId) state.itemWriteError = { listId, operation: "remove" };
      })
      .addCase(removeSharedListItem.fulfilled, (state, action) => {
        const { listId, itemId } = action.payload;
        delete state.itemWrites[itemId];
        if (state.detail?.listId !== listId) return;
        state.detail.items = state.detail.items.filter((item) => item.itemId !== itemId);
        state.detail.uncheckedCount = state.detail.items.filter((item) => !item.checked).length;
        state.detailRequestId = null;
        state.detailStatus = "success";
        const summary = state.lists.find((list) => list.id === listId);
        if (summary) {
          summary.itemCount = state.detail.items.length;
          summary.uncheckedCount = state.detail.uncheckedCount;
        }
      });

    // renameSharedList - update name in detail and index
    builder.addCase(renameSharedList.fulfilled, (state, action) => {
      if (state.detail?.listId === action.payload.listId) {
        state.detail.name = action.payload.name;
      }
      const summary = state.lists.find((l) => l.id === action.payload.listId);
      if (summary) summary.name = action.payload.name;
    });

    // updateSharedListMetadata - sync list-level metadata
    builder.addCase(updateSharedListMetadata.fulfilled, (state, action) => {
      if (state.detail?.listId === action.payload.listId) {
        state.detail.name = action.payload.name;
        state.detail.areaId = action.payload.areaId;
        state.detail.color = action.payload.color;
      }
      const summary = state.lists.find((l) => l.id === action.payload.listId);
      if (summary) {
        summary.name = action.payload.name;
        summary.areaId = action.payload.areaId;
        summary.kind = action.payload.kind;
      }
    });

    // deleteSharedList - remove from index, clear detail if open
    builder.addCase(deleteSharedList.fulfilled, (state, action) => {
      state.lists = state.lists.filter((l) => l.id !== action.payload);
      if (state.detail?.listId === action.payload) {
        state.detail = null;
        state.detailStatus = "idle";
        state.detailRequestId = null;
      }
    });

    // linkSharedListToEvent - refresh detail linkage fields in index
    builder.addCase(linkSharedListToEvent.fulfilled, (state, action) => {
      const summary = state.lists.find((l) => l.id === action.payload.listId);
      if (summary) {
        summary.linkedEntityType = action.payload.linkedEntityType;
        summary.linkedEntityId = action.payload.linkedEntityId;
        summary.linkedPlanId = action.payload.linkedEntityType === "CalendarEvent" ? action.payload.linkedEntityId : null;
      }
    });

    // unlinkSharedList - clear linkage in index
    builder.addCase(unlinkSharedList.fulfilled, (state, action) => {
      const summary = state.lists.find((l) => l.id === action.payload);
      if (summary) {
        summary.linkedEntityType = null;
        summary.linkedEntityId = null;
        summary.linkedPlanId = null;
      }
    });

    // setItemImportance - sync confirmed importance from server
    builder
      .addCase(setItemImportance.pending, (state, action) => {
        state.itemWrites[action.meta.arg.itemId] = action.meta.requestId;
        state.itemWriteError = null;
      })
      .addCase(setItemImportance.rejected, (state, action) => {
        const { listId, itemId } = action.meta.arg;
        if (state.itemWrites[itemId] !== action.meta.requestId) return;
        delete state.itemWrites[itemId];
        if (state.detailListId === listId) state.itemWriteError = { listId, operation: "edit" };
      })
      .addCase(setItemImportance.fulfilled, (state, action) => {
        const { listId, itemId } = action.meta.arg;
        delete state.itemWrites[itemId];
        if (state.detail?.listId !== listId) return;
        state.detailRequestId = null;
        state.detailStatus = "success";
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (item) {
        item.importance = action.payload.importance;
        item.updatedAtUtc = action.payload.updatedAtUtc;
      }
    });

    // setItemTemporal - sync confirmed temporal fields from server
    builder.addCase(setItemTemporal.fulfilled, (state, action) => {
      if (!state.detail) return;
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (item) {
        item.dueDate = action.payload.dueDate;
        item.reminder = action.payload.reminder;
        item.repeat = action.payload.repeat;
        item.updatedAtUtc = action.payload.updatedAtUtc;
      }
    });

    // clearItemTemporal - clear all temporal fields
    builder.addCase(clearItemTemporal.fulfilled, (state, action) => {
      if (!state.detail) return;
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (item) {
        item.dueDate = null;
        item.reminder = null;
        item.repeat = null;
        item.updatedAtUtc = action.payload.updatedAtUtc;
      }
    });

    // setItemContext - sync confirmed item context from server
    builder.addCase(setItemContext.fulfilled, (state, action) => {
      if (!state.detail) return;
      const item = state.detail.items.find((i) => i.itemId === action.payload.itemId);
      if (item) {
        item.itemAreaId = action.payload.itemAreaId;
        item.targetMemberId = action.payload.targetMemberId;
        item.updatedAtUtc = action.payload.updatedAtUtc;
      }
    });
  },
});

export const { optimisticReorderItems, optimisticSetTemporal, optimisticClearTemporal, optimisticSetItemContext, clearDetail } = listsSlice.actions;
export default listsSlice.reducer;
