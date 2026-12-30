import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { externalCalendarApi, type ExternalCalendarConnectionSummary } from "../../../api/externalCalendarApi";

export function CalendarRefreshNotice({ familyId, memberId }: { familyId: string; memberId: string }) {
  const { t, i18n } = useTranslation("agenda");
  const [connections, setConnections] = useState<ExternalCalendarConnectionSummary[]>([]);

  useEffect(() => {
    let active = true;
    externalCalendarApi.listConnections(familyId, memberId)
      .then((result) => { if (active) setConnections(result); })
      .catch(() => { if (active) setConnections([]); });
    return () => { active = false; };
  }, [familyId, memberId]);

  const outlookExpired = connections.some((connection) =>
    connection.provider === "microsoft" && connection.status === "auth_expired");
  const googleUnavailable = connections.filter((connection) =>
    connection.provider === "google" && connection.selectedCalendarCount > 0 &&
    (["auth_expired", "failed", "partial_failure"].includes(connection.status) ||
      !connection.lastSuccessfulSyncUtc ||
      (connection.scheduledRefreshEnabled && connection.status !== "syncing" &&
        Date.now() - Date.parse(connection.lastSuccessfulSyncUtc) > connection.scheduledRefreshIntervalMinutes * 60_000)));

  return (
    <>
      {outlookExpired && (
        <p className="agenda-outlook-notice" role="status">
          {t("outlookExpired")} <Link to="/settings">{t("outlookReconnect")}</Link>
        </p>
      )}
      {googleUnavailable.map((connection) => (
        <p className="agenda-outlook-notice" role="status" key={connection.connectionId}>
          {t("googleCalendarPartial", { account: connection.accountDisplayLabel ?? connection.accountEmail })}{" "}
          {connection.lastSuccessfulSyncUtc && t("calendarLastRefresh", {
            time: new Date(connection.lastSuccessfulSyncUtc).toLocaleString(i18n.language),
          })}{" "}
          <Link to="/settings">{t("calendarConnections")}</Link>
        </p>
      ))}
    </>
  );
}
