import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { externalCalendarApi } from "../../../api/externalCalendarApi";

/** Tells a person, in their own Agenda, that an Outlook account stopped updating and where to connect it again. */
export function OutlookExpiredNotice({ familyId, memberId }: { familyId: string; memberId: string }) {
  const { t } = useTranslation("agenda");
  const [expired, setExpired] = useState(false);

  useEffect(() => {
    let active = true;
    externalCalendarApi.listConnections(familyId, memberId)
      .then((connections) => { if (active) setExpired(connections.some((connection) => connection.status === "auth_expired")); })
      .catch(() => { if (active) setExpired(false); });
    return () => { active = false; };
  }, [familyId, memberId]);

  if (!expired) return null;
  return (
    <p className="agenda-outlook-notice" role="status">
      {t("outlookExpired")} <Link to="/account?tab=calendars">{t("outlookReconnect")}</Link>
    </p>
  );
}
