import { configureStore } from "@reduxjs/toolkit";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { listsApi } from "../api/listsApi";
import type { GetSharedListDetailResponse, SharedListItemDetail } from "../api/types/listTypes";
import lists, {
  archiveSharedList,
  restoreSharedList,
  fetchSharedListDetail,
  fetchFamilySharedLists,
  addItemToSharedList,
  setItemImportance,
  setItemTemporal,
  toggleSharedListItem,
  updateSharedListItem,
} from "./listsSlice";
import type { RootState } from "./index";

vi.mock("../api/listsApi", () => ({
  listsApi: {
    getSharedListDetail: vi.fn(),
    getFamilyLists: vi.fn(),
    archiveSharedList: vi.fn(),
    restoreSharedList: vi.fn(),
    setItemImportance: vi.fn(),
    toggleSharedListItem: vi.fn(),
    updateSharedListItem: vi.fn(),
    setItemTemporal: vi.fn(),
  },
}));

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((settled) => { resolve = settled; });
  return { promise, resolve };
}

const milk: SharedListItemDetail = {
  itemId: "milk", name: "Leche", checked: false, quantity: null, note: null,
  order: 1, importance: false, dueDate: null, reminder: null, repeat: null,
  itemAreaId: null, targetMemberId: null,
};

function detail(listId: string, items = [milk]): GetSharedListDetailResponse {
  return {
    listId, name: "Compra", kind: "shopping", color: null, areaId: null, linkedPlanId: "plan",
    linkedPlanDisplayName: "Excursión", linkedEntityType: "CalendarEvent", linkedEntityId: "plan",
    linkedMealPlanWeekStart: null, uncheckedCount: items.filter((item) => !item.checked).length, isArchived: false, items,
  };
}

function testStore() {
  const initial = {
    household: { family: null },
    lists: lists(undefined, { type: "test/init" }),
  } as RootState;
  const subject = configureStore({
    reducer: (state = initial, action): RootState => ({ ...state, lists: lists(state.lists, action) }),
  });
  vi.mocked(listsApi.getSharedListDetail).mockImplementation(async (id) => detail(id));
  return subject;
}

describe("shared shopping lists", () => {
  beforeEach(() => vi.resetAllMocks());

  it("preserves persisted state on rejection, refreshes and shows a write error", async () => {
    const subject = testStore();
    await subject.dispatch(fetchSharedListDetail("A"));
    vi.mocked(listsApi.toggleSharedListItem).mockRejectedValue({ status: 409, message: "Conflict" });
    await subject.dispatch(toggleSharedListItem({ listId: "A", itemId: "milk", checked: true }));
    expect(subject.getState().lists.detail?.items[0].checked).toBe(false);
    expect(subject.getState().lists.itemWriteError).toEqual({ listId: "A", operation: "toggle" });
    expect(listsApi.getSharedListDetail).toHaveBeenCalledTimes(2);
  });

  it("ignores a delayed response for list A after opening B", async () => {
    const subject = testStore();
    const older = deferred<GetSharedListDetailResponse>();
    vi.mocked(listsApi.getSharedListDetail).mockReturnValueOnce(older.promise);
    const previousRequest = subject.dispatch(fetchSharedListDetail("A"));
    await subject.dispatch(fetchSharedListDetail("B"));
    older.resolve(detail("A"));
    await previousRequest;
    expect(subject.getState().lists.detail?.listId).toBe("B");
  });

  it("preserves the plan link and updates a numeric item count after adding", () => {
    let state = lists(undefined, fetchFamilySharedLists.pending("load", "family"));
    state = lists(state, fetchFamilySharedLists.fulfilled([{
      id: "A", name: "Compra", kind: "shopping", areaId: null, linkedPlanId: "plan",
      itemCount: 1, uncheckedCount: 1, linkedEntityType: "CalendarEvent", linkedEntityId: "plan",
    }], "load", "family"));
    state = lists(state, addItemToSharedList.fulfilled({
      listId: "A", ...milk, itemId: "bread", name: "Pan",
    }, "add", { listId: "A", name: "Pan" }));
    expect(state.lists[0]).toMatchObject({ itemCount: 2, uncheckedCount: 2, linkedEntityId: "plan" });
  });

  it("does not suppress the importance request while a name edit is in progress", async () => {
    const subject = testStore();
    await subject.dispatch(fetchSharedListDetail("A"));
    const edit = deferred<Awaited<ReturnType<typeof listsApi.updateSharedListItem>>>();
    vi.mocked(listsApi.updateSharedListItem).mockReturnValue(edit.promise);
    vi.mocked(listsApi.setItemImportance).mockResolvedValue({ itemId: "milk", importance: true, updatedAtUtc: "now" });
    const renaming = subject.dispatch(updateSharedListItem({ listId: "A", itemId: "milk", name: "Leche entera" }));
    const starred = await subject.dispatch(setItemImportance({ listId: "A", itemId: "milk", importance: true }));
    expect(setItemImportance.fulfilled.match(starred)).toBe(true);
    expect(listsApi.setItemImportance).toHaveBeenCalledWith("A", "milk", { importance: true });
    edit.resolve({ ...milk, name: "Leche entera", updatedAtUtc: "now" });
    await renaming;
  });

  it("suppresses duplicate toggle while pending and reads the other member's item after acknowledgement", async () => {
    const subject = testStore();
    await subject.dispatch(fetchSharedListDetail("A"));
    const toggle = deferred<Awaited<ReturnType<typeof listsApi.toggleSharedListItem>>>();
    const stale = deferred<GetSharedListDetailResponse>();
    const latest = deferred<GetSharedListDetailResponse>();
    vi.mocked(listsApi.toggleSharedListItem).mockReturnValue(toggle.promise);
    vi.mocked(listsApi.getSharedListDetail).mockReturnValueOnce(stale.promise).mockReturnValueOnce(latest.promise);

    const target = { listId: "A", itemId: "milk", checked: true };
    const first = subject.dispatch(toggleSharedListItem(target));
    await subject.dispatch(toggleSharedListItem(target));
    expect(listsApi.toggleSharedListItem).toHaveBeenCalledTimes(1);

    const oldRead = subject.dispatch(fetchSharedListDetail("A"));
    toggle.resolve({ itemId: "milk", checked: true, uncheckedCount: 1 });
    await first;
    expect(listsApi.getSharedListDetail).toHaveBeenCalledTimes(3);
    const bread = { ...milk, itemId: "bread", name: "Pan" };
    stale.resolve(detail("A", [milk, bread]));
    await oldRead;
    expect(subject.getState().lists.detail?.items[0].checked).toBe(true);

    latest.resolve(detail("A", [{ ...milk, checked: true }, bread]));
    await vi.waitFor(() => {
      expect(subject.getState().lists.detail?.items.map((item) => [item.name, item.checked]))
        .toEqual([["Leche", true], ["Pan", false]]);
    });
  });

  it("leaves a rejected temporal edit visibly unconfirmed", async () => {
    const subject = testStore();
    await subject.dispatch(fetchSharedListDetail("A"));
    vi.mocked(listsApi.setItemTemporal).mockRejectedValue(new Error("offline"));
    await subject.dispatch(setItemTemporal({ listId: "A", itemId: "milk", dueDate: "2026-12-22" }));
    expect(subject.getState().lists.detail?.items[0].dueDate).toBe(null);
    expect(subject.getState().lists.itemWriteError).toEqual({ listId: "A", operation: "edit" });
  });

  it("moves the open list to the archive and back, and keeps it open", async () => {
    const subject = testStore();
    await subject.dispatch(fetchSharedListDetail("A"));
    subject.dispatch(fetchFamilySharedLists.pending("load", "family"));
    subject.dispatch(fetchFamilySharedLists.fulfilled([{
      id: "A", name: "Shopping", kind: "shopping", areaId: null, linkedPlanId: null,
      itemCount: 1, uncheckedCount: 1, linkedEntityType: null, linkedEntityId: null,
    }], "load", "family"));

    vi.mocked(listsApi.getSharedListDetail).mockResolvedValue({ ...detail("A"), isArchived: true });
    await subject.dispatch(archiveSharedList("A"));
    expect(subject.getState().lists.lists).toEqual([]);
    expect(subject.getState().lists.detail).toMatchObject({ listId: "A", isArchived: true });

    vi.mocked(listsApi.getSharedListDetail).mockResolvedValue(detail("A"));
    await subject.dispatch(restoreSharedList("A"));
    expect(subject.getState().lists.detail).toMatchObject({ listId: "A", isArchived: false });
  });

  it("reads the list again when the archive is refused, because another person was first", async () => {
    const subject = testStore();
    await subject.dispatch(fetchSharedListDetail("A"));
    vi.mocked(listsApi.archiveSharedList).mockRejectedValue({ status: 400, message: "List is already archived." });
    vi.mocked(listsApi.getSharedListDetail).mockResolvedValue({ ...detail("A"), isArchived: true });

    const result = await subject.dispatch(archiveSharedList("A"));

    expect(archiveSharedList.rejected.match(result)).toBe(true);
    await vi.waitFor(() => expect(subject.getState().lists.detail?.isArchived).toBe(true));
  });
});
