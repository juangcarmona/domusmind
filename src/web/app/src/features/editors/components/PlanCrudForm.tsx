import { useState, useEffect, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { domusmindApi } from "../../../api/domusmindApi";
import { scheduleEvent } from "../../../store/plansSlice";
import { fetchAreas } from "../../../store/areasSlice";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { toLocalDateInput, toLocalTimeInput } from "../utils";
import { DateInput } from "../../../components/DateInput";
import { EventChecklistSection } from "../../lists/components/EventChecklistSection";
import { calendarApi } from "../../../api/calendarApi";
import type { PlanReminder } from "../../../api/types/calendarTypes";
import { PlanReminders } from "./PlanReminders";
import { MemberAvatar } from "../../settings/components/avatar/MemberAvatar";

interface PlanCrudFormProps {
  mode: "create" | "edit";
  familyId: string;
  eventId?: string;
  initialTitle?: string;
  initialStartDate?: string | null;
  initialStartClock?: string | null;
  initialEndDate?: string | null;
  initialEndClock?: string | null;
  initialStartTime?: string | null;
  initialEndTime?: string | null;
  initialDescription?: string | null;
  initialColor?: string | null;
  /** Pre-selects the area picker (create mode only). */
  initialAreaId?: string;
  initialParticipantMemberIds?: string[];
  initialReminders?: PlanReminder[];
  /** False when the person may only read the Plan. */
  canChange?: boolean;
  members?: {
    memberId: string;
    name: string;
    preferredName?: string | null;
    avatarIconId?: number | null;
    avatarColorId?: number | null;
    avatarInitial?: string;
  }[];
  onCancel: () => void;
  onSuccess: () => void | Promise<void>;
}

export function PlanCrudForm({
  mode,
  familyId,
  eventId,
  initialTitle,
  initialStartDate,
  initialStartClock,
  initialEndDate,
  initialEndClock,
  initialStartTime,
  initialEndTime,
  initialDescription,
  initialColor,
  initialAreaId,
  initialParticipantMemberIds,
  initialReminders,
  canChange = true,
  members,
  onCancel,
  onSuccess,
}: PlanCrudFormProps) {
  const dispatch = useAppDispatch();
  const { t: tPlans } = useTranslation("plans");
  const { t: tCommon } = useTranslation("common");
  const { t: tAreas } = useTranslation("areas");

  const areas = useAppSelector((s) => s.areas.items);
  const areasStatus = useAppSelector((s) => s.areas.status);
  // A child plans only for themselves.
  const child = useAppSelector((s) => s.household.members.find((m) => m.isCurrentUser && m.role === "Child"));

  useEffect(() => {
    if (areasStatus === "idle") dispatch(fetchAreas(familyId));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [areasStatus, familyId]);

  const [title, setTitle] = useState(initialTitle ?? "");
  const [startDate, setStartDate] = useState(
    initialStartDate ?? toLocalDateInput(initialStartTime),
  );
  const [startTime, setStartTime] = useState(
    initialStartClock !== undefined
      ? (initialStartClock ?? "")
      : toLocalTimeInput(initialStartTime),
  );
  const [endDate, setEndDate] = useState(
    initialEndDate ?? toLocalDateInput(initialEndTime),
  );
  const [endTime, setEndTime] = useState(
    initialEndClock !== undefined
      ? (initialEndClock ?? "")
      : toLocalTimeInput(initialEndTime),
  );
  const [description, setDescription] = useState(initialDescription ?? "");
  const [color, setColor] = useState(
    initialColor ?? "#3B82F6",
  );
  const [selectedAreaId, setSelectedAreaId] = useState(initialAreaId ?? "");
  const [scope, setScope] = useState<"Household" | "Members">(
    (initialParticipantMemberIds?.length ?? 0) > 0 ? "Members" : "Household",
  );
  const [participantMemberIds, setParticipantMemberIds] = useState<string[]>(
    initialParticipantMemberIds ?? [],
  );
  const [reminders, setReminders] = useState<PlanReminder[]>(initialReminders ?? []);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (initialColor || !selectedAreaId) return;
    const selected = areas.find((a) => a.areaId === selectedAreaId);
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    if (selected?.color) setColor(selected.color);
  }, [areas, selectedAreaId, initialColor]);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setError(null);

    // The end is optional: a start time without an end time on the same day is a Plan with no end.
    const hasNoEnd = !!startTime && !endTime && endDate === startDate;
    const planEndTime = startTime ? endTime || undefined : undefined;
    const planEndDate = hasNoEnd ? undefined : endDate || (planEndTime ? startDate : undefined);

    if (planEndDate && startTime && !endTime) {
      setError(tPlans("form.endTimeRequired"));
      setSubmitting(false);
      return;
    }

    if (mode === "create") {
      if (!title.trim() || !startDate) {
        setSubmitting(false);
        return;
      }
      const result = await dispatch(
        scheduleEvent({
          familyId,
          title: title.trim(),
          date: startDate,
          time: startTime || undefined,
          endDate: planEndDate,
          endTime: planEndTime,
          description: description.trim() || undefined,
          color,
          areaId: selectedAreaId || null,
          participantMemberIds: child ? [child.memberId] : participantMemberIds.length > 0 ? participantMemberIds : undefined,
          reminders,
        }),
      );
      setSubmitting(false);
      if (scheduleEvent.fulfilled.match(result)) {
        await Promise.resolve(onSuccess());
      } else {
        setError((result.payload as string) ?? tCommon("failed"));
      }
      return;
    }

    if (!eventId || !startDate) {
      setSubmitting(false);
      return;
    }

    try {
      await domusmindApi.rescheduleEvent(eventId, {
        date: startDate,
        time: startTime || undefined,
        endDate: planEndDate,
        endTime: planEndTime,
        title: title.trim(),
        description: description.trim(),
        color,
      });

      // Sync participant changes: diff initial vs current and drive
      // the add/remove endpoints individually (RescheduleEvent has no
      // participant field — participants are managed by their own commands).
      const initial = initialParticipantMemberIds ?? [];
      const toAdd = participantMemberIds.filter((id) => !initial.includes(id));
      const toRemove = initial.filter((id) => !participantMemberIds.includes(id));

      await Promise.all([
        ...toAdd.map((id) => calendarApi.addEventParticipant(eventId, id)),
        ...toRemove.map((id) => calendarApi.removeEventParticipant(eventId, id)),
      ]);
      await saveReminders(eventId);

      setSubmitting(false);
      await Promise.resolve(onSuccess());
    } catch (err) {
      setError((err as { message?: string }).message ?? tCommon("failed"));
      setSubmitting(false);
    }
  }

  /** Sends only the reminders that changed, one after another, because they all change the same Plan. */
  async function saveReminders(id: string) {
    const before = initialReminders ?? [];
    for (const { minutesBefore } of before)
      if (!reminders.some((reminder) => reminder.minutesBefore === minutesBefore)) await calendarApi.removeReminder(id, minutesBefore);
    for (const reminder of reminders) {
      const saved = before.find((item) => item.minutesBefore === reminder.minutesBefore);
      if (!saved) await calendarApi.addReminder(id, reminder);
      else if (saved.atItsOwnTime !== reminder.atItsOwnTime) await calendarApi.setReminder(id, reminder);
    }
  }

  /** Takes the Plan out of active planning for good; it stays in history. */
  async function cancelPlan(id: string) {
    setSubmitting(true);
    setError(null);
    try {
      await calendarApi.cancelEvent(id);
      await Promise.resolve(onSuccess());
      onCancel();
    } catch (err) {
      setError((err as { message?: string }).message ?? tCommon("failed"));
      setSubmitting(false);
    }
  }

  return (
    <>
      <h2>{mode === "create" ? tPlans("add") : tPlans("title")}</h2>
      <form onSubmit={handleSubmit}>
        {child && <p className="settings-description">{tPlans(canChange ? "form.onlyForYou" : "form.onlyAdults")}</p>}
        <fieldset disabled={!canChange} style={{ border: 0, margin: 0, padding: 0, minWidth: 0 }}>
        <div className="form-group">
          <label htmlFor="plan-form-title">{tPlans("form.title")}</label>
          <input
            id="plan-form-title"
            className="form-control"
            type="text"
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            required
            autoFocus
          />
        </div>
       <div className="form-group">
  <label htmlFor="plan-form-start-date">{tPlans("form.startDate")}</label>
  <div className="editor-date-time-row">
    <DateInput
      id="plan-form-start-date"
      className="form-control"
      value={startDate}
      onChange={setStartDate}
      required
    />
    <input
      id="plan-form-start-time"
      className="form-control"
      type="time"
      value={startTime}
      onChange={(e) => setStartTime(e.target.value)}
      aria-label={tPlans("form.startTime")}
    />
  </div>
</div>

<div className="form-group">
  <label htmlFor="plan-form-end-date">{tPlans("form.endDate")}</label>
  <div className="editor-date-time-row">
    <DateInput
      id="plan-form-end-date"
      className="form-control"
      value={endDate}
      onChange={setEndDate}
    />
    <input
      id="plan-form-end-time"
      className="form-control"
      type="time"
      value={endTime}
      onChange={(e) => setEndTime(e.target.value)}
      aria-label={tPlans("form.endTime")}
    />
  </div>
</div>
        {!child && members && members.length > 0 && (
          <>
            <div className="form-group">
              <label htmlFor="plan-form-scope">{tPlans("form.scopeLabel")}</label>
              <select
                id="plan-form-scope"
                className="form-control"
                value={scope}
                onChange={(e) => {
                  const next = e.target.value as "Household" | "Members";
                  setScope(next);
                  if (next === "Household") {
                    setParticipantMemberIds([]);
                  }
                }}
              >
                <option value="Household">{tPlans("form.scopeHousehold")}</option>
                <option value="Members">{tPlans("form.scopeMembers")}</option>
              </select>
            </div>
            {scope === "Members" && (
              <div className="form-group">
                <label>{tPlans("form.targetMembersLabel")}</label>
                <div style={{ display: "flex", flexWrap: "wrap", gap: "0.5rem" }}>
                  {members.map((m) => {
                    const displayName = m.preferredName || m.name;
                    return (
                      <label
                        key={m.memberId}
                        style={{ display: "flex", alignItems: "center", gap: "0.4rem", cursor: "pointer" }}
                      >
                        <input
                          type="checkbox"
                          checked={participantMemberIds.includes(m.memberId)}
                          onChange={(e) => {
                            if (e.target.checked) {
                              setParticipantMemberIds((prev) => [...prev, m.memberId]);
                            } else {
                              setParticipantMemberIds((prev) => prev.filter((id) => id !== m.memberId));
                            }
                          }}
                        />
                        <MemberAvatar
                          initial={m.avatarInitial ?? displayName[0]?.toUpperCase() ?? "?"}
                          avatarIconId={m.avatarIconId}
                          avatarColorId={m.avatarColorId}
                          size={22}
                        />
                        {displayName}
                      </label>
                    );
                  })}
                </div>
              </div>
            )}
          </>
        )}
        {/* The area is chosen when the Plan is created; it cannot be changed afterwards. */}
        {mode === "create" && areas.length > 0 ? (
          <div className="inline-form">
            <div className="form-group" style={{ flex: 1 }}>
              <label htmlFor="plan-form-area">{tAreas("areaLabel")}</label>
              <select
                id="plan-form-area"
                className="form-control"
                value={selectedAreaId}
                onChange={(e) => {
                  const id = e.target.value;
                  setSelectedAreaId(id);
                  if (!id) return;
                  const selected = areas.find((a) => a.areaId === id);
                  if (selected?.color) setColor(selected.color);
                }}
              >
                <option value="">{tAreas("noArea")}</option>
                {areas.map((a) => (
                  <option key={a.areaId} value={a.areaId}>{a.name}</option>
                ))}
              </select>
            </div>
            <div className="form-group" style={{ flex: "0 0 auto" }}>
              <label htmlFor="plan-form-color">{tPlans("form.colorLabel")}</label>
              <input
                id="plan-form-color"
                className="form-control editor-color-swatch"
                type="color"
                value={color}
                onChange={(e) => setColor(e.target.value.toUpperCase())}
              />
            </div>
          </div>
        ) : (
          <div className="form-group">
            <label htmlFor="plan-form-color">{tPlans("form.colorLabel")}</label>
            <input
              id="plan-form-color"
              className="form-control editor-color-swatch"
              type="color"
              value={color}
              onChange={(e) => setColor(e.target.value.toUpperCase())}
            />
          </div>
        )}
        <div className="form-group">
          <label htmlFor="plan-form-desc">{tPlans("form.description")}</label>
          <input
            id="plan-form-desc"
            className="form-control"
            type="text"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>
        <PlanReminders familyId={familyId} date={startDate} time={startTime} value={reminders} onChange={setReminders} isChild={Boolean(child)} />
        </fieldset>

        {mode === "edit" && eventId && (
          <EventChecklistSection eventId={eventId} familyId={familyId} />
        )}

        {mode === "edit" && eventId && canChange && (
          <div className="task-form-close">
            <button
              type="button"
              className="btn btn-ghost btn-sm"
              disabled={submitting}
              onClick={() => { if (window.confirm(tPlans("confirmCancel"))) void cancelPlan(eventId); }}
            >
              {tPlans("cancelEvent")}
            </button>
          </div>
        )}
        {error && <p className="error-msg">{error}</p>}
        <div className="modal-footer">
          <button type="button" className="btn btn-ghost" onClick={onCancel}>
            {tCommon("cancel")}
          </button>
          {canChange && <button type="submit" className="btn" disabled={submitting}>
            {submitting ? tCommon("saving") : mode === "create" ? tPlans("form.save") : tCommon("save")}
          </button>}
        </div>
      </form>
    </>
  );
}
