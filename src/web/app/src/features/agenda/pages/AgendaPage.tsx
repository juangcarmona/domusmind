import { CalendarEntrySharingControl } from "../../../components/agenda/CalendarEntrySharingControl";
import { useState, useCallback, useEffect, useMemo, useRef, type TouchEvent } from "react";
import { useParams, useSearchParams, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { useIsMobile } from "../../../hooks/useIsMobile";
import { weekApi } from "../../agenda-today/api/weekApi";
import type { WeeklyGridResponse } from "../../agenda-today/types";
import type { ApiError } from "../../../api/domusmindApi";
import { externalCalendarApi } from "../../../api/externalCalendarApi";
import { familyApi } from "../../../api/familyApi";
import { mealPlanningApi } from "../../../api/mealPlanningApi";
import { withOverdueTasks } from "../../agenda-today/utils/todayPanelHelpers";
import { SkippedRoutineDays } from "../components/SkippedRoutineDays";
import { PausedRoutines } from "../components/PausedRoutines";
import { fetchPlans } from "../../../store/plansSlice";
import { fetchFamilySharedLists } from "../../../store/listsSlice";
import { fetchRoutines } from "../../../store/routinesSlice";
import { fetchTimeline } from "../../../store/timelineSlice";
import { PlanningAddModal } from "../../agenda-planning/components/modals/PlanningAddModal";
import { InspectorPanel } from "../../../components/InspectorPanel";
import { BottomSheetDetail } from "../../../components/BottomSheetDetail";
import { AgendaTimelineNotes } from "../components/AgendaTimelineNotes";
import { AgendaHeader, type AgendaView } from "../components/AgendaHeader";
import { CalendarRefreshNotice } from "../components/CalendarRefreshNotice";
import { MemberDayView } from "../components/MemberDayView";
import { MemberWeekView } from "../components/MemberWeekView";
import { MemberMonthView } from "../components/MemberMonthView";
import { AgendaSelectedDayDetail } from "../components/AgendaSelectedDayDetail";
import { TodayBoard } from "../../agenda-today/components/board/TodayBoard";
import { WeeklyHouseholdGrid } from "../../agenda-today/components/grid/WeeklyHouseholdGrid";
import { PlanningMobileWeekStrip } from "../../agenda-planning/components/PlanningMobileWeekStrip";
import { MonthView } from "../../agenda-today/components/MonthView";
import { useMonthGridCache } from "../../agenda-today/hooks/useMonthGridCache";
import type { CalendarEntry } from "../../agenda-today/utils/calendarEntry";
import { normalizeCellItems } from "../../agenda-today/utils/calendarEntry";
import {
  AgendaInlineEntityEditor,
  AgendaProjectedListItemBridge,
  AgendaReadOnlyEntryDetail,
} from "../../../components/agenda/AgendaInspectorContent";
import {
  toIsoDate,
  addDays,
  addMonths,
  startOfWeek,
} from "../../agenda-today/utils/dateUtils";
import "../../editors/editors.css";

const VALID_MODES: AgendaView[] = ["day", "week", "month"];

export function AgendaPage() {
  const { memberId } = useParams<{ memberId?: string }>();
  return <ScopedAgenda key={memberId ?? "household"} memberId={memberId} />;
}

function ScopedAgenda({ memberId }: { memberId?: string }) {
  const dispatch = useAppDispatch();
  const [searchParams, setSearchParams] = useSearchParams();
  const navigate = useNavigate();
  const { t, i18n } = useTranslation("agenda");
  const { t: tLists } = useTranslation("lists");
  const { t: tMeals } = useTranslation("mealPlanning");
  const isMobile = useIsMobile();

  const isHousehold = memberId === undefined;

  const family = useAppSelector((s) => s.household.family);
  const familyId = family?.familyId ?? "";
  const firstDayOfWeek = family?.firstDayOfWeek ?? null;
  const members = useAppSelector((s) => s.household.members);

  const householdMember = isHousehold
    ? undefined
    : members.find((m) => m.memberId === memberId);

  const todayIso = toIsoDate(new Date());
  const initialDate = searchParams.get("date") ?? todayIso;
  const [selectedDate, setSelectedDate] = useState<string>(initialDate);

  const modeParam = searchParams.get("mode");
  const view: AgendaView = VALID_MODES.includes(modeParam as AgendaView)
    ? (modeParam as AgendaView)
    : "day";

  // A Plan shows the list that is linked to it.
  useEffect(() => {
    if (familyId) void dispatch(fetchFamilySharedLists(familyId));
  }, [dispatch, familyId]);

  const manager = members.some((m) => m.isCurrentUser && m.isManager);
  const privateMemberId = householdMember?.isCurrentUser || (manager && householdMember?.role === "Child")
    ? householdMember.memberId : undefined;
  const [loadedGrid, setGrid] = useState<{ data: WeeklyGridResponse; scope?: string } | null>(null);
  const grid = loadedGrid && loadedGrid.scope === privateMemberId ? loadedGrid.data : null;
  const gridRequest = useRef(0);
  const [gridLoading, setGridLoading] = useState(false);
  const [gridError, setGridError] = useState<string | null>(null);

  const [selectedEntry, setSelectedEntry] = useState<CalendarEntry | null>(null);
  const [selectionHydrationError, setSelectionHydrationError] = useState<string | null>(null);
  const [externalEntryLoading, setExternalEntryLoading] = useState(false);

  const [showAddModal, setShowAddModal] = useState(false);
  const touchStart = useRef<{ x: number; y: number } | null>(null);
  const [addAt, setAddAt] = useState<{ time?: string; date?: string; person?: string }>({});

  const [monthAnchor, setMonthAnchor] = useState<string>(selectedDate);
  useEffect(() => {
    if (selectedDate.slice(0, 7) !== monthAnchor.slice(0, 7)) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
      setMonthAnchor(selectedDate);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedDate]);

  const [calendarRevision, setCalendarRevision] = useState(0);
  const { monthDaySummary } = useMonthGridCache(
    familyId,
    monthAnchor,
    firstDayOfWeek,
    isHousehold && view === "month",
    calendarRevision,
  );

  const weekStartForSelected = toIsoDate(
    startOfWeek(new Date(selectedDate + "T00:00:00"), firstDayOfWeek),
  );
  const mealPlanWeekStarts = useMemo(() => isHousehold
    ? [...new Set([
        toIsoDate(startOfWeek(new Date(weekStartForSelected + "T00:00:00"), "monday")),
        toIsoDate(startOfWeek(new Date(addDays(weekStartForSelected, 6) + "T00:00:00"), "monday")),
      ])]
    : [], [isHousehold, weekStartForSelected]);

  const fetchGrid = useCallback(
    async (weekStart: string) => {
      if (!familyId) return;
      const requestId = ++gridRequest.current;
      setGridLoading(true);
      setGridError(null);
      try {
        const today = toIsoDate(new Date());
        const [week, late, mealAgendas] = await Promise.all([
          weekApi.getWeeklyGrid(familyId, weekStart, privateMemberId),
          weekStart <= today && today < addDays(weekStart, 7)
            ? familyApi.getEnrichedTimeline(familyId, { types: "Task", statuses: "Pending", to: addDays(today, -1) })
            : null,
          Promise.all(mealPlanWeekStarts.map((mealWeekStart) =>
            mealPlanningApi.getForAgenda(familyId, mealWeekStart).then((agenda) => ({ mealWeekStart, agenda })),
          )),
        ]);
        const data = late ? withOverdueTasks(week, late.groups.flatMap((group) => group.entries), today) : week;
        const mealsByDate = new Map<string, NonNullable<WeeklyGridResponse["sharedCells"][number]["meals"]>>();
        const days = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
        for (const { mealWeekStart, agenda } of mealAgendas) {
          for (const slot of agenda.slots) {
            const dayOffset = days.indexOf(slot.dayOfWeek);
            if (dayOffset < 0) continue;
            const date = addDays(mealWeekStart, dayOffset);
            const typeLabel = tMeals(`mealTypes.${slot.mealType}` as Parameters<typeof tMeals>[0], {
              defaultValue: tMeals("title"),
            });
            const title = slot.label?.trim() || slot.notes?.trim();
            const meals = mealsByDate.get(date) ?? [];
            meals.push({
              id: `meal:${date}:${slot.mealType}`,
              title: title ? `${typeLabel}: ${title}` : typeLabel,
              mealType: slot.mealType,
              mealTypeLabel: typeLabel,
              notes: slot.notes,
              isOptional: slot.isOptional,
            });
            mealsByDate.set(date, meals);
          }
        }
        data.sharedCells = data.sharedCells.map((cell) => ({
          ...cell,
          meals: mealsByDate.get(cell.date.slice(0, 10)) ?? [],
        }));
        if (requestId === gridRequest.current) setGrid({ data, scope: privateMemberId });
      } catch (err) {
        if (requestId !== gridRequest.current) return;
        const apiErr = err as Partial<ApiError>;
        setGridError(apiErr.message ?? t("error"));
      } finally {
        if (requestId === gridRequest.current) setGridLoading(false);
      }
    },
    [familyId, privateMemberId, mealPlanWeekStarts, t, tMeals],
  );

  useEffect(() => {
    if (familyId) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
      fetchGrid(weekStartForSelected);
    }
  }, [weekStartForSelected, fetchGrid, familyId]);

  useEffect(() => {
    setSearchParams(
      (prev) => {
        const next = new URLSearchParams(prev);
        next.set("date", selectedDate);
        return next;
      },
      { replace: true },
    );
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedDate]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    setSelectedEntry(null);
    setSelectionHydrationError(null);
    setExternalEntryLoading(false);
  }, [selectedDate, view]);

  function handleViewChange(newView: AgendaView) {
    setSearchParams(
      (prev) => {
        const next = new URLSearchParams(prev);
        if (newView === "day") next.delete("mode");
        else next.set("mode", newView);
        return next;
      },
      { replace: false },
    );
  }

  function handleScopeChange(newScope: "household" | string) {
    const params = new URLSearchParams();
    if (view !== "day") params.set("mode", view);
    params.set("date", selectedDate);
    const qs = params.toString() ? `?${params.toString()}` : "";
    if (newScope === "household") {
      navigate(`/agenda${qs}`);
    } else {
      navigate(`/agenda/members/${newScope}${qs}`);
    }
  }

  function handlePrev() {
    if (view === "day") setSelectedDate(addDays(selectedDate, -1));
    else if (view === "week") setSelectedDate(addDays(selectedDate, -7));
    else setMonthAnchor(addMonths(monthAnchor, -1));
  }

  function handleNext() {
    if (view === "day") setSelectedDate(addDays(selectedDate, 1));
    else if (view === "week") setSelectedDate(addDays(selectedDate, 7));
    else setMonthAnchor(addMonths(monthAnchor, 1));
  }

  // On a touch screen, a horizontal swipe goes to the next or the previous day, week or month.
  function handleTouchEnd(event: TouchEvent) {
    const start = touchStart.current;
    touchStart.current = null;
    if (!start) return;
    const { clientX, clientY } = event.changedTouches[0];
    const [dx, dy] = [clientX - start.x, clientY - start.y];
    if (Math.abs(dx) < 50 || Math.abs(dx) < Math.abs(dy) * 1.5) return;
    if (dx < 0) handleNext();
    else handlePrev();
  }

  function handleToday() {
    setSelectedDate(todayIso);
    setMonthAnchor(todayIso);
  }

  function findEntryAcrossGrid(
    type: "event" | "task" | "routine" | "list-item" | "meal",
    id: string,
    date?: string | null,
  ): CalendarEntry | null {
    if (!grid) return null;
    const memberCells = isHousehold
      ? grid.members.flatMap((m) => m.cells)
      : (grid.members.find((m) => m.memberId === memberId)?.cells ?? []);
    const cells = [...(grid.sharedCells ?? []), ...memberCells];

    for (const cell of cells) {
      const entries = normalizeCellItems(cell);
      const found = entries.find((e) => e.id === id && e.sourceType === type && (type !== "routine" || !date || e.date === date));
      if (found) return found;
    }
    return null;
  }

  function handleItemClick(type: "event" | "task" | "routine" | "list-item" | "meal", id: string, date?: string | null) {
    if (type === "meal") return;
    setSelectedEntry(null);
    setSelectionHydrationError(null);

    const found = findEntryAcrossGrid(type, id, date);
    if (found) {
      setSelectedEntry(found);
      return;
    }

    if (type === "list-item") {
      setSelectionHydrationError(t("item.listItemNotFound"));
      return;
    }

    if (type === "event") {
      if (!familyId || !memberId) {
        setSelectionHydrationError(t("item.entryNotFound"));
        return;
      }

      setExternalEntryLoading(true);
      externalCalendarApi.getExternalEntry(familyId, memberId, id)
        .then((res) => {
          const entry: CalendarEntry = {
            id: res.entryId,
            isExternalCalendar: true,
            sourceType: "event",
            displayType: "event",
            title: res.title,
            time: res.time ?? null,
            endTime: res.endTime ?? null,
            date: res.date,
            endDate: res.endDate ?? null,
            isAllDay: res.isAllDay,
            subtitle: null,
            status: res.status,
            color: null,
            isCompleted: res.status === "Cancelled",
            isOverdue: false,
            isReadOnly: true,
            sourceLabel: res.providerLabel ?? undefined,
            openInProviderUrl: res.openInProviderUrl ?? undefined,
            calendarName: res.calendarName ?? undefined,
            location: res.location ?? undefined,
          };
          setSelectedEntry(entry);
        })
        .catch((err: { status?: number }) => {
          if (err?.status === 404) {
            setSelectionHydrationError(t("item.entryNotFound"));
          } else {
            setSelectionHydrationError(t("item.entryLoadFailed"));
          }
        })
        .finally(() => setExternalEntryLoading(false));
      return;
    }

    setSelectionHydrationError(t("item.entryLoadFailed"));
  }

  function handleOpenListItemInLists(listId: string, itemId: string) {
    navigate(`/lists/${listId}?itemId=${encodeURIComponent(itemId)}`);
  }

  function handleDayDrill(date: string) {
    setSelectedDate(date);
    handleViewChange("day");
  }

  function handleMonthSelectDate(date: string) {
    setSelectedDate(date);
  }

  function handleMemberClick(clickedMemberId: string) {
    handleScopeChange(clickedMemberId);
  }

  /** Opens the choice of what to add, with the person, the day and the time where it was asked for. */
  function handleAddEntry(at: { time?: string; date?: string; person?: string } = {}) {
    setAddAt({ person: memberId, ...at });
    setShowAddModal(true);
  }

  async function handleModalSuccess() {
    setCalendarRevision((revision) => revision + 1);
    // The panel of an entry reads these, so they include what was just created.
    if (familyId) await Promise.all([dispatch(fetchTimeline({ familyId })), dispatch(fetchRoutines(familyId)), dispatch(fetchPlans({ familyId }))]);
    await fetchGrid(weekStartForSelected);
  }

  async function refreshRoutines() {
    setCalendarRevision((revision) => revision + 1);
    await Promise.all([dispatch(fetchRoutines(familyId)), fetchGrid(weekStartForSelected)]);
  }

  async function handleInlineEditorSaved() {
    if (!familyId || !selectedEntry) {
      return;
    }

    if (selectedEntry.sourceType === "task") {
      await dispatch(fetchTimeline({ familyId }));
    } else if (selectedEntry.sourceType === "routine") {
      await refreshRoutines();
      return;
    } else if (selectedEntry.sourceType === "event") {
      await dispatch(fetchPlans({ familyId }));
    }

    await fetchGrid(weekStartForSelected);

    const refreshed = findEntryAcrossGrid(selectedEntry.sourceType, selectedEntry.id, selectedEntry.date);
    if (refreshed) {
      setSelectedEntry(refreshed);
    }
  }

  const memberRow = isHousehold
    ? null
    : (grid?.members.find((m) => m.memberId === memberId) ?? null);

  function renderInspectorBody() {
    if (!selectedEntry) return null;

    if (selectedEntry.sourceType === "list-item") {
      return (
        <AgendaProjectedListItemBridge
          entry={selectedEntry}
          onOpenInLists={handleOpenListItemInLists}
        />
      );
    }

    // A closed task is history: it is shown and not edited.
    const isClosedTask = selectedEntry.sourceType === "task" && selectedEntry.isCompleted;
    if (!selectedEntry.isReadOnly && !isClosedTask) {
      return (
        <AgendaInlineEntityEditor
          entry={selectedEntry}
          familyId={familyId}
          members={members}
          onCancel={() => setSelectedEntry(null)}
          onSaved={handleInlineEditorSaved}
        />
      );
    }

    return (
      <>
        <AgendaReadOnlyEntryDetail entry={selectedEntry} />
        {selectedEntry.isExternalCalendar && memberId && householdMember?.isCurrentUser && (
          <CalendarEntrySharingControl
            key={selectedEntry.id}
            familyId={familyId}
            memberId={memberId}
            entryId={selectedEntry.id}
            onSaved={async () => {
              await fetchGrid(weekStartForSelected);
              setSelectedEntry(null);
            }}
          />
        )}
      </>
    );
  }

  function renderInspectorContent() {
    if (externalEntryLoading) {
      return <p className="agenda-inspector-warning">{t("item.externalEntryLoading")}</p>;
    }
    if (selectionHydrationError) {
      return <p className="agenda-inspector-warning">{selectionHydrationError}</p>;
    }

    const body = renderInspectorBody();
    if (!body) {
      return <p className="agenda-inspector-warning">{t("item.entryLoadFailed")}</p>;
    }
    return body;
  }

  const scope = isHousehold ? "household" : (memberId ?? "");
  const inspectorTitle = selectedEntry?.title ?? "";

  const headerMembers = members
    .filter((m) => ["Adult", "Child", "Caregiver"].includes(m.role ?? ""))
    .map((m) => ({
      memberId: m.memberId,
      name: m.name,
      avatarInitial: m.avatarInitial,
      avatarIconId: m.avatarIconId,
      avatarColorId: m.avatarColorId,
    }));

  const householdLabel = family?.name ?? t("household", "Household");

  if (!familyId) {
    return <div className="loading-wrap">{t("loading")}</div>;
  }

  if (!isHousehold && memberId && !householdMember) {
    return <p className="error-msg">{t("memberNotFound")}</p>;
  }

  const emptyMemberRow = {
    memberId: memberId ?? "",
    name: householdMember?.name ?? "",
    role: "",
    cells: [],
  };

  return (
    <div className={`agenda-surface l-surface${selectedEntry && !isMobile ? " agenda-surface--inspector" : ""}`}>
      <AgendaHeader
        scope={scope}
        members={headerMembers}
        householdLabel={householdLabel}
        selectedDate={view === "month" ? monthAnchor : selectedDate}
        view={view}
        firstDayOfWeek={firstDayOfWeek}
        onScopeChange={handleScopeChange}
        onViewChange={handleViewChange}
        onPrev={handlePrev}
        onNext={handleNext}
        onToday={handleToday}
      />

      <div className="agenda-body l-surface-body">
        <div
          className="agenda-canvas l-surface-content"
          onTouchStart={(event) => { touchStart.current = { x: event.touches[0].clientX, y: event.touches[0].clientY }; }}
          onTouchEnd={handleTouchEnd}
        >
          {householdMember?.isCurrentUser && householdMember.role === "Child" && (
            <p>{tLists("childPrivacy")}</p>
          )}
          {gridLoading && <div className="loading-wrap">{t("loading")}</div>}
          {gridError && <p className="error-msg">{gridError}</p>}

          {!gridLoading && !gridError && (
            <>
              {familyId && memberId && householdMember?.isCurrentUser && <CalendarRefreshNotice key={`${familyId}:${memberId}`} familyId={familyId} memberId={memberId} />}
              {isHousehold && familyId && (
                <AgendaTimelineNotes key={`${familyId}:${selectedDate}`} familyId={familyId} date={selectedDate} editable={view === "day"} />
              )}
              {isHousehold && view === "day" && (
                <TodayBoard
                  grid={grid}
                  selectedDate={selectedDate}
                  loading={false}
                  error={null}
                  isToday={selectedDate === todayIso}
                  onPrevDay={handlePrev}
                  onNextDay={handleNext}
                  onToday={handleToday}
                  onItemClick={handleItemClick}
                  onMemberClick={handleMemberClick}
                />
              )}
              {isHousehold && view === "week" && isMobile && (
                <PlanningMobileWeekStrip
                  grid={grid}
                  loading={false}
                  error={null}
                  selectedDate={selectedDate}
                  onDaySelect={setSelectedDate}
                  onItemClick={handleItemClick}
                />
              )}
              {isHousehold && view === "week" && !isMobile && (
                <WeeklyHouseholdGrid
                  grid={grid}
                  loading={false}
                  error={null}
                  selectedDate={selectedDate}
                  onDayClick={handleDayDrill}
                  onAdd={(date, person) => handleAddEntry({ date, person })}
                  onItemClick={handleItemClick}
                />
              )}
              {isHousehold && view === "month" && (
                <>
                  <MonthView
                    selectedDate={selectedDate}
                    today={todayIso}
                    firstDayOfWeek={firstDayOfWeek}
                    displayAnchor={monthAnchor}
                    daySummary={monthDaySummary}
                    onSelectDay={handleMonthSelectDate}
                    onPrevMonth={() => setMonthAnchor(addMonths(monthAnchor, -1))}
                    onNextMonth={() => setMonthAnchor(addMonths(monthAnchor, 1))}
                  />
                  <h2 className="agenda-selected-date">{new Date(selectedDate + "T00:00:00").toLocaleDateString(i18n.language, {
                    weekday: "long", day: "numeric", month: "long", year: "numeric",
                  })}</h2>
                  <AgendaSelectedDayDetail
                    grid={grid}
                    selectedDate={selectedDate}
                    loading={gridLoading}
                    onItemClick={handleItemClick}
                  />
                </>
              )}

              <SkippedRoutineDays familyId={familyId} memberId={memberId} onRestored={refreshRoutines} />
              {isHousehold && <PausedRoutines familyId={familyId} onSelect={setSelectedEntry} />}

              {!isHousehold && view === "day" && (
                <MemberDayView
                  member={memberRow ?? emptyMemberRow}
                  selectedDate={selectedDate}
                  sharedCell={grid?.sharedCells.find((c) => c.date.slice(0, 10) === selectedDate) ?? null}
                  onItemClick={handleItemClick}
                  onSlotClick={(time) => handleAddEntry({ time })}
                />
              )}
              {!isHousehold && view === "week" && (
                <MemberWeekView
                  member={memberRow ?? emptyMemberRow}
                  selectedDate={selectedDate}
                  sharedCells={grid?.sharedCells ?? []}
                  onItemClick={handleItemClick}
                  onDaySelect={setSelectedDate}
                  onDayClick={handleDayDrill}
                  onSlotClick={(time) => handleAddEntry({ time })}
                />
              )}
              {!isHousehold && view === "month" && (
                <MemberMonthView
                  key={calendarRevision}
                  memberId={memberId ?? null}
                  selectedDate={selectedDate}
                  firstDayOfWeek={firstDayOfWeek}
                  monthAnchor={monthAnchor}
                  onMonthChange={setMonthAnchor}
                  memberRow={memberRow}
                  sharedCells={grid?.sharedCells ?? []}
                  gridLoading={gridLoading}
                  onSelectDay={handleMonthSelectDate}
                  onItemClick={handleItemClick}
                />
              )}
            </>
          )}
        </div>

        {!isMobile && (selectedEntry || selectionHydrationError || externalEntryLoading) && (
          <InspectorPanel
            title={selectedEntry ? inspectorTitle : t("inspector.loadIssue")}
            onClose={() => {
              setSelectedEntry(null);
              setSelectionHydrationError(null);
              setExternalEntryLoading(false);
            }}
          >
            {renderInspectorContent()}
          </InspectorPanel>
        )}
      </div>

      <button
        type="button"
        className="agenda-fab"
        aria-label={t("addEntry")}
        onClick={() => handleAddEntry()}
      >
        +
      </button>

      {isMobile && (selectedEntry || selectionHydrationError || externalEntryLoading) && (
        <BottomSheetDetail
          open
          onClose={() => {
            setSelectedEntry(null);
            setSelectionHydrationError(null);
            setExternalEntryLoading(false);
          }}
          title={selectedEntry?.title ?? t("inspector.loadIssue")}
        >
          {renderInspectorContent()}
        </BottomSheetDetail>
      )}

      {showAddModal && (
        <PlanningAddModal
          familyId={familyId}
          members={members}
          onClose={() => setShowAddModal(false)}
          onSuccess={async () => {
            setShowAddModal(false);
            await handleModalSuccess();
          }}
          defaults={{
            participantMemberIds: addAt.person ? [addAt.person] : [],
            assigneeId: addAt.person,
            initialStartDate: addAt.date ?? selectedDate,
            initialStartClock: addAt.time,
          }}
        />
      )}
    </div>
  );
}

export { AgendaPage as MemberAgendaPage };
