import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { skillProposalsApi, type ProposalStatus, type SkillNotice, type SkillReview } from "./skillProposalsApi";

export function SkillVersionReview({ notice, refresh }: { notice: SkillNotice; refresh: () => void }) {
  const { t } = useTranslation("agents");
  const [open, setOpen] = useState(false);
  const [review, setReview] = useState<SkillReview>();
  const [loadFailed, setLoadFailed] = useState(false);
  const [confirmation, setConfirmation] = useState<"approve" | "reject">();
  const [decision, setDecision] = useState<"pending" | "queued" | "failed">();
  const [receipt, setReceipt] = useState<string>();
  const [work, setWork] = useState<ProposalStatus>();
  const [trackingFailed, setTrackingFailed] = useState(false);
  const { versionId, digest } = notice;

  useEffect(() => {
    if (!open) return;
    const controller = new AbortController();
    void skillProposalsApi.review(versionId, digest, controller.signal).then(result => {
      if (controller.signal.aborted) return;
      if (result.versionId !== versionId || result.digest !== digest) {
        setLoadFailed(true);
        return;
      }
      setReview(result);
      setLoadFailed(false);
    }).catch(() => { if (!controller.signal.aborted) setLoadFailed(true); });
    return () => controller.abort();
  }, [open, versionId, digest]);

  useEffect(() => {
    if (!receipt) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout>;
    async function read(id: string) {
      try {
        const response = await skillProposalsApi.status(id, controller.signal);
        if (controller.signal.aborted) return;
        setWork(response);
        setTrackingFailed(false);
        if (response.status === "queued" || response.status === "claimed") {
          timer = setTimeout(() => { void read(id); }, 2000);
        }
      } catch {
        if (!controller.signal.aborted) setTrackingFailed(true);
      }
    }
    void read(receipt);
    return () => { controller.abort(); clearTimeout(timer); };
  }, [receipt]);

  async function submit(verdict: "approve" | "reject") {
    if (!review || decision === "pending" || decision === "queued") return;
    setDecision("pending");
    try {
      const accepted = await skillProposalsApi.decide(review.versionId, review.digest, verdict);
      setReceipt(accepted.id);
      setDecision("queued");
      setConfirmation(undefined);
      refresh();
    } catch { setDecision("failed"); }
  }

  return <details className="skill-review" onToggle={event => {
    setOpen(event.currentTarget.open);
    if (!event.currentTarget.open) setConfirmation(undefined);
  }}>
    <summary>{t("skills.review")}</summary>
    {loadFailed ? <p role="status">{t("skills.reviewUnavailable")}</p> : !review ? <p role="status">{t("skills.loading")}</p> : <>
      <p>{review.summary}</p>
      <dl className="skill-review-meta">
        <div><dt>{t("skills.verifier")}</dt><dd>{review.verifierVersion}</dd></div>
        <div><dt>{t("skills.reviewedDigest")}</dt><dd><code>{review.digest}</code></dd></div>
      </dl>
      <pre className="skill-review-content" aria-label={t("skills.instructions")}>{review.content}</pre>
      <table className="skill-review-cases">
        <caption>{t("skills.cases")}</caption>
        <thead><tr><th scope="col">{t("skills.caseName")}</th><th scope="col">{t("skills.active")}</th>
          <th scope="col">{t("skills.proposed")}</th></tr></thead>
        <tbody>{review.cases.map(item => <tr key={item.id}>
          <th scope="row">{item.id}</th>
          <td>{t(item.activePassed ? "skills.casePassed" : "skills.caseFailed")}</td>
          <td>{t(item.proposedPassed ? "skills.casePassed" : "skills.caseFailed")}</td>
        </tr>)}</tbody>
      </table>
      {notice.kind === "skill_waiting" && (!review.state || review.state === "WAITING") && decision !== "queued" &&
        <div className="skill-review-actions">
          {confirmation ? <>
            <button type="button" className="c-button" disabled={decision === "pending"}
              onClick={() => { void submit(confirmation); }}>
              {t(confirmation === "approve" ? "skills.confirmApproval" : "skills.confirmRejection")}
            </button>
            <button type="button" className="c-button c-button--ghost" disabled={decision === "pending"}
              onClick={() => setConfirmation(undefined)}>{t("skills.cancelDecision")}</button>
          </> : <>
            <button type="button" className="c-button" disabled={!review.allPass} onClick={() => setConfirmation("approve")}>
              {t("skills.approve")}
            </button>
            <button type="button" className="c-button c-button--ghost" onClick={() => setConfirmation("reject")}>
              {t("skills.reject")}
            </button>
          </>}
        </div>}
      {decision === "queued" && <p role="status">{t(trackingFailed ? "skills.decisionTrackingFailed"
        : work?.outcome === "applied" ? "skills.decisionApplied"
        : work && !["queued", "claimed"].includes(work.status) ? "skills.decisionNotApplied"
        : "skills.decisionQueued")}</p>}
      {decision === "failed" && <p role="alert">{t("skills.decisionFailed")}</p>}
    </>}
  </details>;
}
