import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { externalCalendarApi } from "../../../api/externalCalendarApi";
import type { FamilyMemberResponse } from "../../../api/domusmindApi";
import { ConnectionStatusBadge } from "./ConnectionStatusBadge";

interface Props {
  familyId: string;
  currentMemberId: string;
  members: FamilyMemberResponse[];
}

export function HouseholdCalendarStatuses({ familyId, currentMemberId, members }: Props) {
  const { t } = useTranslation("settings");
  const [statuses, setStatuses] = useState<{ memberId: string; connectionStatus: string }[]>([]);

  useEffect(() => {
    let active = true;
    externalCalendarApi.listHouseholdStatuses(familyId)
      .then((result) => { if (active) setStatuses(result); })
      .catch(() => { if (active) setStatuses([]); });
    return () => { active = false; };
  }, [familyId]);

  const others = statuses.filter((item) => item.memberId !== currentMemberId);
  if (!others.length) return null;
  return <div>
    <h3>{t("connectedCalendars.householdStatus")}</h3>
    {others.map((item, index) => {
      const member = members.find((candidate) => candidate.memberId === item.memberId);
      if (!member) return null;
      return <p key={`${item.memberId}-${index}`}>
        {member.preferredName || member.name} <ConnectionStatusBadge status={item.connectionStatus} />
      </p>;
    })}
  </div>;
}
