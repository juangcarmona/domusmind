import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { useAppSelector } from "../../../../store/hooks";

/**
 * The list linked to a Plan: its name and how much of it is left. It opens the list.
 * The items stay in Lists; the Agenda never shows them as part of the Plan.
 */
export function PlanListCue({ planId }: { planId: string }) {
  const { t } = useTranslation("agenda");
  const navigate = useNavigate();
  const list = useAppSelector((state) =>
    state.lists.lists.find((candidate) => candidate.linkedEntityType === "CalendarEvent" && candidate.linkedEntityId === planId));
  if (!list) return null;

  return (
    <button
      type="button"
      className="wg-item-list-cue"
      aria-label={t("item.openLinkedList", { name: list.name, count: list.uncheckedCount })}
      onClick={(event) => {
        event.stopPropagation();
        navigate(`/lists/${list.id}`);
      }}
      onKeyDown={(event) => event.stopPropagation()}
    >
      {list.name} · {list.uncheckedCount}
    </button>
  );
}
