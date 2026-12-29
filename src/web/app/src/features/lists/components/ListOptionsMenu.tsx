import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { IconOptions } from "./ListsIcons";

interface ListOptionsMenuProps {
  deleting?: boolean;
  onRename?: () => void;
  onArchive?: () => void;
  onDelete?: () => void;
}

/** The options of the open list. It shows only the actions that it receives, with delete apart from the rest. */
export function ListOptionsMenu({ deleting = false, onRename, onArchive, onDelete }: ListOptionsMenuProps) {
  const { t } = useTranslation("lists");
  const [open, setOpen] = useState(false);
  const menuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    function handleClickOutside(e: MouseEvent) {
      if (menuRef.current && !menuRef.current.contains(e.target as Node)) setOpen(false);
    }
    document.addEventListener("mousedown", handleClickOutside);
    return () => document.removeEventListener("mousedown", handleClickOutside);
  }, [open]);

  function choose(action: () => void) {
    setOpen(false);
    action();
  }

  return (
    <div className="lists-options-menu" ref={menuRef}>
      <button
        type="button"
        className={`lists-icon-btn${open ? " is-active" : ""}`}
        onClick={() => setOpen((o) => !o)}
        aria-expanded={open}
        aria-label={t("listOptions")}
        title={t("listOptions")}
      >
        <IconOptions />
      </button>
      {open && (
        <div className="lists-options-dropdown">
          {onRename && (
            <button type="button" className="lists-options-item" onClick={() => choose(onRename)}>
              {t("renameList")}
            </button>
          )}
          {onArchive && (
            <button type="button" className="lists-options-item" onClick={() => choose(onArchive)}>
              {t("archiveList")}
            </button>
          )}
          {onDelete && (onRename || onArchive) && <div className="lists-options-divider" />}
          {onDelete && (
            <button
              type="button"
              className="lists-options-item lists-options-item--danger"
              onClick={() => choose(onDelete)}
              disabled={deleting}
            >
              {deleting ? t("deletingList") : t("deleteList")}
            </button>
          )}
        </div>
      )}
    </div>
  );
}
