import { useState, useEffect } from "react";
import { useTranslation } from "react-i18next";
import type { CalendarSharingChoice, ExternalCalendarConnectionDetail } from "../../../api/externalCalendarApi";
import { CalendarSharingEditor } from "../../../components/agenda/CalendarSharingEditor";

const HORIZON_OPTIONS = [30, 90, 180, 365] as const;

interface Props {
  detail: ExternalCalendarConnectionDetail;
  saving: boolean;
  onSave: (selectedIds: Set<string>, horizonDays: number, refreshes: boolean) => void;
  onSaveSharing: (feedId: string, choice: CalendarSharingChoice) => Promise<void>;
}

export function CalendarFeedSelector({ detail, saving, onSave, onSaveSharing }: Props) {
  const { t } = useTranslation("settings");

  const [selected, setSelected] = useState<Set<string>>(
    () => new Set(detail.feeds.filter((f) => f.isSelected).map((f) => f.calendarId)),
  );
  const [horizonDays, setHorizonDays] = useState(detail.forwardHorizonDays);
  const [refreshes, setRefreshes] = useState(detail.scheduledRefreshEnabled);
  const [dirty, setDirty] = useState(false);

  // Re-sync selection state whenever detail is refreshed after a save or initial load.
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    setSelected(new Set(detail.feeds.filter((f) => f.isSelected).map((f) => f.calendarId)));
    setHorizonDays(detail.forwardHorizonDays);
    setRefreshes(detail.scheduledRefreshEnabled);
    setDirty(false);
  }, [detail]);

  const calendars = detail.availableCalendars.length > 0
    ? detail.availableCalendars
    : detail.feeds.map((f) => ({
        calendarId: f.calendarId,
        calendarName: f.calendarName,
        isDefault: false,
        isSelected: f.isSelected,
      }));

  function toggle(calendarId: string) {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(calendarId)) next.delete(calendarId);
      else next.add(calendarId);
      return next;
    });
    setDirty(true);
  }

  function handleHorizonChange(days: number) {
    setHorizonDays(days);
    setDirty(true);
  }

  return (
    <div className="calendar-feed-selector">
      <h4 className="calendar-feed-selector-title">{t("connectedCalendars.selectCalendars")}</h4>

      {calendars.length === 0 ? (
        <p className="settings-empty">{t("connectedCalendars.noCalendarsAvailable")}</p>
      ) : (
        <ul className="calendar-feed-list">
          {calendars.map((cal) => (
            <li key={cal.calendarId} className="calendar-feed-item">
              <label className="calendar-feed-label">
                <input
                  type="checkbox"
                  className="calendar-feed-checkbox"
                  checked={selected.has(cal.calendarId)}
                  onChange={() => toggle(cal.calendarId)}
                />
                <span className="calendar-feed-name">
                  {cal.calendarName}
                  {cal.isDefault && (
                    <span className="calendar-feed-default-badge">
                      {t("connectedCalendars.default")}
                    </span>
                  )}
                </span>
              </label>
              {detail.feeds.filter((feed) => feed.calendarId === cal.calendarId).map((feed) => (
                <CalendarSharingEditor
                  key={`${feed.feedId}:${feed.defaultSharingLabel ?? "full"}:${feed.shareWithHousehold}`}
                  initial={{
                    mode: feed.defaultSharingLabel ? "label" : "full",
                    label: feed.defaultSharingLabel ?? null,
                    shareWithHousehold: detail.provider === "google" ? feed.shareWithHousehold === true : undefined,
                  }}
                  onSave={(choice) => onSaveSharing(feed.feedId, choice)}
                />
              ))}
            </li>
          ))}
        </ul>
      )}

      <div className="calendar-horizon-selector">
        <label className="settings-field-label">{t("connectedCalendars.forwardHorizon")}</label>
        <div className="calendar-horizon-options">
          {HORIZON_OPTIONS.map((days) => (
            <button
              key={days}
              type="button"
              className={`calendar-horizon-btn${horizonDays === days ? " active" : ""}`}
              onClick={() => handleHorizonChange(days)}
            >
              {days} {t("connectedCalendars.days")}
            </button>
          ))}
        </div>
      </div>

      <label className="calendar-feed-label">
        <input
          type="checkbox"
          className="calendar-feed-checkbox"
          checked={refreshes}
          onChange={(e) => { setRefreshes(e.target.checked); setDirty(true); }}
        />
        <span>{t("connectedCalendars.autoRefresh", { minutes: detail.scheduledRefreshIntervalMinutes })}</span>
      </label>

      {dirty && (
        <div className="calendar-feed-actions">
          <button
            type="button"
            className="btn btn-primary btn-sm"
            disabled={saving}
            onClick={() => {
              onSave(selected, horizonDays, refreshes);
              setDirty(false);
            }}
          >
            {saving ? t("connectedCalendars.saving") : t("connectedCalendars.saveSelection")}
          </button>
        </div>
      )}
    </div>
  );
}
