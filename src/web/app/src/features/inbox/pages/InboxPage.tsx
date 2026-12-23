import { useEffect, useState } from "react";
import { useAppSelector } from "../../../store/hooks";
import { inboxApi, type InboxItem } from "../../../api/inboxApi";
import "./InboxPage.css";

export function InboxPage() {
  const familyId = useAppSelector((s) => s.household.family?.familyId);
  return <main className="inbox-page">
    <h1>Notes archive</h1>
    {familyId && <ArchivedNotes key={familyId} familyId={familyId} />}
  </main>;
}

function ArchivedNotes({ familyId }: { familyId: string }) {
  const [items, setItems] = useState<InboxItem[]>();
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    let current = true;
    void inboxApi.list(familyId).then(notes => { if (current) setItems(notes); })
      .catch(() => { if (current) setFailed(true); });
    return () => { current = false; };
  }, [familyId]);

  if (failed) return <p role="alert">Could not load archived notes.</p>;
  if (!items) return <p role="status">Loading notes…</p>;
  if (!items.length) return <p>No archived notes.</p>;
  return <section aria-label="Archived notes" className="inbox-items">
    {items.map(item => <article className="inbox-item" key={item.inboxItemId} id={item.inboxItemId}>
      <p className="inbox-raw-note">{item.rawText}</p>
      <time dateTime={item.createdAtUtc}>{new Date(item.createdAtUtc).toLocaleString()}</time>
      {item.providerName && <small>{item.providerName} ({item.providerHosting}){item.providerFallbackOccurred ? " after fallback" : ""}</small>}
      {item.proposals.map(proposal => <div className="inbox-proposal" key={proposal.proposalId} id={proposal.proposalId}>
        <b>{proposal.title}</b><span>{proposal.status}</span>
        {proposal.unresolvedDetails && <p>{proposal.unresolvedDetails}</p>}
      </div>)}
    </article>)}
  </section>;
}
