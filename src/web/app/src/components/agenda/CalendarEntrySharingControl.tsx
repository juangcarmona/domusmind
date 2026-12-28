import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { externalCalendarApi, type CalendarEntrySharing } from "../../api/externalCalendarApi";
import { CalendarSharingEditor } from "./CalendarSharingEditor";

interface Props {
  familyId: string;
  memberId: string;
  entryId: string;
  onSaved: () => Promise<void>;
}

export function CalendarEntrySharingControl({ familyId, memberId, entryId, onSaved }: Props) {
  const { t } = useTranslation("agenda");
  const [sharing, setSharing] = useState<CalendarEntrySharing | null>(null);
  const [error, setError] = useState(false);

  useEffect(() => {
    let active = true;
    externalCalendarApi.getEntrySharing(familyId, memberId, entryId)
      .then((value) => { if (active) setSharing(value); })
      .catch(() => { if (active) setError(true); });
    return () => { active = false; };
  }, [familyId, memberId, entryId]);

  if (error) return <p role="alert">{t("sharing.loadError", "Could not load event visibility.")}</p>;
  if (!sharing) return null;

  return (
    <CalendarSharingEditor
      initial={sharing}
      allowInherit
      onSave={async (choice) => {
        await externalCalendarApi.setEntrySharing(familyId, memberId, sharing.connectionId, entryId, choice);
        await onSaved();
      }}
    />
  );
}
