import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { fetchArchivedSharedLists } from "../../../store/listsSlice";

interface ArchivedListsProps {
  activeListId: string | null;
  /** The look of the rows: the desktop pane or the phone sheet. */
  variant: "pane" | "sheet";
  onSelect: (listId: string) => void;
}

const ROWS = {
  pane: { row: "list-switcher-row", active: "list-switcher-row--active", name: "list-switcher-row-name" },
  sheet: { row: "lists-switcher-sheet__row", active: "is-active", name: "lists-switcher-sheet__name" },
};

/** The archived lists of the household, closed until a person asks for them. */
export function ArchivedLists({ activeListId, variant, onSelect }: ArchivedListsProps) {
  const { t } = useTranslation("lists");
  const dispatch = useAppDispatch();
  const familyId = useAppSelector((s) => s.household.family?.familyId);
  const lists = useAppSelector((s) => s.lists.archivedLists);
  const status = useAppSelector((s) => s.lists.archivedListsStatus);
  // Someone else can archive or restore the open list, so the archive is read again when that changes.
  const openListIsArchived = useAppSelector((s) => Boolean(s.lists.detail?.isArchived));
  const [open, setOpen] = useState(false);
  const classes = ROWS[variant];

  useEffect(() => {
    if (open && familyId) void dispatch(fetchArchivedSharedLists(familyId));
  }, [open, familyId, openListIsArchived, dispatch]);

  return (
    <section className="lists-archived">
      <button
        type="button"
        className="lists-section-toggle"
        aria-expanded={open}
        onClick={() => setOpen((o) => !o)}
      >
        <span aria-hidden="true">{open ? "▼" : "▶"}</span> {t("archivedLists")}
      </button>
      {open && lists.map((list) => (
        <button
          key={list.id}
          type="button"
          className={`${classes.row}${list.id === activeListId ? ` ${classes.active}` : ""}`}
          aria-current={list.id === activeListId ? "true" : undefined}
          onClick={() => onSelect(list.id)}
        >
          <span className={classes.name}>{list.name}</span>
        </button>
      ))}
      {open && status === "error" && <p className="error-msg" role="alert">{t("archivedListsError")}</p>}
      {open && status === "success" && lists.length === 0 && (
        <p className="list-switcher-empty">{t("noArchivedLists")}</p>
      )}
    </section>
  );
}
