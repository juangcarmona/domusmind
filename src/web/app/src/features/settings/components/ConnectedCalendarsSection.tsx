import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import {
  fetchConnections,
  fetchConnectionDetail,
  configureConnection,
  syncConnection,
  disconnectConnection,
  clearDetail,
} from "../../../store/externalCalendarSlice";
import { externalCalendarApi, type CalendarOAuthProvider, type CalendarSharingChoice, type ExternalCalendarConnectionDetail } from "../../../api/externalCalendarApi";
import { ConnectionStatusBadge } from "./ConnectionStatusBadge";
import { ConnectCalendarPanel, CALENDAR_CALLBACK_PATHS } from "./ConnectCalendarPanel";
import { CalendarFeedSelector } from "./CalendarFeedSelector";
import { HouseholdCalendarStatuses } from "./HouseholdCalendarStatuses";

export function ConnectedCalendarsSection() {
  const { t } = useTranslation("settings");
  const { t: tCommon } = useTranslation("common");
  const dispatch = useAppDispatch();

  const family = useAppSelector((s) => s.household.family);
  const members = useAppSelector((s) => s.household.members);
  const connections = useAppSelector((s) => s.externalCalendar.connections);
  const detail = useAppSelector((s) => s.externalCalendar.detail);
  const loadStatus = useAppSelector((s) => s.externalCalendar.status);

  // Find the member that corresponds to the currently authenticated user.
  const myMember = members.find((m) => m.isCurrentUser);

  const [connectProvider, setConnectProvider] = useState<CalendarOAuthProvider | null>(() =>
    window.location.pathname === CALENDAR_CALLBACK_PATHS.google ? "google"
      : window.location.pathname === CALENDAR_CALLBACK_PATHS.outlook ? "outlook" : null,
  );
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const [disconnecting, setDisconnecting] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [configuring, setConfiguring] = useState(false);
  const [syncingAll, setSyncingAll] = useState(false);
  const [syncAllResult, setSyncAllResult] = useState<{ done: number; total: number } | null>(null);

  useEffect(() => {
    if (family && myMember) {
      dispatch(fetchConnections({ familyId: family.familyId, memberId: myMember.memberId }));
    }
  }, [dispatch, family, myMember]);

  useEffect(() => {
    if (expandedId && family && myMember) {
      dispatch(
        fetchConnectionDetail({
          familyId: family.familyId,
          memberId: myMember.memberId,
          connectionId: expandedId,
        }),
      );
    } else {
      dispatch(clearDetail());
    }
  }, [dispatch, expandedId, family, myMember]);

  if (!family || !myMember) return null;

  async function handleSync(connectionId: string) {
    if (!family || !myMember) return;
    setError(null);
    try {
      await dispatch(
        syncConnection({ familyId: family.familyId, memberId: myMember.memberId, connectionId }),
      ).unwrap();
      await dispatch(fetchConnections({ familyId: family.familyId, memberId: myMember.memberId }));
      if (expandedId === connectionId) {
        await dispatch(
          fetchConnectionDetail({
            familyId: family.familyId,
            memberId: myMember.memberId,
            connectionId,
          }),
        );
      }
    } catch {
      setError(t("connectedCalendars.syncError"));
    }
  }

  async function handleSyncAll() {
    if (!family || !myMember) return;
    setSyncingAll(true);
    setSyncAllResult(null);
    setError(null);
    try {
      const result = await externalCalendarApi.syncAllConnections(family.familyId, myMember.memberId);
      setSyncAllResult({ done: result.acceptedConnectionCount, total: result.requestedConnectionCount });
    } catch {
      setError(t("connectedCalendars.syncError"));
    } finally {
      // Each connection keeps showing its own state, so one that failed is not hidden by the result of all.
      await dispatch(fetchConnections({ familyId: family.familyId, memberId: myMember.memberId }));
      setSyncingAll(false);
    }
  }

  async function handleDisconnect(connectionId: string) {
    if (!family || !myMember) return;
    if (!window.confirm(t("connectedCalendars.disconnectConfirm"))) return;
    setDisconnecting(connectionId);
    setError(null);
    try {
      await dispatch(
        disconnectConnection({
          familyId: family.familyId,
          memberId: myMember.memberId,
          connectionId,
        }),
      ).unwrap();
      if (expandedId === connectionId) setExpandedId(null);
    } catch {
      setError(t("connectedCalendars.disconnectError"));
    } finally {
      setDisconnecting(null);
    }
  }

  async function handleSaveSharing(connectionId: string, feedId: string, choice: CalendarSharingChoice) {
    if (!family || !myMember) throw new Error("Calendar owner is unavailable");
    await externalCalendarApi.setFeedSharing(family.familyId, myMember.memberId, connectionId, feedId, choice);
    await dispatch(fetchConnectionDetail({ familyId: family.familyId, memberId: myMember.memberId, connectionId })).unwrap();
  }

  async function handleSaveFeedSelection(
    connectionId: string,
    detail: ExternalCalendarConnectionDetail,
    selectedIds: Set<string>,
    forwardHorizonDays: number,
    scheduledRefreshEnabled: boolean,
  ) {
    if (!family || !myMember) return;
    setConfiguring(true);
    setError(null);
    try {
      await dispatch(
        configureConnection({
          familyId: family.familyId,
          memberId: myMember.memberId,
          connectionId,
          body: {
            selectedCalendars: detail.availableCalendars.map((c) => ({
              calendarId: c.calendarId,
              calendarName: c.calendarName,
              isSelected: selectedIds.has(c.calendarId),
            })),
            forwardHorizonDays,
            scheduledRefreshEnabled,
            scheduledRefreshIntervalMinutes: detail.scheduledRefreshIntervalMinutes,
          },
        }),
      ).unwrap();
      dispatch(
        fetchConnectionDetail({
          familyId: family.familyId,
          memberId: myMember.memberId,
          connectionId,
        }),
      );
      dispatch(fetchConnections({ familyId: family.familyId, memberId: myMember.memberId }));
    } catch {
      setError(t("connectedCalendars.configureError"));
    } finally {
      setConfiguring(false);
    }
  }

  function formatDate(iso: string | null) {
    if (!iso) return "—";
    return new Date(iso).toLocaleString();
  }

  return (
    <section className="settings-section">
      <h2 className="settings-section-title">{t("connectedCalendars.title")}</h2>

      <p className="settings-description">
        {t("connectedCalendars.description")}
      </p>

      {myMember.isManager && <HouseholdCalendarStatuses familyId={family.familyId} members={members} currentMemberId={myMember.memberId} />}

      {error && <p className="form-error">{error}</p>}

      {loadStatus === "loading" && connections.length === 0 && (
        <p className="settings-loading">{tCommon("loading")}</p>
      )}

      {connections.length > 1 && (
        <div className="calendar-connection-actions">
          <button className="btn btn-secondary btn-sm" type="button" disabled={syncingAll} onClick={() => void handleSyncAll()}>
            {syncingAll ? t("connectedCalendars.syncing") : t("connectedCalendars.syncAll")}
          </button>
          {syncAllResult && <span role="status">{t("connectedCalendars.syncAllResult", syncAllResult)}</span>}
        </div>
      )}

      {connections.length > 0 && (
        <div className="calendar-connections-list">
          {connections.map((conn) => {
            const isExpanded = expandedId === conn.connectionId;
            const isSyncing = conn.isSyncInProgress || conn.status === "syncing";
            const isDisconnecting = disconnecting === conn.connectionId;

            return (
              <div key={conn.connectionId} className="calendar-connection-card">
                <div
                  className="calendar-connection-header"
                  role="button"
                  tabIndex={0}
                  onClick={() => setExpandedId(isExpanded ? null : conn.connectionId)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter" || e.key === " ") {
                      e.preventDefault();
                      setExpandedId(isExpanded ? null : conn.connectionId);
                    }
                  }}
                >
                  <div className="calendar-connection-info">
                    <span className="calendar-connection-provider-icon">📅</span>
                    <div>
                      <span className="calendar-connection-label">
                        {conn.accountDisplayLabel ?? conn.accountEmail}
                      </span>
                      <span className="calendar-connection-email">
                        {[conn.providerLabel, conn.accountDisplayLabel && conn.accountEmail].filter(Boolean).join(" · ")}
                      </span>
                    </div>
                  </div>
                  <div className="calendar-connection-meta">
                    <ConnectionStatusBadge status={conn.status} />
                    <span className="calendar-connection-feed-count">
                      {conn.selectedCalendarCount} {t("connectedCalendars.calendarsSelected")}
                      {" · "}{t("connectedCalendars.horizon", { days: conn.forwardHorizonDays })}
                      {" · "}{t("connectedCalendars.lastSync")}: {formatDate(conn.lastSuccessfulSyncUtc)}
                    </span>
                    <span className="calendar-connection-chevron">{isExpanded ? "▲" : "▼"}</span>
                  </div>
                </div>

                {isExpanded && (
                  <div className="calendar-connection-body">
                    <div className="calendar-connection-dates">
                      <span className="settings-field-label">{t("connectedCalendars.lastSyncAttempt", "Last sync attempt")}</span>
                      <span className="settings-field-value">{formatDate(conn.lastSyncAttemptUtc)}</span>
                    </div>
                    <div className="calendar-connection-dates">
                      <span className="settings-field-label">{t("connectedCalendars.lastSync")}</span>
                      <span className="settings-field-value">{formatDate(conn.lastSuccessfulSyncUtc)}</span>
                    </div>
                    <div className="calendar-connection-dates">
                      <span className="settings-field-label">{t("connectedCalendars.lastFailure", "Last failure")}</span>
                      <span className="settings-field-value">{formatDate(conn.lastSyncFailureUtc)}</span>
                    </div>

                    {conn.lastErrorMessage && (
                      <p className="settings-description">{conn.lastErrorMessage}</p>
                    )}

                    {conn.importedEntryCount === 0 && (
                      <p className="settings-empty">
                        {t("connectedCalendars.noImportedEventsYet", "No imported events yet")}
                      </p>
                    )}

                    {detail?.connectionId === conn.connectionId && (
                      <CalendarFeedSelector
                        detail={detail}
                        saving={configuring}
                        onSaveSharing={(feedId, choice) => handleSaveSharing(conn.connectionId, feedId, choice)}
                        onSave={(selectedIds, horizonDays, refreshes) =>
                          handleSaveFeedSelection(conn.connectionId, detail, selectedIds, horizonDays, refreshes)
                        }
                      />
                    )}

                    <div className="calendar-connection-actions">
                      <button
                        className="btn btn-secondary btn-sm"
                        onClick={() => handleSync(conn.connectionId)}
                        disabled={isSyncing}
                        type="button"
                      >
                        {isSyncing ? t("connectedCalendars.syncing") : t("connectedCalendars.syncNow")}
                      </button>
                      <button
                        className="btn btn-danger btn-sm"
                        onClick={() => handleDisconnect(conn.connectionId)}
                        disabled={isDisconnecting}
                        type="button"
                      >
                        {isDisconnecting
                          ? t("connectedCalendars.disconnecting")
                          : t("connectedCalendars.disconnect")}
                      </button>
                    </div>
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}

      {connections.length === 0 && loadStatus !== "loading" && (
        <p className="settings-empty">{t("connectedCalendars.noConnections")}</p>
      )}

      {!connectProvider && (
        <div className="calendar-connection-actions">
        <button
          className="btn btn-primary"
          style={{ marginTop: "1rem" }}
          onClick={() => setConnectProvider("outlook")}
          type="button"
        >
          {t("connectedCalendars.connectOutlook")}
        </button>
        {myMember.role === "Adult" && (
          <button type="button" className="btn btn-primary" onClick={() => setConnectProvider("google")}>
            {t("connectedCalendars.connectGoogle")}
          </button>
        )}
        </div>
      )}

      {connectProvider && (
        <ConnectCalendarPanel
          provider={connectProvider}
          familyId={family.familyId}
          memberId={myMember.memberId}
          onConnected={() => {
            setConnectProvider(null);
            dispatch(fetchConnections({ familyId: family.familyId, memberId: myMember.memberId }));
          }}
          onCancel={() => setConnectProvider(null)}
        />
      )}
    </section>
  );
}
