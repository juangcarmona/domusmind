import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { externalCalendarApi, type ExternalCalendarConnectionSummary } from "../../../api/externalCalendarApi";

export function CalendarRefreshNotice({ familyId, memberId }: { familyId: string; memberId: string }) {
  const { t, i18n } = useTranslation("agenda");
  const [{ connections, checkedAt }, setSnapshot] = useState<{
    connections: ExternalCalendarConnectionSummary[]; checkedAt: number;
  }>({ connections: [], checkedAt: 0 });

  useEffect(() => {
    let active = true;
    externalCalendarApi.listConnections(familyId, memberId)
      .then((result) => { if (active) setSnapshot({ connections: result, checkedAt: Date.now() }); })
      .catch(() => { if (active) setSnapshot({ connections: [], checkedAt: 0 }); });
    return () => { active = false; };
  }, [familyId, memberId]);

  const outlookExpired = connections.some((connection) =>
    connection.provider === "microsoft" && connection.status === "auth_expired");
  const googleUnavailable = connections.filter((connection) =>
    connection.provider === "google" && connection.selectedCalendarCount > 0 &&
    (["auth_expired", "failed", "partial_failure"].includes(connection.status) ||
      !connection.lastSuccessfulSyncUtc ||
      (connection.scheduledRefreshEnabled && connection.status !== "syncing" &&
        checkedAt - Date.parse(connection.lastSuccessfulSyncUtc) > connection.scheduledRefreshIntervalMinutes * 60_000)));

  return (
    <>
      {outlookExpired && (
        <p className="agenda-outlook-notice" role="status">
          {t("outlookExpired")} <Link to="/account?tab=calendars">{t("outlookReconnect")}</Link>
        </p>
      )}
      {googleUnavailable.map((connection) => (
        <p className="agenda-outlook-notice" role="status" key={connection.connectionId}>
          {t("googleCalendarPartial", { account: connection.accountDisplayLabel ?? connection.accountEmail })}{" "}
          {connection.lastSuccessfulSyncUtc && t("calendarLastRefresh", {
            time: new Date(connection.lastSuccessfulSyncUtc).toLocaleString(i18n.language),
          })}{" "}
          <Link to="/account?tab=calendars">{t("calendarConnections")}</Link>
        </p>
      ))}
    </>
  );
}
