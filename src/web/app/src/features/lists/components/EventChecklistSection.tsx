import { useState, useEffect, useCallback, type KeyboardEvent } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { useAppDispatch } from "../../../store/hooks";
import { unlinkSharedList } from "../../../store/listsSlice";
import { listsApi } from "../../../api/listsApi";
import type { GetSharedListByLinkedEntityResponse } from "../../../api/types/listTypes";
import { AttachChecklistSelector } from "./AttachChecklistSelector";

interface EventChecklistSectionProps {
  eventId: string;
  familyId: string;
}

export function EventChecklistSection({ eventId, familyId }: EventChecklistSectionProps) {
  const { t } = useTranslation("lists");
  const navigate = useNavigate();
  const dispatch = useAppDispatch();

  const [linked, setLinked] = useState<GetSharedListByLinkedEntityResponse | null>(null);
  const [loadingLinked, setLoadingLinked] = useState(true);
  const [lookupFailed, setLookupFailed] = useState(false);
  const [creating, setCreating] = useState(false);
  const [unlinking, setUnlinking] = useState(false);
  const [showAttach, setShowAttach] = useState(false);
  const [showNameInput, setShowNameInput] = useState(false);
  const [newListName, setNewListName] = useState("");
  const [error, setError] = useState<string | null>(null);

  const loadLinked = useCallback(async () => {
    setLoadingLinked(true);
    setLookupFailed(false);
    setError(null);
    try {
      const result = await listsApi.getSharedListByLinkedEntity("CalendarEvent", eventId);
      setLinked(result);
    } catch (err) {
      setLinked(null);
      setLookupFailed((err as { status?: number }).status !== 404);
    } finally {
      setLoadingLinked(false);
    }
  }, [eventId]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    loadLinked();
  }, [loadLinked]);

  async function handleCreate(name?: string) {
    setCreating(true);
    setError(null);
    try {
      const result = await listsApi.createLinkedSharedListForEvent(eventId, {
        familyId,
        name: name?.trim() || undefined,
      });
      navigate(`/lists/${result.listId}`);
    } catch (err) {
      setError((err as { message?: string }).message ?? t("checklistError"));
      setCreating(false);
    }
  }

  function handleNameKey(e: KeyboardEvent<HTMLInputElement>) {
    if (e.key === "Enter") { e.preventDefault(); handleCreate(newListName); }
    else if (e.key === "Escape") { e.preventDefault(); setShowNameInput(false); setNewListName(""); }
  }

  async function handleUnlink(listId: string) {
    setUnlinking(true);
    setError(null);
    const result = await dispatch(unlinkSharedList(listId));
    setUnlinking(false);
    if (unlinkSharedList.fulfilled.match(result)) {
      await loadLinked();
    } else {
      setError((result.payload as string) ?? t("checklistError"));
    }
  }

  function handleAttached() {
    setShowAttach(false);
    loadLinked();
  }

  if (loadingLinked) return null;
  if (lookupFailed) return <p role="alert" className="error-msg">{t("checklistError")}</p>;

  return (
    <div className="form-group">
      <label>{t("checklistSection")}</label>

      {linked ? [linked, ...(linked.additionalLists ?? [])].map((list) => (
        <div key={list.listId} style={{ display: "flex", alignItems: "center", gap: "0.75rem", flexWrap: "wrap" }}>
          <span>{list.name}</span>
          <button
            type="button"
            className="btn btn-ghost"
            onClick={() => navigate(`/lists/${list.listId}`)}
          >
            {t("openChecklist")}
          </button>
          <button
            type="button"
            className="btn btn-ghost"
            onClick={() => handleUnlink(list.listId)}
            disabled={unlinking}
          >
            {unlinking ? "…" : t("unlinkChecklist")}
          </button>
        </div>
      )) : showAttach ? (
        <AttachChecklistSelector
          eventId={eventId}
          onAttached={handleAttached}
          onCancel={() => setShowAttach(false)}
        />
      ) : showNameInput ? (
        <div style={{ display: "flex", gap: "0.5rem", alignItems: "center", flexWrap: "wrap" }}>
          <input
            type="text"
            className="shared-list-add-input"
            placeholder={t("createChecklistName")}
            value={newListName}
            onChange={(e) => setNewListName(e.target.value)}
            onKeyDown={handleNameKey}
            autoFocus
            aria-label={t("createChecklistName")}
            style={{ flex: "1", minWidth: "12rem" }}
          />
          <button
            type="button"
            className="btn btn-ghost btn-sm"
            onClick={() => handleCreate(newListName)}
            disabled={creating}
          >
            {creating ? t("checklistCreating") : t("createChecklist")}
          </button>
          <button
            type="button"
            className="btn btn-ghost btn-sm"
            onClick={() => { setShowNameInput(false); setNewListName(""); }}
          >
            {t("cancel")}
          </button>
        </div>
      ) : (
        <>
          <div style={{ display: "flex", gap: "0.5rem", flexWrap: "wrap" }}>
            <button
              type="button"
              className="btn btn-ghost"
              onClick={() => setShowNameInput(true)}
              disabled={creating}
            >
              {t("createChecklist")}
            </button>
            <button
              type="button"
              className="btn btn-ghost"
              onClick={() => setShowAttach(true)}
            >
              {t("attachChecklist")}
            </button>
          </div>
          {error && <p className="error-msg">{error}</p>}
        </>
      )}

      {linked && error && <p className="error-msg">{error}</p>}
    </div>
  );
}
