import { useTranslation } from "react-i18next";
import { dayLabel } from "../../utils/dateUtils";
import { useAppSelector } from "../../../../store/hooks";
import type { WeeklyGridMember } from "../../types";
import { WeeklyGridCell } from "./WeeklyGridCell";
import { MemberAvatar } from "../../../settings/components/avatar/MemberAvatar";

interface WeeklyGridRowProps {
  member: WeeklyGridMember;
  today: string; // ISO date string
  /** Starts something new for a person, or for the household, on a day. */
  onAdd?: (date: string, memberId?: string) => void;
  onItemClick?: (type: "event" | "task" | "routine" | "list-item" | "meal", id: string, date?: string | null) => void;
}

export function WeeklyGridRow({ member, today, onAdd, onItemClick }: WeeklyGridRowProps) {
  const { t, i18n } = useTranslation("agenda");
  const householdMember = useAppSelector((s) =>
    s.household.members.find((m) => m.memberId === member.memberId),
  );
  const displayName = householdMember?.preferredName || member.name;

  return (
    <div className="wg-row">
      <div className="wg-member-label">
        <MemberAvatar
          initial={householdMember?.avatarInitial ?? displayName[0]?.toUpperCase() ?? "?"}
          avatarIconId={householdMember?.avatarIconId}
          avatarColorId={householdMember?.avatarColorId}
          size={24}
        />
        <span className="wg-member-name">{displayName}</span>
      </div>
      {member.cells.map((cell) => (
        <WeeklyGridCell
          key={cell.date}
          cell={cell}
          isToday={cell.date.slice(0, 10) === today}
          onAdd={onAdd && (() => onAdd(cell.date.slice(0, 10), member.memberId))}
          addLabel={t("addFor", { name: displayName, date: dayLabel(cell.date, i18n.language) })}
          onItemClick={onItemClick}
        />
      ))}
    </div>
  );
}
