import { createSlice, createAsyncThunk, isAnyOf, type PayloadAction } from "@reduxjs/toolkit";
import { listsApi } from "../api/listsApi";
import type { ApiError } from "../api/request";
import type { AppDispatch, RootState } from "./index";
import type {
  SharedListSummary,
  SharedListItemDetail,
  GetSharedListDetailResponse,
  SetItemContextRequest,
  SetItemTemporalRequest,
  UpdateSharedListItemRequest,
} from "../api/types/listTypes";
// ── State ────────────────────────────────────────────────────────────────────

interface SharedListsState {
  // Index: all lists for the current family
  lists: SharedListSummary[];
  listsStatus: "idle" | "loading" | "success" | "error";
  listsError: string | null;
  listsRequestId: string | null;

  // Archive: the archived lists of the family, read when a person asks for them
  archivedLists: SharedListSummary[];
  archivedListsStatus: "idle" | "loading" | "success" | "error";
  archivedListsRequestId: string | null;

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
  listsRequestId: null,

  archivedLists: [],
  archivedListsStatus: "idle",
  archivedListsRequestId: null,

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

export const fetchArchivedSharedLists = createAsyncThunk(
  "sharedLists/fetchArchived",
  async (familyId: string) => (await listsApi.getFamilyLists(familyId, true)).lists,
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
    { familyId, name, kind, isPrivate }: { familyId: string; name: string; kind: string; isPrivate?: boolean },
    { rejectWithValue },
  ) => {
    try {
      return await listsApi.createSharedList({ familyId, name, kind, isPrivate });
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

type ItemWriteAction = "toggle" | "edit" | "remove" | "importance" | "temporal" | "clearTemporal" | "context";

export function itemWriteKey(itemId: string, operation: ItemWriteAction) {
  return `${itemId}:${operation === "clearTemporal" ? "temporal" : operation}`;
}

function writeItem<Args extends ItemTarget, Result>(
  operation: ItemWriteAction, send: (args: Args) => Promise<Result>,
) {
  return createAsyncThunk<Result, Args, { state: RootState; dispatch: AppDispatch }>(
    `sharedLists/${operation}`,
    async (args, { dispatch, getState }) => {
      try {
        return await send(args);
      } finally {
        // The fetch begins after the server answer, so it can observe this write and
        // changes from other clients. A completion for A must not navigate away from B.
        void dispatch(refreshSharedListDetail(args.listId));
        const familyId = getState().household.family?.familyId;
        if (familyId && (operation === "toggle" || operation === "remove"))
          void dispatch(fetchFamilySharedLists(familyId));
      }
    },
    { condition: ({ listId, itemId }, { getState }) => {
      const state = getState().lists;
      return state.detailListId === listId && !state.itemWrites[itemWriteKey(itemId, operation)];
    } },
  );
}

export const toggleSharedListItem = writeItem("toggle",
  ({ listId, itemId, checked }: ItemTarget & { checked: boolean }) =>
    listsApi.toggleSharedListItem(listId, itemId, { checked }),
);

export const updateSharedListItem = writeItem("edit",
  ({ listId, itemId, ...body }: ItemTarget & UpdateSharedListItemRequest) =>
    listsApi.updateSharedListItem(listId, itemId, body),
);

export const removeSharedListItem = writeItem("remove",
  ({ listId, itemId }: ItemTarget) => listsApi.removeSharedListItem(listId, itemId),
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

function moveList(type: "archive" | "restore", send: (listId: string) => Promise<void>) {
  return createAsyncThunk<string, string, { state: RootState; dispatch: AppDispatch }>(
    `sharedLists/${type}List`,
    async (listId, { dispatch, getState }) => {
      try {
        await send(listId);
        return listId;
      } finally {
        // Read again after a refusal too: another person may have moved the list first.
        void dispatch(refreshSharedListDetail(listId));
        const familyId = getState().household.family?.familyId;
        if (familyId) void dispatch(fetchFamilySharedLists(familyId));
      }
    },
  );
}

export const archiveSharedList = moveList("archive", (listId) => listsApi.archiveSharedList(listId));

export const restoreSharedList = moveList("restore", (listId) => listsApi.restoreSharedList(listId));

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
      isPrivate,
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
      isPrivate?: boolean;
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
        isPrivate,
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

export const setItemImportance = writeItem("importance",
  ({ listId, itemId, importance }: ItemTarget & { importance: boolean }) =>
    listsApi.setItemImportance(listId, itemId, { importance }),
);

export const setItemTemporal = writeItem("temporal",
  ({ listId, itemId, ...body }: ItemTarget & SetItemTemporalRequest) =>
    listsApi.setItemTemporal(listId, itemId, body),
);

export const clearItemTemporal = writeItem("clearTemporal",
  ({ listId, itemId }: ItemTarget) => listsApi.clearItemTemporal(listId, itemId),
);

export const setItemContext = writeItem("context",
  ({ listId, itemId, ...body }: ItemTarget & SetItemContextRequest) =>
    listsApi.setItemContext(listId, itemId, body),
);

const itemWritePending = isAnyOf(
  toggleSharedListItem.pending, removeSharedListItem.pending, updateSharedListItem.pending,
  setItemImportance.pending, setItemTemporal.pending, clearItemTemporal.pending, setItemContext.pending,
);
const itemWriteSettled = isAnyOf(
  toggleSharedListItem.settled, removeSharedListItem.settled, updateSharedListItem.settled,
  setItemImportance.settled, setItemTemporal.settled, clearItemTemporal.settled, setItemContext.settled,
);
function actionOperation(type: string): ItemWriteAction {
  return type.split("/")[1] as ItemWriteAction;
}

// ── Slice ────────────────────────────────────────────────────────────────────

const listsSlice = createSlice({
  name: "lists",
  initialState,
  reducers: {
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
      .addCase(fetchFamilySharedLists.pending, (state, action) => {
        state.listsRequestId = action.meta.requestId;
        state.listsStatus = "loading";
        state.listsError = null;
      })
      .addCase(fetchFamilySharedLists.fulfilled, (state, action) => {
        if (state.listsRequestId !== action.meta.requestId) return;
        state.listsRequestId = null;
        state.listsStatus = "success";
        state.lists = action.payload;
      })
      .addCase(fetchFamilySharedLists.rejected, (state, action) => {
        if (state.listsRequestId !== action.meta.requestId) return;
        state.listsRequestId = null;
        state.listsStatus = "error";
        state.listsError = action.payload as string;
      });

    // fetchArchivedSharedLists
    builder
      .addCase(fetchArchivedSharedLists.pending, (state, action) => {
        state.archivedListsRequestId = action.meta.requestId;
        state.archivedListsStatus = "loading";
      })
      .addCase(fetchArchivedSharedLists.fulfilled, (state, action) => {
        if (state.archivedListsRequestId !== action.meta.requestId) return;
        state.archivedListsRequestId = null;
        state.archivedListsStatus = "success";
        state.archivedLists = action.payload;
      })
      .addCase(fetchArchivedSharedLists.rejected, (state, action) => {
        if (state.archivedListsRequestId !== action.meta.requestId) return;
        state.archivedListsRequestId = null;
        state.archivedListsStatus = "error";
      });

    // archive and restore - the list leaves its collection at once
    builder
      .addCase(archiveSharedList.fulfilled, (state, action) => {
        state.lists = state.lists.filter((l) => l.id !== action.payload);
        if (state.detail?.listId === action.payload) state.detail.isArchived = true;
      })
      .addCase(restoreSharedList.fulfilled, (state, action) => {
        state.archivedLists = state.archivedLists.filter((l) => l.id !== action.payload);
        if (state.detail?.listId === action.payload) state.detail.isArchived = false;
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
        if (error?.status === 401 || error?.status === 403 || error?.status === 404) {
          state.detail = null;
          state.lists = state.lists.filter((list) => list.id !== action.meta.arg);
          state.archivedLists = state.archivedLists.filter((list) => list.id !== action.meta.arg);
        }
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
          createdByMemberId: action.payload.createdByMemberId,
          isPrivate: action.payload.isPrivate,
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
            createdByMemberId: action.payload.createdByMemberId,
            name: action.payload.name,
            checked: action.payload.checked,
            quantity: action.payload.quantity,
            note: action.payload.note,
            order: action.payload.order,
            importance: action.payload.importance,
            dueDate: action.payload.dueDate,
            reminder: action.payload.reminder,
            repeat: action.payload.repeat,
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

    builder.addCase(toggleSharedListItem.fulfilled, (state, action) => {
      const { itemId, listId } = action.meta.arg;
      if (state.detail?.listId === listId) {
        const item = state.detail.items.find((candidate) => candidate.itemId === itemId);
        if (item) item.checked = action.payload.checked;
        state.detail.uncheckedCount = action.payload.uncheckedCount;
      }
      const summary = state.lists.find((list) => list.id === listId);
      if (summary) summary.uncheckedCount = action.payload.uncheckedCount;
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
        state.detail.kind = action.payload.kind;
        state.detail.areaId = action.payload.areaId;
        state.detail.color = action.payload.color;
        if (action.meta.arg.isPrivate !== undefined) state.detail.isPrivate = action.meta.arg.isPrivate;
      }
      const summary = state.lists.find((l) => l.id === action.payload.listId);
      if (summary) {
        summary.name = action.payload.name;
        summary.areaId = action.payload.areaId;
        summary.kind = action.payload.kind;
        if (action.meta.arg.isPrivate !== undefined) summary.isPrivate = action.meta.arg.isPrivate;
      }
    });

    // deleteSharedList - remove from index, clear detail if open
    builder.addCase(deleteSharedList.fulfilled, (state, action) => {
      state.lists = state.lists.filter((l) => l.id !== action.payload);
      state.archivedLists = state.archivedLists.filter((l) => l.id !== action.payload);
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

    builder
      .addMatcher(itemWritePending, (state, action) => {
        const kind = actionOperation(action.type);
        const { itemId, listId } = action.meta.arg;
        state.itemWrites[itemWriteKey(itemId, kind)] = action.meta.requestId;
        if (state.itemWriteError?.listId === listId) state.itemWriteError = null;
      })
      .addMatcher(itemWriteSettled, (state, action) => {
        const kind = actionOperation(action.type);
        const { itemId, listId } = action.meta.arg;
        const key = itemWriteKey(itemId, kind);
        if (state.itemWrites[key] !== action.meta.requestId) return;
        delete state.itemWrites[key];
        if (action.meta.requestStatus === "rejected" && state.detailListId === listId)
          state.itemWriteError = { listId, operation: kind === "toggle" || kind === "remove" ? kind : "edit" };
      });

  },
});

export const { optimisticReorderItems, clearDetail } = listsSlice.actions;
export default listsSlice.reducer;
