import type { EnrichedTimelineEntry } from "../../../api/domusmindApi";
import type { WeeklyGridCell, WeeklyGridMember, WeeklyGridResponse } from "../types";
import {
  type CalendarEntry,
  type CalendarEntryDisplayType,
  ENTRY_DISPLAY_PRIORITY,
  normalizeCellItems,
} from "./calendarEntry";

// ----------------------------------------------------------------
// Re-exports for consumers that were using the old TodayEntry name.
// CalendarEntry is the canonical type; TodayEntry is an alias.
// ----------------------------------------------------------------

export type { CalendarEntry };
export type TodayEntry = CalendarEntry;
export type TodayEntryDisplayType = CalendarEntryDisplayType;

// ----------------------------------------------------------------
// Today Panel display state
// ----------------------------------------------------------------

/** Driving model for a member card in collapsed and expanded states. */
export interface TodayPanelDisplayState {
  /** Items shown in collapsed state (max 2, active first; completed only when they are the only items). */
  visibleCollapsed: CalendarEntry[];
  /** How many active items are hidden when collapsed (shown as +N). */
  overflowCount: number;
  /** All active (non-completed) items — full list for expanded state. */
  activeItems: CalendarEntry[];
  /** Completed/cancelled items — expanded state only, low emphasis. */
  completedItems: CalendarEntry[];
  /** True when there are no items at all. */
  isEmpty: boolean;
}

// ----------------------------------------------------------------
// Sorting
// ----------------------------------------------------------------

/**
 * Sort a mixed entry list using the strict Today Panel ordering:
 *   1. overdue  2. task  3. important list item  4. event  5. routine  6. list item  7. completed
 *
 * Within events, timed events sort before untimed. All other types keep
 * their original relative order (stable sort on equal priority).
 */
export function sortEntries(entries: CalendarEntry[]): CalendarEntry[] {
  return [...entries].sort((a, b) => {
    const pa = ENTRY_DISPLAY_PRIORITY[a.displayType];
    const pb = ENTRY_DISPLAY_PRIORITY[b.displayType];
    if (pa !== pb) return pa - pb;

    if (a.sourceType === "event" && b.sourceType === "event") {
      if (a.time === null && b.time === null) return 0;
      if (a.time === null) return 1;
      if (b.time === null) return -1;
      return a.time.localeCompare(b.time);
    }

    return 0;
  });
}

// ----------------------------------------------------------------
// Collapse/expand slicing
// ----------------------------------------------------------------

/**
 * Split a sorted entry list into the display pieces needed by a member card.
 *
 * Collapsed source prefers active items; falls back to completed only when
 * there are no active items (spec: "may show those as the visible items").
 */
export function splitForDisplay(
  entries: CalendarEntry[],
): TodayPanelDisplayState {
  const activeItems = entries.filter((e) => e.displayType !== "completed");
  const completedItems = entries.filter((e) => e.displayType === "completed");
  const isEmpty = entries.length === 0;

  const collapsedSource = activeItems.length > 0 ? activeItems : completedItems;
  const visibleCollapsed = collapsedSource.slice(0, 2);
  const overflowCount = activeItems.length > 2 ? activeItems.length - 2 : 0;

  return { visibleCollapsed, overflowCount, activeItems, completedItems, isEmpty };
}

// ----------------------------------------------------------------
// Public entry-point functions
// ----------------------------------------------------------------

/**
 * Build the full sorted entry list for a single member on the selected date.
 *
 * The pending tasks of the days before come in the cell of today (see withOverdueTasks).
 * Tasks without a due date are not in any cell, so they are not shown here.
 */
export function buildMemberEntries(
  member: WeeklyGridMember,
  selectedDate: string,
  sharedCellForDate?: WeeklyGridCell | null,
): CalendarEntry[] {
  const selectedCell = member.cells.find(
    (c) => c.date.slice(0, 10) === selectedDate,
  ) ?? { date: selectedDate, events: [], tasks: [], routines: [], listItems: [] };

  return sortEntries(normalizeCellItems(withHouseholdEntries(selectedCell, sharedCellForDate)));
}

/** Adds to the day of a person what concerns everyone: the Plans for nobody in particular, household routines and list items. */
export function withHouseholdEntries(cell: WeeklyGridCell, sharedCell?: WeeklyGridCell | null): WeeklyGridCell {
  if (!sharedCell) return cell;
  return {
    ...cell,
    events: [...(cell.events ?? []), ...(sharedCell.events ?? [])],
    routines: [...(cell.routines ?? []), ...(sharedCell.routines ?? [])],
    listItems: [...(cell.listItems ?? []), ...(sharedCell.listItems ?? [])],
  };
}

/**
 * Build the sorted entry list for the Household (shared/unassigned) row.
 *
 * Uses only the selected date's shared cell. Personal member items must not
 * appear here — callers must only pass the grid's sharedCells array.
 */
export function buildSharedEntries(
  sharedCells: WeeklyGridCell[],
  selectedDate: string,
): CalendarEntry[] {
  const cell = sharedCells.find((c) => c.date.slice(0, 10) === selectedDate);
  if (!cell) return [];
  return sortEntries(normalizeCellItems(cell));
}

/** Puts the pending tasks of the days before in the cell of today, for the household or for the person who has them. */
export function withOverdueTasks(grid: WeeklyGridResponse, overdue: EnrichedTimelineEntry[], today: string): WeeklyGridResponse {
  const fill = (cells: WeeklyGridCell[], assigneeId: string | null) => cells.map((cell) => cell.date.slice(0, 10) !== today ? cell : {
    ...cell,
    overdueTasks: overdue
      .filter((task) => task.assigneeId === assigneeId && task.effectiveDate !== null && task.effectiveDate < today)
      .map((task) => ({
        taskId: task.entryId, title: task.title, dueDate: task.effectiveDate, dueTime: task.effectiveTime,
        status: task.status, color: task.color,
      })),
  });
  return {
    ...grid,
    sharedCells: fill(grid.sharedCells, null),
    members: grid.members.map((member) => ({ ...member, cells: fill(member.cells, member.memberId) })),
  };
}
