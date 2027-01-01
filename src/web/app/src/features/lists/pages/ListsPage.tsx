import { useRemovalPermission } from "../../../hooks/useRemovalPermission";
// Lists surface — canonical split-view surface for household lists.
// /lists         — enters surface, auto-selects first list
// /lists/:listId — deep-link entry, pre-selects the specified list

import type { ShortMonthAnswer } from "../../../components/ShortMonthQuestion";
import { toIsoDate } from "../../agenda-today/utils/dateUtils";
import { useEffect, useRef, useState, useCallback, type KeyboardEvent } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import {
  fetchFamilySharedLists,
  fetchSharedListDetail,
  addItemToSharedList,
  optimisticReorderItems,
  reorderSharedListItems,
  clearDetail,
  renameSharedList,
  deleteSharedList,
  archiveSharedList,
  restoreSharedList,
  unlinkSharedList,
  updateSharedListMetadata,
  toggleSharedListItem,
  updateSharedListItem,
  setItemImportance,
  setItemTemporal,
  clearItemTemporal,
  removeSharedListItem,
  setItemContext,
} from "../../../store/listsSlice";
import { fetchAreas } from "../../../store/areasSlice";
import { useIsMobile } from "../../../hooks/useIsMobile";
import { InspectorPanel } from "../../../components/InspectorPanel";
import { BottomSheetDetail } from "../../../components/BottomSheetDetail";
import { ContextChip } from "../../../components/ContextChip";
import { ListSwitcherPane } from "../components/ListSwitcherPane";
import { CreateListModal } from "../components/CreateListModal";
import { SortableItemRow } from "../components/SortableItemRow";
import { ItemRow } from "../components/ItemRow";
import { EditEntityModal } from "../../editors/components/EditEntityModal";
import { ArchivedLists } from "../components/ArchivedLists";
import { ListOptionsMenu } from "../components/ListOptionsMenu";
import { ListsAddTemporalPanel } from "../components/ListsAddTemporalPanel";
import { ListItemInspectorContent } from "../components/ListItemInspectorContent";
import { ListMetaInspectorContent } from "../components/ListMetaInspectorContent";
import { ListKindField, type SelectableListKind } from "../components/ListKindField";
import { IconGrid, IconList, IconCalendar, IconBell, IconRepeat, IconTrash, IconChevronDown } from "../components/ListsIcons";
import { toLocalInput, fromLocalInput, formatListItemUpdatedDate, parseRepeat, serializeRepeat, uncertainDay, WEEK_DAYS } from "../utils";
import { useListChangeStream } from "../useListChangeStream";
import type { SharedListItemDetail } from "../../../api/types/listTypes";
import {
  DndContext,
  closestCenter,
  type DragEndEvent,
} from "@dnd-kit/core";
import {
  SortableContext,
  verticalListSortingStrategy,
  arrayMove,
} from "@dnd-kit/sortable";
import "../lists.css";

// ─── Types ────────────────────────────────────────────────────────
interface SelectedItem {
  item: SharedListItemDetail;
  listId: string;
}

type ViewMode = "list" | "grid";

// ─── Helpers ─────────────────────────────────────────────────────
function isValidHexColor(value: string): boolean {
  return /^#[0-9A-Fa-f]{6}$/.test(value);
}

const todayIso = () => toIsoDate(new Date());

export function ListsPage() {
  const { listId: routeListId } = useParams<{ listId?: string }>();
  const [searchParams] = useSearchParams();
  const { t } = useTranslation("lists");
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const isMobile = useIsMobile();

  const familyId = useAppSelector((s) => s.household.family?.familyId);
  const lists = useAppSelector((s) => s.lists.lists);
  const listsStatus = useAppSelector((s) => s.lists.listsStatus);
  const detail = useAppSelector((s) => s.lists.detail);
  const detailStatus = useAppSelector((s) => s.lists.detailStatus);
  const itemWriteError = useAppSelector((s) => s.lists.itemWriteError);
  const areas = useAppSelector((s) => s.areas.items);
  const members = useAppSelector((s) => s.household.members);

  const [activeListId, setActiveListId] = useState<string | null>(routeListId ?? null);
  useListChangeStream(activeListId);
  const [showCreate, setShowCreate] = useState(false);
  const [showSwitcherSheet, setShowSwitcherSheet] = useState(false);
  const [checkedCollapsed, setCheckedCollapsed] = useState(true);
  const [renameDraft, setRenameDraft] = useState<string | null>(null);
  const [renameError, setRenameError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [moving, setMoving] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [listMetaSaving, setListMetaSaving] = useState(false);
  const [listMetaError, setListMetaError] = useState<string | null>(null);
  const [showLinkedEvent, setShowLinkedEvent] = useState(false);
  const [selectedItem, setSelectedItem] = useState<SelectedItem | null>(null);
  const [showMobileAdd, setShowMobileAdd] = useState(false);
  const [addError, setAddError] = useState<string | null>(null);
  const [viewMode, setViewMode] = useState<ViewMode>("list");

  // Add-row expansion + quick temporal capture
  const [addExpanded, setAddExpanded] = useState(false);
  const [addOpenPanel, setAddOpenPanel] = useState<"dueDate" | "reminder" | "repeat" | null>(null);
  const [addDueDateDraft, setAddDueDateDraft] = useState("");
  const [addReminderDraft, setAddReminderDraft] = useState("");
  const [addRepeatFreqDraft, setAddRepeatFreqDraft] = useState("");
  const [addRepeatDaysDraft, setAddRepeatDaysDraft] = useState<number[]>([]);
  const [addRepeatAnswer, setAddRepeatAnswer] = useState<ShortMonthAnswer | null>(null);

  // Inspector drafts
  const [iNameDraft, setINameDraft] = useState("");
  const [iQtyDraft, setIQtyDraft] = useState("");
  const [iNoteDraft, setINoteDraft] = useState("");
  const [iDueDateDraft, setIDueDateDraft] = useState("");
  const [iReminderDraft, setIReminderDraft] = useState("");
  const [iRepeatFreq, setIRepeatFreq] = useState("");
  const [iRepeatDays, setIRepeatDays] = useState<number[]>([]);
  const [iRepeatAnswer, setIRepeatAnswer] = useState<ShortMonthAnswer | null>(null);
  const [iSaving, setISaving] = useState(false);
  const [iItemAreaDraft, setIItemAreaDraft] = useState<string>("");
  const [iTargetMemberDraft, setITargetMemberDraft] = useState<string>("");

  const desktopAddRef = useRef<HTMLInputElement>(null);
  const addInputRef = useRef<HTMLInputElement>(null);

  const addRepeatStartsOn = addDueDateDraft || todayIso();
  const addNeedsAnswer = uncertainDay(addRepeatFreqDraft, addRepeatStartsOn) !== null && !addRepeatAnswer;

  function resetAddDrafts() {
    setAddOpenPanel(null);
    setAddDueDateDraft("");
    setAddReminderDraft("");
    setAddRepeatFreqDraft("");
    setAddRepeatDaysDraft([]);
    setAddRepeatAnswer(null);
  }

  // ── Data loading ─────────────────────────────────────────────────
  useEffect(() => {
    if (familyId) dispatch(fetchFamilySharedLists(familyId));
  }, [familyId, dispatch]);

  useEffect(() => {
    if (familyId) dispatch(fetchAreas(familyId));
  }, [familyId, dispatch]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    if (activeListId === null && lists.length > 0) setActiveListId(lists[0].id);
  }, [lists, activeListId]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    if (routeListId && routeListId !== activeListId) setActiveListId(routeListId);
  }, [routeListId]); // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => {
    if (activeListId) {
      dispatch(fetchSharedListDetail(activeListId));
      // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
      setShowLinkedEvent(false);
      setCheckedCollapsed(true);
      setAddError(null);
      setRenameDraft(null);
      setRenameError(null);
      setSelectedItem(null);
      setListMetaError(null);
      setActionError(null);
    }
    return () => { dispatch(clearDetail()); };
  }, [activeListId, dispatch]);

  useEffect(() => {
    if (!detail || detail.listId !== activeListId) return;
    const requestedItemId = searchParams.get("itemId");
    if (!requestedItemId) return;
    const requestedItem = detail.items.find((i) => i.itemId === requestedItemId);
    if (!requestedItem) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    setSelectedItem({ item: requestedItem, listId: detail.listId });
  }, [detail, activeListId, searchParams]);

  // ── Sync inspector drafts ────────────────────────────────────────
  useEffect(() => {
    if (selectedItem) {
      const it = selectedItem.item;
      // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
      setINameDraft(it.name);
      setIQtyDraft(it.quantity ?? "");
      setINoteDraft(it.note ?? "");
      setIDueDateDraft(it.dueDate ?? "");
      setIReminderDraft(toLocalInput(it.reminder));
      const { freq, days, answer } = parseRepeat(it.repeat);
      setIRepeatAnswer(answer);
      setIRepeatFreq(freq);
      setIRepeatDays(days);
      setIItemAreaDraft(it.itemAreaId ?? "");
      setITargetMemberDraft(it.targetMemberId ?? "");
    }
  }, [selectedItem?.item.itemId]); // eslint-disable-line react-hooks/exhaustive-deps

  // ── Switcher ─────────────────────────────────────────────────────
  function handleSelectList(listId: string) {
    setActiveListId(listId);
    setShowSwitcherSheet(false);
    if (routeListId) navigate("/lists", { replace: true });
  }

  // ── Item selection ───────────────────────────────────────────────
  function handleSelectItem(item: SharedListItemDetail, listId: string) {
    setSelectedItem((prev) =>
      prev?.item.itemId === item.itemId ? null : { item, listId },
    );
  }

  // ── Inspector: base fields ───────────────────────────────────────
  async function commitBaseFields() {
    if (!selectedItem || !activeListId) return;
    const newName = iNameDraft.trim();
    const newQty = iQtyDraft.trim() || null;
    const newNote = iNoteDraft.trim() || null;
    const item = selectedInStoreRef.current ?? selectedItem.item;
    const nameChanged = newName && newName !== item.name;
    const metaChanged =
      newQty !== (item.quantity ?? null) || newNote !== (item.note ?? null);
    if (!nameChanged && !metaChanged) return;
    setISaving(true);
    await dispatch(updateSharedListItem({
      listId: activeListId,
      itemId: item.itemId,
      name: newName || item.name,
      quantity: newQty,
      note: newNote,
    }));
    setISaving(false);
  }

  // ── Inspector: importance ────────────────────────────────────────
  function handleImportanceToggle() {
    if (!selectedItem || !activeListId) return;
    const next = !(selectedInStoreRef.current ?? selectedItem.item).importance;
    dispatch(setItemImportance({ listId: activeListId, itemId: selectedItem.item.itemId, importance: next }));
  }

  // ── Inspector: temporal fields ───────────────────────────────────
  const commitTemporalFields = useCallback(async (
    overrides?: { answer?: ShortMonthAnswer },
  ) => {
    if (!selectedItem || !activeListId) return;
    const item = selectedInStoreRef.current ?? selectedItem.item;
    const dueDate = iDueDateDraft || null;
    const reminder = fromLocalInput(iReminderDraft);
    // A day that does not come every time needs an answer. Until then a new repeat waits, and the other fields do not.
    const storedRepeat = item.repeat ?? null;
    const uncertain = uncertainDay(iRepeatFreq, dueDate ?? todayIso()) !== null;
    const answer = uncertain ? overrides?.answer ?? iRepeatAnswer : null;
    const isNewFrequency = parseRepeat(storedRepeat).freq !== iRepeatFreq;
    const repeat = uncertain && !answer && isNewFrequency ? storedRepeat : serializeRepeat(iRepeatFreq, iRepeatDays, answer);

    const dudChanged = dueDate !== (item.dueDate ?? null);
    const remChanged = reminder !== (item.reminder ?? null);
    const repChanged = repeat !== (item.repeat ?? null);
    if (!dudChanged && !remChanged && !repChanged) return;


    if (!dueDate && !reminder && !repeat) {
      dispatch(clearItemTemporal({ listId: activeListId, itemId: item.itemId }));
    } else {
      const payload: {
        dueDate?: string | null;
        reminder?: string | null;
        repeat?: string | null;
        clearDueDate?: boolean;
        clearReminder?: boolean;
        clearRepeat?: boolean;
      } = {};
      if (dudChanged) {
        if (dueDate === null) payload.clearDueDate = true;
        else payload.dueDate = dueDate;
      }
      if (remChanged) {
        if (reminder === null) payload.clearReminder = true;
        else payload.reminder = reminder;
      }
      if (repChanged) {
        if (repeat === null) payload.clearRepeat = true;
        else payload.repeat = repeat;
      }
      dispatch(setItemTemporal({ listId: activeListId, itemId: item.itemId, ...payload }));
    }
  }, [selectedItem, activeListId, iDueDateDraft, iReminderDraft, iRepeatFreq, iRepeatDays, iRepeatAnswer, dispatch]);

  function handleClearTemporal() {
    if (!selectedItem || !activeListId) return;
    setIDueDateDraft("");
    setIReminderDraft("");
    setIRepeatFreq("");
    setIRepeatDays([]);
    setIRepeatAnswer(null);
    dispatch(clearItemTemporal({ listId: activeListId, itemId: selectedItem.item.itemId }));
  }

  function handleRepeatFreqChange(freq: string) {
    setIRepeatFreq(freq);
    if (freq !== "Weekly") setIRepeatDays([]);
    setIRepeatAnswer(null);
  }

  function handleRepeatAnswer(answer: ShortMonthAnswer) {
    setIRepeatAnswer(answer);
    void commitTemporalFields({ answer });
  }

  function handleRepeatDayToggle(day: number) {
    setIRepeatDays((prev) =>
      prev.includes(day) ? prev.filter((d) => d !== day) : [...prev, day],
    );
  }

  // ── Inspector: remove item ───────────────────────────────────────
  async function handleInspectorRemove() {
    if (!selectedItem || selectedItem.listId !== activeListId) return;
    const { listId, item } = selectedItem;
    const result = await dispatch(removeSharedListItem({ listId, itemId: item.itemId }));
    if (removeSharedListItem.fulfilled.match(result)) {
      setSelectedItem((current) =>
        current?.listId === listId && current.item.itemId === item.itemId ? null : current,
      );
    }
  }

  function handleItemToggle(item: SharedListItemDetail) {
    if (!activeListId || detail?.listId !== activeListId) return;
    void dispatch(toggleSharedListItem({
      listId: activeListId,
      itemId: item.itemId,
      checked: !item.checked,
    }));
  }

  // ── Rename list ──────────────────────────────────────────────────
  async function handleRenameCommit() {
    const trimmed = (renameDraft ?? "").trim();
    if (!trimmed || !activeListId || trimmed === detail?.name) {
      setRenameDraft(null);
      return;
    }
    setRenameError(null);
    const result = await dispatch(renameSharedList({ listId: activeListId, name: trimmed }));
    if (renameSharedList.fulfilled.match(result)) setRenameDraft(null);
    else setRenameError((result.payload as string) ?? t("renameError"));
  }

  // ── Delete list ──────────────────────────────────────────────────
  async function handleDelete() {
    if (!detail || !activeListId) return;
    const confirmed = window.confirm(t("deleteConfirm", { name: detail.name }));
    if (!confirmed) return;
    setDeleting(true);
    setActionError(null);
    const result = await dispatch(deleteSharedList(activeListId));
    if (deleteSharedList.fulfilled.match(result)) setActiveListId(null);
    else setActionError(t("deleteListError"));
    setDeleting(false);
  }

  // ── Archive and restore ──────────────────────────────────────────
  // The list stays open after either one, so a person can go back at once.
  async function handleMove(move: typeof archiveSharedList | typeof restoreSharedList, error: string) {
    if (!activeListId || moving) return;
    setMoving(true);
    setActionError(null);
    const result = await dispatch(move(activeListId));
    if (result.meta.requestStatus === "rejected") setActionError(error);
    setMoving(false);
  }
  const handleArchive = () => { void handleMove(archiveSharedList, t("archiveListError")); };
  const handleRestore = () => { void handleMove(restoreSharedList, t("restoreListError")); };

  async function handleUnlinkPlan() {
    if (!activeListId || !detail?.linkedEntityId) return;
    setListMetaSaving(true);
    setListMetaError(null);
    const result = await dispatch(unlinkSharedList(activeListId));
    if (!unlinkSharedList.fulfilled.match(result)) {
      setListMetaError((result.payload as string) ?? t("listMetaUpdateError"));
    }
    await dispatch(fetchSharedListDetail(activeListId));
    setListMetaSaving(false);
  }

  async function handleListColorChange(color: string) {
    if (!activeListId) return;
    if (color && !isValidHexColor(color)) {
      setListMetaError(t("listColorUpdateError"));
      return;
    }
    setListMetaSaving(true);
    setListMetaError(null);
    const result = await dispatch(updateSharedListMetadata({
      listId: activeListId,
      color: color || null,
      clearColor: !color,
    }));
    if (!updateSharedListMetadata.fulfilled.match(result)) {
      setListMetaError((result.payload as string) ?? t("listColorUpdateError"));
    }
    setListMetaSaving(false);
  }

  async function changePrivacy(isPrivate: boolean) {
    if (!activeListId || listMetaSaving) return;
    setListMetaSaving(true);
    setListMetaError(null);
    const result = await dispatch(updateSharedListMetadata({ listId: activeListId, isPrivate }));
    if (!updateSharedListMetadata.fulfilled.match(result)) setListMetaError(t("listMetaUpdateError"));
    setListMetaSaving(false);
  }

  async function handleListKindChange(kind: SelectableListKind) {
    if (!activeListId || detail?.listId !== activeListId || listMetaSaving) return;
    setListMetaSaving(true);
    setListMetaError(null);
    const result = await dispatch(updateSharedListMetadata({ listId: activeListId, kind }));
    if (!updateSharedListMetadata.fulfilled.match(result)) {
      setListMetaError((result.payload as string) ?? t("listMetaUpdateError"));
    }
    setListMetaSaving(false);
  }

  async function handleItemContextChange(field: "itemAreaId" | "targetMemberId", value: string) {
    if (!selectedItem || !activeListId) return;
    const { itemId } = selectedItem.item;
    const itemAreaId = field === "itemAreaId" ? (value || null) : (selectedInStoreRef.current?.itemAreaId ?? null);
    const targetMemberId = field === "targetMemberId" ? (value || null) : (selectedInStoreRef.current?.targetMemberId ?? null);
    dispatch(setItemContext({ listId: activeListId, itemId, itemAreaId, targetMemberId }));
  }

  // ── DnD reorder ──────────────────────────────────────────────────
  function handleDragEnd(event: DragEndEvent) {
    const { active, over } = event;
    if (!over || active.id === over.id || !activeListId) return;
    const ids = unchecked.map((i) => i.itemId);
    const oldIndex = ids.indexOf(String(active.id));
    const newIndex = ids.indexOf(String(over.id));
    if (oldIndex === -1 || newIndex === -1) return;
    // The new order names every item of the list. The completed ones keep theirs, after the rest.
    const reordered = [...arrayMove(ids, oldIndex, newIndex), ...checked.map((i) => i.itemId)];
    dispatch(optimisticReorderItems({ itemIds: reordered }));
    dispatch(reorderSharedListItems({ listId: activeListId, itemIds: reordered }));
  }

  // ── Desktop add ──────────────────────────────────────────────────
  async function handleDesktopAddKey(e: KeyboardEvent<HTMLInputElement>) {
    if (e.key === "Escape") {
      e.preventDefault();
      (e.target as HTMLInputElement).value = "";
      setAddExpanded(false);
      resetAddDrafts();
      setAddError(null);
      return;
    }
    if (e.key !== "Enter") return;
    const input = e.target as HTMLInputElement;
    const name = input.value.trim();
    if (!name || !activeListId) return;
    if (addNeedsAnswer) { setAddError(t("shortMonthAnswerFirst")); return; }
    setAddError(null);
    input.value = "";
    const result = await dispatch(addItemToSharedList({ listId: activeListId, name }));
    if (addItemToSharedList.fulfilled.match(result)) {
      const newItemId = result.payload.itemId;
      const repeat = serializeRepeat(addRepeatFreqDraft, addRepeatDaysDraft, addRepeatAnswer);
      const reminder = fromLocalInput(addReminderDraft);
      if (addDueDateDraft || reminder || repeat) {
        dispatch(setItemTemporal({
          listId: activeListId,
          itemId: newItemId,
          dueDate: addDueDateDraft || null,
          reminder,
          repeat,
        }));
      }
      resetAddDrafts();
    } else {
      setAddError((result.payload as string) ?? t("addError"));
    }
    desktopAddRef.current?.focus();
  }

  function handleAddFocusLeave(e: React.FocusEvent<HTMLDivElement>) {
    if (!e.currentTarget.contains(e.relatedTarget as Node | null)) {
      setAddExpanded(false);
    }
  }

  // ── Mobile add ───────────────────────────────────────────────────
  async function handleMobileAddSubmit(name: string) {
    if (!name || !activeListId) return;
    setAddError(null);
    const result = await dispatch(addItemToSharedList({ listId: activeListId, name }));
    if (addItemToSharedList.fulfilled.match(result)) {
      const newItemId = result.payload.itemId;
      const repeat = serializeRepeat(addRepeatFreqDraft, addRepeatDaysDraft, addRepeatAnswer);
      const reminder = fromLocalInput(addReminderDraft);
      if (addDueDateDraft || reminder || repeat) {
        dispatch(setItemTemporal({
          listId: activeListId,
          itemId: newItemId,
          dueDate: addDueDateDraft || null,
          reminder,
          repeat,
        }));
      }
      resetAddDrafts();
    } else {
      setAddError((result.payload as string) ?? t("addError"));
    }
  }

  // ── Derived data ─────────────────────────────────────────────────
  const sorted = detail ? [...detail.items].sort((a, b) => a.order - b.order) : [];
  const unchecked = sorted.filter((i) => !i.checked);
  const checked = sorted.filter((i) => i.checked);
  const activeListSummary = lists.find((l) => l.id === activeListId) ?? null;
  const openDetail = detail?.listId === activeListId ? detail : null;
  const canRemove = useRemovalPermission();
  const viewer = members.find((member) => member.isCurrentUser);
  const creator = viewer && viewer.memberId === openDetail?.createdByMemberId;
  const readOnly = Boolean(openDetail?.isPrivate && !creator);
  const canRemoveList = openDetail && !readOnly && canRemove(openDetail.createdByMemberId);
  const isArchived = Boolean(openDetail?.isArchived);
  const locked = isArchived || readOnly;
  const selectedInStore = openDetail && selectedItem
    ? detail?.items.find((i) => i.itemId === selectedItem.item.itemId) ?? selectedItem.item
    : null;
  const selectedUpdatedDate = formatListItemUpdatedDate(selectedInStore?.updatedAtUtc);
  const selectedInStoreRef = useRef(selectedInStore);
  useEffect(() => {
    // eslint-disable-next-line react-hooks/immutability -- in-place mutation pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    selectedInStoreRef.current = selectedInStore;
  }, [selectedInStore]);

  const hasTemporalDraft = Boolean(iDueDateDraft || iReminderDraft || iRepeatFreq);
  const itemHasTemporal = Boolean(
    selectedInStore?.dueDate || selectedInStore?.reminder || selectedInStore?.repeat,
  );

  // Linked context resolved
  const linkedArea = detail?.areaId ? areas.find((a) => a.areaId === detail.areaId) ?? null : null;
  const linkedEntityLabel = detail?.linkedMealPlanWeekStart
    ? t("linkedMealPlan", { week: detail.linkedMealPlanWeekStart })
    : detail?.linkedPlanDisplayName ?? null;

  function openLinkedSource() {
    if (detail?.linkedMealPlanWeekStart) {
      navigate(`/meal-planning/${detail.linkedMealPlanWeekStart}`);
    } else {
      setShowLinkedEvent(true);
    }
  }

  const writeError = itemWriteError?.listId === activeListId && {
    toggle: "itemToggleUnconfirmed", remove: "itemRemoveUnconfirmed", edit: "itemEditUnconfirmed",
  }[itemWriteError.operation];
  const writeErrorAlert = writeError && (
    <p className="error-msg" role="alert">
      {t(writeError)}
    </p>
  );
  const areaNamesById = Object.fromEntries(areas.map((a) => [a.areaId, a.name]));

  // ── Inspector content ────────────────────────────────────────────
  // Shared between the desktop InspectorPanel and the mobile BottomSheetDetail.
  const inspectorContent = selectedInStore ? (
    <>
    {writeErrorAlert}
    <ListItemInspectorContent
      item={selectedInStore}
      detail={detail}
      areas={areas}
      members={members}
      linkedArea={linkedArea}
      linkedEntityLabel={linkedEntityLabel}
      nameDraft={iNameDraft}
      qtyDraft={iQtyDraft}
      noteDraft={iNoteDraft}
      dueDateDraft={iDueDateDraft}
      reminderDraft={iReminderDraft}
      repeatFreq={iRepeatFreq}
      repeatDays={iRepeatDays}
      repeatAnswer={iRepeatAnswer}
      repeatStartsOn={iDueDateDraft || todayIso()}
      itemAreaDraft={iItemAreaDraft}
      targetMemberDraft={iTargetMemberDraft}
      saving={iSaving}
      readOnly={locked}
      hasTemporalDraft={hasTemporalDraft}
      itemHasTemporal={itemHasTemporal}
      onClose={() => setSelectedItem(null)}
      onRemove={!locked && canRemove(selectedInStore.createdByMemberId) ? handleInspectorRemove : undefined}
      onToggle={() => handleItemToggle(selectedInStore)}
      onImportanceToggle={handleImportanceToggle}
      onNameChange={setINameDraft}
      onQtyChange={setIQtyDraft}
      onNoteChange={setINoteDraft}
      onBaseFieldsBlur={() => { void commitBaseFields(); }}
      onDueDateChange={setIDueDateDraft}
      onReminderChange={setIReminderDraft}
      onRepeatFreqChange={handleRepeatFreqChange}
      onRepeatDayToggle={handleRepeatDayToggle}
      onRepeatAnswer={handleRepeatAnswer}
      onTemporalBlur={() => { void commitTemporalFields(); }}
      onClearTemporal={handleClearTemporal}
      onLinkedEventClick={openLinkedSource}
      onItemAreaChange={(v) => { setIItemAreaDraft(v); handleItemContextChange("itemAreaId", v); }}
      onTargetMemberChange={(v) => { setITargetMemberDraft(v); handleItemContextChange("targetMemberId", v); }}
    />
    </>
  ) : (
    <ListMetaInspectorContent
      detail={detail}
      activeListId={activeListId}
      linkedSourceLabel={linkedEntityLabel}
      uncheckedCount={unchecked.length}
      checkedCount={checked.length}
      temporalCount={sorted.filter((i) => i.dueDate || i.reminder || i.repeat).length}
      saving={listMetaSaving}
      readOnly={locked}
      deleting={deleting}
      error={listMetaError}
      onKindChange={(kind) => { void handleListKindChange(kind); }}
      onColorChange={(color) => { void handleListColorChange(color); }}
      onClearColor={() => { void handleListColorChange(""); }}
      onLinkedEventClick={openLinkedSource}
      onUnlinkPlan={() => { void handleUnlinkPlan(); }}
      onClose={() => setActiveListId(null)}
      onDeleteList={canRemoveList ? handleDelete : undefined}
    />
  );

  // Dead code — replaced by ListItemInspectorContent + ListMetaInspectorContent.
   
  void (selectedInStore ? (
    <div className="li-inspector">
      <div className="li-inspector__scroll">

        {/* Status toggle */}
        <button
          type="button"
          className={`li-inspector__status${selectedInStore.checked ? " li-inspector__status--done" : ""}`}
          onClick={() => handleItemToggle(selectedInStore)}
        >
          <span className="li-inspector__status-circle" aria-hidden="true" />
          <span>{selectedInStore.checked ? t("markUnchecked") : t("markChecked")}</span>
        </button>

        {/* Title */}
        <input
          className="li-inspector__title"
          value={iNameDraft}
          onChange={(e) => setINameDraft(e.target.value)}
          onBlur={commitBaseFields}
          onKeyDown={(e) => { if (e.key === "Enter") { e.preventDefault(); commitBaseFields(); } }}
          aria-label={t("itemName")}
        />

        {/* Importance */}
        <button
          type="button"
          className={`li-inspector__importance${selectedInStore.importance ? " li-inspector__importance--on" : ""}`}
          onClick={handleImportanceToggle}
        >
          <span className="li-inspector__importance-star" aria-hidden="true">
            {selectedInStore.importance ? "★" : "☆"}
          </span>
          <span>{selectedInStore.importance ? t("removeImportance") : t("setImportance")}</span>
        </button>

        {/* Time section */}
        <div className="li-inspector__section">
          <div className="li-inspector__section-label">{t("timeSection")}</div>

          <div className="li-inspector__field">
            <label className="li-inspector__field-label" htmlFor="li-due">{t("dueDateLabel")}</label>
            <input
              id="li-due"
              type="date"
              className="li-inspector__field-input"
              value={iDueDateDraft}
              onChange={(e) => setIDueDateDraft(e.target.value)}
              onBlur={() => commitTemporalFields()}
            />
          </div>

          <div className="li-inspector__field">
            <label className="li-inspector__field-label" htmlFor="li-reminder">{t("reminderLabel")}</label>
            <input
              id="li-reminder"
              type="datetime-local"
              className="li-inspector__field-input"
              value={iReminderDraft}
              onChange={(e) => setIReminderDraft(e.target.value)}
              onBlur={() => commitTemporalFields()}
            />
          </div>

          {/* Recurrence — structured picker reusing Agenda frequency vocabulary */}
          <div className="li-inspector__field">
            <label className="li-inspector__field-label" htmlFor="li-repeat">{t("repeatLabel")}</label>
            <select
              id="li-repeat"
              className="li-inspector__repeat-select"
              value={iRepeatFreq}
              onChange={(e) => { handleRepeatFreqChange(e.target.value); }}
              onBlur={() => commitTemporalFields()}
              aria-label={t("repeatLabel")}
            >
              <option value="">{t("repeatNone")}</option>
              <option value="Daily">{t("repeatDaily")}</option>
              <option value="Weekly">{t("repeatWeekly")}</option>
              <option value="Monthly">{t("repeatMonthly")}</option>
              <option value="Yearly">{t("repeatYearly")}</option>
            </select>

            {iRepeatFreq === "Weekly" && (
              <div className="li-inspector__repeat-days">
                {WEEK_DAYS.map((label, idx) => (
                  <button
                    key={idx}
                    type="button"
                    className={`li-inspector__day-btn${iRepeatDays.includes(idx) ? " li-inspector__day-btn--on" : ""}`}
                    onClick={() => handleRepeatDayToggle(idx)}
                    onBlur={() => commitTemporalFields()}
                    aria-pressed={iRepeatDays.includes(idx)}
                    aria-label={label}
                  >
                    {label}
                  </button>
                ))}
              </div>
            )}
          </div>

          {(hasTemporalDraft || itemHasTemporal) && (
            <button
              type="button"
              className="li-inspector__clear-temporal"
              onClick={handleClearTemporal}
            >
              {t("clearTemporal")}
            </button>
          )}

          {/* Agenda projection hint */}
          {itemHasTemporal && (
            <p className="li-inspector__agenda-hint">{t("agendaProjectionHint")}</p>
          )}
        </div>

        {/* Context section */}
        <div className="li-inspector__section">
          <div className="li-inspector__section-label">{t("contextSection")}</div>

          {/* List name — read-only */}
          {detail && (
            <div className="li-inspector__scope-row">
              <span className="li-inspector__scope-label">{t("listLabel")}</span>
              <span className="li-inspector__scope-value">{detail.name}</span>
            </div>
          )}

          {/* Scope — selector (V1: Household only) */}
          <div className="li-inspector__scope-row">
            <span className="li-inspector__scope-label">{t("scopeLabel")}</span>
            <span className="li-inspector__scope-value">{t("scopeHousehold")}</span>
          </div>
          <p className="li-inspector__scope-hint">{t("householdScoped")}</p>

          {/* Item area context */}
          <div className="li-inspector__scope-row">
            <label className="li-inspector__scope-label" htmlFor="item-area-select">{t("itemAreaLabel")}</label>
            <select
              id="item-area-select"
              className="li-list-inspector__select"
              value={iItemAreaDraft}
              onChange={(e) => {
                setIItemAreaDraft(e.target.value);
                handleItemContextChange("itemAreaId", e.target.value);
              }}
            >
              <option value="">{t("areaNone")}</option>
              {areas.map((area) => (
                <option key={area.areaId} value={area.areaId}>{area.name}</option>
              ))}
            </select>
          </div>

          {/* Target member context */}
          <div className="li-inspector__scope-row">
            <label className="li-inspector__scope-label" htmlFor="item-member-select">{t("targetMemberLabel")}</label>
            <select
              id="item-member-select"
              className="li-list-inspector__select"
              value={iTargetMemberDraft}
              onChange={(e) => {
                setITargetMemberDraft(e.target.value);
                handleItemContextChange("targetMemberId", e.target.value);
              }}
            >
              <option value="">{t("memberNone")}</option>
              {members.map((m) => (
                <option key={m.memberId} value={m.memberId}>{m.preferredName ?? m.name}</option>
              ))}
            </select>
          </div>

          {/* Area inherited from list */}
          {linkedArea && (
            <div className="li-inspector__scope-row">
              <span className="li-inspector__scope-label">{t("areaLabel")}</span>
              <ContextChip label={linkedArea.name} />
            </div>
          )}

          {/* Linked plan */}
          {linkedEntityLabel && (
            <div className="li-inspector__scope-row">
              <span className="li-inspector__scope-label">{t("planLabel")}</span>
              <ContextChip label={linkedEntityLabel} onClick={openLinkedSource} />
            </div>
          )}

          {/* Last updated by */}
          {selectedInStore.updatedByMemberId && (() => {
            const m = members.find((x) => x.memberId === selectedInStore.updatedByMemberId);
            return m ? (
              <div className="li-inspector__scope-row">
                <span className="li-inspector__scope-label">{t("lastUpdatedBy")}</span>
                <span className="li-inspector__scope-value">{m.preferredName ?? m.name}</span>
              </div>
            ) : null;
          })()}
        </div>

        {/* Details section */}
        <div className="li-inspector__section">
          <div className="li-inspector__section-label">{t("detailsSection")}</div>

          <div className="li-inspector__field">
            <label className="li-inspector__field-label" htmlFor="li-qty">{t("quantityLabel")}</label>
            <input
              id="li-qty"
              className="li-inspector__field-input"
              value={iQtyDraft}
              onChange={(e) => setIQtyDraft(e.target.value)}
              onBlur={commitBaseFields}
              placeholder={t("quantityPlaceholder")}
            />
          </div>

          <div className="li-inspector__field">
            <label className="li-inspector__field-label" htmlFor="li-note">{t("noteLabel")}</label>
            <textarea
              id="li-note"
              className="li-inspector__field-textarea"
              value={iNoteDraft}
              onChange={(e) => setINoteDraft(e.target.value)}
              onBlur={commitBaseFields}
              placeholder={t("notePlaceholder")}
              rows={2}
            />
          </div>
        </div>

        {iSaving && <span className="li-inspector__saving">…</span>}

      </div>{/* /li-inspector__scroll */}

      {/* Bottom bar — sticky, outside scroll */}
      <div className="li-inspector__bottom-bar">
        <button
          type="button"
          className="li-inspector__bottom-close"
          onClick={() => setSelectedItem(null)}
          aria-label={t("cancel")}
          title={t("cancel")}
        >
          <IconChevronDown />
        </button>
        {selectedUpdatedDate && (
          <span className="li-inspector__bottom-meta">
            {t("updatedOn", { date: selectedUpdatedDate })}
          </span>
        )}
        {canRemove(selectedInStore.createdByMemberId) && (
          <button
            type="button"
            className="li-inspector__bottom-delete"
            onClick={handleInspectorRemove}
            aria-label={t("removeItem")}
            title={t("removeItem")}
          >
            <IconTrash />
          </button>
        )}
      </div>

    </div>
  ) : (
    <div className="li-list-inspector">
      {detail && detail.listId === activeListId ? (
        <>
          <div className="li-list-inspector__identity">
            <span
              className={`li-list-inspector__kind li-list-inspector__kind--${detail.kind.toLowerCase()}`}
              style={detail.color ? { background: detail.color } : undefined}
            />
            <div className="li-list-inspector__identity-text">
              <strong>{detail.name}</strong>
              <span>{detail.kind}</span>
            </div>
          </div>

          <div className="li-list-inspector__section">
            <div className="li-list-inspector__section-label">{t("listColorLabel")}</div>
            <div className="li-inspector__scope-row">
              <label className="li-inspector__scope-label" htmlFor="list-color-picker">{t("listColorLabel")}</label>
              <input
                id="list-color-picker"
                type="color"
                value={detail.color ?? "#000000"}
                disabled={listMetaSaving}
                onChange={(e) => handleListColorChange(e.target.value)}
                className="li-list-inspector__color-picker"
              />
              {detail.color && (
                <button
                  type="button"
                  className="btn btn-ghost btn-sm"
                  disabled={listMetaSaving}
                  onClick={() => handleListColorChange("")}
                >
                  {t("clearColor")}
                </button>
              )}
            </div>
          </div>

          <div className="li-list-inspector__section">
            <div className="li-list-inspector__section-label">{t("contextSection")}</div>
            <div className="li-inspector__scope-row">
              <span className="li-inspector__scope-label">{t("scopeLabel")}</span>
              <span className="li-inspector__scope-value">{t("scopeHousehold")}</span>
            </div>

            {linkedEntityLabel && (
              <div className="li-inspector__scope-row">
                <span className="li-inspector__scope-label">{t("planLabel")}</span>
                <ContextChip label={linkedEntityLabel} onClick={openLinkedSource} />
                <button type="button" className="btn btn-ghost btn-sm" onClick={handleUnlinkPlan}>
                  {t("unlinkPlan")}
                </button>
              </div>
            )}
          </div>

          <div className="li-list-inspector__section">
            <div className="li-list-inspector__section-label">{t("listStats")}</div>
            <span className="li-inspector-hint__stat">
              {unchecked.length} {unchecked.length === 1 ? t("itemSingular") : t("itemPlural")} {t("remaining")}
            </span>
            <span className="li-inspector-hint__stat">{checked.length} {t("done")}</span>
            <span className="li-inspector-hint__stat">{sorted.filter((i) => i.dueDate || i.reminder || i.repeat).length} {t("timeEnabled")}</span>
          </div>

          <div className="li-list-inspector__section">
            <div className="li-list-inspector__section-label">{t("listActions")}</div>
            {linkedEntityLabel && (
              <button type="button" className="btn btn-ghost btn-sm" onClick={openLinkedSource}>
                {t(detail?.linkedMealPlanWeekStart ? "goToLinkedMealPlan" : "goToLinkedEvent")}
              </button>
            )}
          </div>

          {listMetaError && <p className="error-msg">{listMetaError}</p>}
          <span className="li-inspector-hint__text">{t("selectItemHint")}</span>

          <div className="li-inspector__bottom-bar">
            <button
              type="button"
              className="li-inspector__bottom-close"
              onClick={() => setActiveListId(null)}
              aria-label={t("cancel")}
              title={t("cancel")}
            >
              <IconChevronDown />
            </button>
            <span className="li-inspector__bottom-meta">
              {unchecked.length} {unchecked.length === 1 ? t("itemSingular") : t("itemPlural")} {t("remaining")}
            </span>
            {canRemoveList && (
              <button
                type="button"
                className="li-inspector__bottom-delete"
                onClick={handleDelete}
                aria-label={t("deleteList")}
                title={t("deleteList")}
                disabled={deleting}
              >
                <IconTrash />
              </button>
            )}
          </div>
        </>
      ) : (
        <span className="li-inspector-hint__stat">{t("noListSelected")}</span>
      )}
    </div>
  ));

  const startRename = () => { if (openDetail) setRenameDraft(openDetail.name); };
  const renameInput = (
    <input
      className="lists-list-header__rename"
      value={renameDraft ?? ""}
      onChange={(e) => setRenameDraft(e.target.value)}
      onBlur={handleRenameCommit}
      onKeyDown={(e) => {
        if (e.key === "Enter") { e.preventDefault(); handleRenameCommit(); }
        else if (e.key === "Escape") { e.preventDefault(); setRenameDraft(null); }
      }}
      autoFocus
      aria-label={t("renameList")}
    />
  );
  const listOptions = !readOnly && (
    <ListOptionsMenu
      deleting={deleting}
      onRename={locked ? undefined : startRename}
      onArchive={isArchived || !canRemoveList ? undefined : handleArchive}
      onDelete={canRemoveList ? handleDelete : undefined}
    />
  );

  return (
    <div className="lists-surface l-surface">

      {/* Mobile header */}
      {isMobile && (
        <>
          <header className="lists-mobile-header">
            {renameDraft !== null && !locked ? renameInput : <button
              type="button"
              className="lists-mobile-header__trigger"
              onClick={(e) => { e.stopPropagation(); setShowSwitcherSheet(true); }}
            >
              <span className="lists-mobile-header__name">
                {activeListSummary?.name ?? openDetail?.name ?? t("title")}
              </span>
              {activeListSummary && activeListSummary.uncheckedCount > 0 && (
                <span className="li-count">{activeListSummary.uncheckedCount}</span>
              )}
              <span aria-hidden="true">▾</span>
            </button>}

            {/* Mobile view toggle */}
            {activeListId && (
              <button
                type="button"
                className={`lists-icon-btn${viewMode === "grid" ? " is-active" : ""}`}
                onClick={() => setViewMode((m) => m === "list" ? "grid" : "list")}
                title={viewMode === "grid" ? t("viewAsList") : t("viewAsGrid")}
              >
                {viewMode === "grid" ? <IconList /> : <IconGrid />}
              </button>
            )}
            {openDetail && listOptions}
          </header>
          {renameError && <p className="error-msg lists-move-error" role="alert">{renameError}</p>}
          {(linkedArea || linkedEntityLabel) && (
            <div className="lists-mobile-header__context">
              {linkedArea && <ContextChip label={linkedArea.name} />}
              {linkedEntityLabel && detail?.linkedEntityId && (
                <ContextChip label={linkedEntityLabel} onClick={openLinkedSource} />
              )}
            </div>
          )}
        </>
      )}

      {/* Surface body */}
      <div className="lists-surface-body l-surface-body">

        {/* Left switcher — desktop only */}
        {!isMobile && (
          <ListSwitcherPane
            lists={lists}
            activeListId={activeListId}
            areaNamesById={areaNamesById}
            onSelect={handleSelectList}
            onNewList={() => setShowCreate(true)}
          />
        )}

        {/* Main content pane */}
        <div
          className="lists-content-pane l-surface-content"
          style={detail?.color ? ({ "--primary": detail.color } as { [key: string]: string }) : undefined}
        >
          {listsStatus === "loading" && lists.length === 0 && (
            <div className="loading-wrap">{t("loading")}</div>
          )}

          {listsStatus !== "loading" && lists.length === 0 && !openDetail && (
            <div className="lists-empty-state">
              <p className="lists-empty-state__headline">{t("emptyHeadline")}</p>
              <p className="lists-empty-state__hint">{t("emptyHint")}</p>
              <button className="btn" onClick={() => setShowCreate(true)}>
                {t("newList")}
              </button>
            </div>
          )}

          {activeListId && (
            <>
              {detailStatus === "loading" && !detail && (
                <div className="loading-wrap">{t("loadingDetail")}</div>
              )}

              {detail && detail.listId === activeListId && (
                <>
                  {/* Desktop list header */}
                  {!isMobile && (
                    <div className="lists-list-header">
                      <div className="lists-list-header__main">
                        {locked ? (
                          <h2 className="lists-list-header__name">{detail.name}</h2>
                        ) : renameDraft !== null ? (
                          renameInput
                        ) : (
                          <button
                            type="button"
                            className="lists-list-header__name-btn"
                            onClick={() => setRenameDraft(detail.name)}
                            title={t("renameList")}
                          >
                            {detail.name}
                            {activeListSummary && activeListSummary.uncheckedCount > 0 && (
                              <span className="li-count">{activeListSummary.uncheckedCount}</span>
                            )}
                          </button>
                        )}
                        {renameError && (
                          <p className="error-msg" style={{ margin: 0 }}>{renameError}</p>
                        )}
                        {(linkedArea || linkedEntityLabel) && (
                          <div className="lists-list-header__context">
                            {linkedArea && <ContextChip label={linkedArea.name} />}
                            {linkedEntityLabel && detail?.linkedEntityId && (
                              <ContextChip label={linkedEntityLabel} onClick={openLinkedSource} />
                            )}
                          </div>
                        )}
                      </div>

                      <div className="lists-list-header__actions">
                        {/* Linked event shortcut */}
                        {linkedEntityLabel && (
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm"
                            onClick={openLinkedSource}
                            style={{ fontSize: "0.78rem" }}
                          >
                            {t(detail?.linkedMealPlanWeekStart ? "goToLinkedMealPlan" : "goToLinkedEvent")}
                          </button>
                        )}

                        {/* View mode toggle (icon) */}
                        <button
                          type="button"
                          className={`lists-icon-btn${viewMode === "grid" ? " is-active" : ""}`}
                          onClick={() => setViewMode((m) => m === "list" ? "grid" : "list")}
                          title={viewMode === "grid" ? t("viewAsList") : t("viewAsGrid")}
                        >
                          {viewMode === "grid" ? <IconList /> : <IconGrid />}
                        </button>

                        {listOptions}
                      </div>
                    </div>
                  )}

                  <div className="lists-privacy">
                    <span>{t(detail.isPrivate ? "scopePrivate" : "scopeHousehold")}</span>
                    {creator && !locked && (
                      <button type="button" className="btn btn-ghost btn-sm" disabled={listMetaSaving}
                        onClick={() => void changePrivacy(!detail.isPrivate)}>
                        {t(detail.isPrivate ? "shareList" : "makePrivate")}
                      </button>
                    )}
                    {viewer?.role === "Child" && <span>{t("childPrivacy")}</span>}
                    {listMetaError && <p role="alert">{listMetaError}</p>}
                  </div>
                  {isArchived && (
                    <div className="lists-archived-notice" role="status">
                      <span>{t("archivedNotice")}</span>
                      {!readOnly && <button type="button" className="btn btn-sm" onClick={handleRestore} disabled={moving}>
                        {t("restoreList")}
                      </button>}
                    </div>
                  )}
                  {actionError && <p className="error-msg lists-move-error" role="alert">{actionError}</p>}

                  {/* Quick add — TOP of list, expands on focus */}
                  {!locked && <div
                    className={`lists-quick-add${addExpanded ? " lists-quick-add--expanded" : ""}`}
                    onFocusCapture={() => setAddExpanded(true)}
                    onBlur={handleAddFocusLeave}
                  >
                    <span className="lists-quick-add__check" aria-hidden="true" />
                    <div className="lists-quick-add__col">
                      <input
                        ref={!isMobile ? desktopAddRef : undefined}
                        type="text"
                        className="lists-quick-add__input"
                        placeholder={t("addItemPlaceholder")}
                        onKeyDown={handleDesktopAddKey}
                        aria-label={t("addItem")}
                      />
                      {addExpanded && (
                        <>
                          {/* Icon action row — one toggle per temporal field */}
                          <div className="lists-quick-add__actions">
                            <button
                              type="button"
                              className={`lists-quick-add__action-btn${addOpenPanel === "dueDate" || addDueDateDraft ? " is-active" : ""}`}
                              onClick={() => setAddOpenPanel((p) => p === "dueDate" ? null : "dueDate")}
                              aria-label={t("dueDateLabel")}
                              title={t("dueDateLabel")}
                            >
                              <IconCalendar />
                            </button>
                            <button
                              type="button"
                              className={`lists-quick-add__action-btn${addOpenPanel === "reminder" || addReminderDraft ? " is-active" : ""}`}
                              onClick={() => setAddOpenPanel((p) => p === "reminder" ? null : "reminder")}
                              aria-label={t("reminderLabel")}
                              title={t("reminderLabel")}
                            >
                              <IconBell />
                            </button>
                            <button
                              type="button"
                              className={`lists-quick-add__action-btn${addOpenPanel === "repeat" || addRepeatFreqDraft ? " is-active" : ""}`}
                              onClick={() => setAddOpenPanel((p) => p === "repeat" ? null : "repeat")}
                              aria-label={t("repeatLabel")}
                              title={t("repeatLabel")}
                            >
                              <IconRepeat />
                            </button>
                          </div>

                          {/* Contextual panel — one at a time */}
                          <ListsAddTemporalPanel
                            openPanel={addOpenPanel}
                            dueDateValue={addDueDateDraft}
                            reminderValue={addReminderDraft}
                            repeatFreq={addRepeatFreqDraft}
                            repeatDays={addRepeatDaysDraft}
                            repeatAnswer={addRepeatAnswer}
                            repeatStartsOn={addRepeatStartsOn}
                            onRepeatAnswer={setAddRepeatAnswer}
                            dueDateInputId="qa-due"
                            reminderInputId="qa-reminder"
                            repeatInputId="qa-repeat"
                            onDueDateChange={setAddDueDateDraft}
                            onReminderChange={setAddReminderDraft}
                            onRepeatFreqChange={(v) => {
                              setAddRepeatFreqDraft(v);
                              setAddRepeatAnswer(null);
                              if (v !== "Weekly") setAddRepeatDaysDraft([]);
                            }}
                            onRepeatDayToggle={(idx) =>
                              setAddRepeatDaysDraft((prev) =>
                                prev.includes(idx) ? prev.filter((d) => d !== idx) : [...prev, idx],
                              )
                            }
                          />
                          <p className="lists-quick-add__hint">{t("addRowHint")}</p>
                        </>
                      )}
                    </div>
                  </div>}

                  {addError && (
                    <p className="error-msg" style={{ padding: "0.25rem 1rem" }}>
                      {addError}
                    </p>
                  )}

                  {!selectedInStore && writeErrorAlert}

                  {/* Item list / grid */}
                  <div
                    className={[
                      "lists-items-body",
                      viewMode === "grid" ? "lists-items-body--grid" : "",
                    ].filter(Boolean).join(" ")}
                  >
                    {viewMode === "list" && locked ? (
                      unchecked.map((item) => (
                        <ItemRow
                          key={item.itemId}
                          item={item}
                          listId={detail.listId}
                          selectedItemId={selectedItem?.item.itemId ?? null}
                          onSelect={handleSelectItem}
                          readOnly
                        />
                      ))
                    ) : viewMode === "list" ? (
                      <DndContext collisionDetection={closestCenter} onDragEnd={handleDragEnd}>
                        <SortableContext
                          items={unchecked.map((i) => i.itemId)}
                          strategy={verticalListSortingStrategy}
                        >
                          {unchecked.map((item) => (
                            <SortableItemRow
                              key={item.itemId}
                              item={item}
                              listId={detail.listId}
                              selectedItemId={selectedItem?.item.itemId ?? null}
                              onSelect={handleSelectItem}
                              onToggle={handleItemToggle}
                            />
                          ))}
                        </SortableContext>
                      </DndContext>
                    ) : (
                      <>
                        {/* Grid column header */}
                        <div className="lists-grid-header">
                          <span></span>
                          <span>{t("itemName")}</span>
                          <span>{t("dueDateLabel")}</span>
                          <span>★</span>
                        </div>
                        {unchecked.map((item) => (
                          <ItemRow
                            key={item.itemId}
                            item={item}
                            listId={detail.listId}
                            selectedItemId={selectedItem?.item.itemId ?? null}
                            onSelect={handleSelectItem}
                            onToggle={handleItemToggle}
                            gridMode
                            readOnly={locked}
                          />
                        ))}
                      </>
                    )}

                    {sorted.length === 0 && (
                      <p className="lists-items-empty">{t(isArchived ? "archivedNoItems" : "noItems")}</p>
                    )}

                    {checked.length > 0 && (
                      <>
                        <button
                          type="button"
                          className="lists-section-toggle"
                          onClick={() => setCheckedCollapsed((c) => !c)}
                        >
                          {checkedCollapsed
                            ? `▶ ${t("expandChecked", { count: checked.length })}`
                            : `▼ ${t("collapseChecked")}`}
                        </button>
                        {!checkedCollapsed && checked.map((item) => (
                          <ItemRow
                            key={item.itemId}
                            item={item}
                            listId={detail.listId}
                            selectedItemId={selectedItem?.item.itemId ?? null}
                            onSelect={handleSelectItem}
                            onToggle={handleItemToggle}
                            gridMode={viewMode === "grid"}
                            readOnly={locked}
                          />
                        ))}
                      </>
                    )}
                  </div>
                </>
              )}
            </>
          )}
        </div>

        {/* Desktop inspector */}
        <InspectorPanel
          title={selectedInStore?.name ?? (detail?.name)}
          onClose={selectedInStore ? () => setSelectedItem(null) : undefined}
        >
          {inspectorContent}
        </InspectorPanel>
      </div>

      {/* Mobile: FAB */}
      {isMobile && openDetail && !locked && !showMobileAdd && (
        <button
          type="button"
          className="lists-fab"
          aria-label={t("addItem")}
          onClick={() => setShowMobileAdd(true)}
        >
          +
        </button>
      )}

      {/* Mobile: add composer */}
      {isMobile && showMobileAdd && openDetail && !locked && (
        <div className="lists-add-composer">
          <input
            ref={addInputRef}
            type="text"
            className="lists-add-composer__input"
            placeholder={t("addItemPlaceholder")}
            onKeyDown={async (e) => {
              if (e.key === "Escape") { setShowMobileAdd(false); setAddError(null); resetAddDrafts(); return; }
              if (e.key !== "Enter") return;
              const name = (e.target as HTMLInputElement).value.trim();
              if (!name) return;
              if (addNeedsAnswer) { setAddError(t("shortMonthAnswerFirst")); return; }
              (e.target as HTMLInputElement).value = "";
              await handleMobileAddSubmit(name);
              addInputRef.current?.focus();
            }}
            autoFocus
            aria-label={t("addItem")}
          />
          <div className="lists-add-composer__actions">
            <button
              type="button"
              className={`lists-quick-add__action-btn${addOpenPanel === "dueDate" || addDueDateDraft ? " is-active" : ""}`}
              onClick={() => setAddOpenPanel((p) => p === "dueDate" ? null : "dueDate")}
              aria-label={t("dueDateLabel")}
            >
              <IconCalendar />
            </button>
            <button
              type="button"
              className={`lists-quick-add__action-btn${addOpenPanel === "reminder" || addReminderDraft ? " is-active" : ""}`}
              onClick={() => setAddOpenPanel((p) => p === "reminder" ? null : "reminder")}
              aria-label={t("reminderLabel")}
            >
              <IconBell />
            </button>
            <button
              type="button"
              className={`lists-quick-add__action-btn${addOpenPanel === "repeat" || addRepeatFreqDraft ? " is-active" : ""}`}
              onClick={() => setAddOpenPanel((p) => p === "repeat" ? null : "repeat")}
              aria-label={t("repeatLabel")}
            >
              <IconRepeat />
            </button>
          </div>
          <ListsAddTemporalPanel
            openPanel={addOpenPanel}
            dueDateValue={addDueDateDraft}
            reminderValue={addReminderDraft}
            repeatFreq={addRepeatFreqDraft}
            repeatDays={addRepeatDaysDraft}
            repeatAnswer={addRepeatAnswer}
            repeatStartsOn={addRepeatStartsOn}
            onRepeatAnswer={setAddRepeatAnswer}
            dueDateInputId="m-qa-due"
            reminderInputId="m-qa-rem"
            repeatInputId="m-qa-repeat"
            onDueDateChange={setAddDueDateDraft}
            onReminderChange={setAddReminderDraft}
            onRepeatFreqChange={(v) => {
              setAddRepeatFreqDraft(v);
              setAddRepeatAnswer(null);
              if (v !== "Weekly") setAddRepeatDaysDraft([]);
            }}
            onRepeatDayToggle={(idx) =>
              setAddRepeatDaysDraft((prev) =>
                prev.includes(idx) ? prev.filter((d) => d !== idx) : [...prev, idx],
              )
            }
          />
          <button
            type="button"
            className="lists-add-composer__close"
            onClick={() => { setShowMobileAdd(false); setAddError(null); resetAddDrafts(); }}
            aria-label={t("cancel")}
          >
            ✕
          </button>
        </div>
      )}

      {/* Mobile: item detail sheet */}
      {isMobile && selectedItem && (
        <BottomSheetDetail
          open={!!selectedItem}
          onClose={() => setSelectedItem(null)}
          title={selectedInStore?.name}
        >
          {inspectorContent}
        </BottomSheetDetail>
      )}

      {/* Mobile: list switcher sheet */}
      {isMobile && (
        <BottomSheetDetail
          open={showSwitcherSheet}
          onClose={() => setShowSwitcherSheet(false)}
          title={t("title")}
        >
          <div className="lists-switcher-sheet">
            {listsStatus === "loading" && lists.length === 0 ? (
              <p style={{ padding: "1rem", color: "var(--muted)", textAlign: "center" }}>{t("loading")}</p>
            ) : (
              lists.map((list) => (
                <button
                  key={list.id}
                  type="button"
                  className={`lists-switcher-sheet__row${list.id === activeListId ? " is-active" : ""}`}
                  onClick={() => handleSelectList(list.id)}
                >
                  <span className="lists-switcher-sheet__name">{list.name}</span>
                  {list.uncheckedCount > 0 && (
                    <span className="li-count">{list.uncheckedCount}</span>
                  )}
                  {(list.areaId || list.linkedEntityType === "CalendarEvent") && (
                    <span className="lists-switcher-sheet__cues">
                      {list.areaId && areaNamesById[list.areaId] && (
                        <span className="lists-switcher-sheet__cue">{areaNamesById[list.areaId]}</span>
                      )}
                      {list.linkedEntityType === "CalendarEvent" && (
                        <span className="lists-switcher-sheet__cue">{t("planLabel")}</span>
                      )}
                    </span>
                  )}
                </button>
              ))
            )}
            <ArchivedLists variant="sheet" activeListId={activeListId} onSelect={handleSelectList} />
            <button
              type="button"
              className="btn btn-ghost btn-sm"
              style={{ marginTop: "0.75rem", width: "100%" }}
              onClick={() => { setShowSwitcherSheet(false); setShowCreate(true); }}
            >
              + {t("newList")}
            </button>
            {detail?.listId === activeListId && detail && !locked && (
              <ListKindField kind={detail.kind} saving={listMetaSaving}
                onChange={(kind) => { void handleListKindChange(kind); }} />
            )}
            {listMetaError && <p className="error-msg" role="alert">{listMetaError}</p>}
          </div>
        </BottomSheetDetail>
      )}

      {/* Create list modal */}
      {showCreate && <CreateListModal onClose={() => setShowCreate(false)} />}

      {/* Linked event modal */}
      {showLinkedEvent && detail?.linkedEntityType === "CalendarEvent" && detail.linkedEntityId && (
        <EditEntityModal
          type="event"
          id={detail.linkedEntityId}
          onClose={() => setShowLinkedEvent(false)}
        />
      )}
    </div>
  );
}
