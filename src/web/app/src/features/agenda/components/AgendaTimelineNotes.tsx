import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { calendarApi } from "../../../api/calendarApi";
import type { FamilyTimelineNoteItem } from "../../../api/types/calendarTypes";

export function AgendaTimelineNotes({ familyId, date, editable }: { familyId: string; date: string; editable: boolean }) {
  const { t } = useTranslation("agenda");
  const [notes, setNotes] = useState<FamilyTimelineNoteItem[]>([]);
  const [revision, setRevision] = useState(0);
  const [unavailable, setUnavailable] = useState(false);
  const [open, setOpen] = useState(false);
  const [text, setText] = useState("");
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  const field = useRef<HTMLTextAreaElement>(null);
  const addButton = useRef<HTMLButtonElement>(null);
  const restoreFocus = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    void calendarApi.getEvents(familyId, date, date, controller.signal).then(result => {
      if (controller.signal.aborted) return;
      setNotes(result.notes ?? []);
      setUnavailable(false);
    }).catch(() => {
      if (!controller.signal.aborted) setUnavailable(true);
    });
    return () => controller.abort();
  }, [date, familyId, revision]);

  useEffect(() => {
    if (open && editable) {
      field.current?.focus();
    } else if (restoreFocus.current) {
      addButton.current?.focus();
      restoreFocus.current = false;
    }
  }, [open, editable]);

  function close() {
    restoreFocus.current = true;
    setOpen(false);
    setFailed(false);
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !text.trim()) return;
    setBusy(true);
    setFailed(false);
    try {
      const note = await calendarApi.addTimelineNote(familyId, date, text.trim());
      setNotes(current => [...current.filter(item => item.timelineNoteId !== note.timelineNoteId), note]);
      setRevision(value => value + 1);
      setText("");
      close();
    } catch { setFailed(true); }
    finally { setBusy(false); }
  }

  if (!editable && notes.length === 0 && !unavailable) return null;

  return <section className="agenda-timeline-notes" aria-labelledby="agenda-timeline-notes-title">
    <div className="agenda-timeline-notes-header">
      <h2 id="agenda-timeline-notes-title">{t("timelineNotes.title")}</h2>
      {editable && !open && <button className="c-button c-button--ghost" type="button" ref={addButton} onClick={() => setOpen(true)}>
        {t("timelineNotes.add")}
      </button>}
    </div>
    {notes.map(note => <p key={note.timelineNoteId}>{note.text}</p>)}
    {unavailable && <div role="alert">
      {t("timelineNotes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={() => setRevision(value => value + 1)}>
        {t("timelineNotes.retry")}
      </button>
    </div>}
    {editable && open && <form onSubmit={event => { void save(event); }}>
      <label htmlFor="agenda-timeline-note">{t("timelineNotes.text")}</label>
      <textarea id="agenda-timeline-note" ref={field} value={text} onChange={event => setText(event.target.value)} rows={3}
        maxLength={4000} required disabled={busy} />
      <div className="agenda-timeline-notes-actions">
        <button className="c-button" type="submit" disabled={busy || !text.trim()}>{t("timelineNotes.save")}</button>
        <button className="c-button c-button--ghost" type="button" disabled={busy} onClick={close}>{t("timelineNotes.cancel")}</button>
      </div>
      {failed && <p role="alert">{t("timelineNotes.saveFailed")}</p>}
    </form>}
  </section>;
}
