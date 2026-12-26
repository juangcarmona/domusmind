import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { skillProposalsApi, type ProposalStatus, type SkillRollbackPoint } from "./skillProposalsApi";

export function SkillRollback({ skill }: { skill: string }) {
  const { t } = useTranslation("agents");
  const [receipt, setReceipt] = useState<{ id: string; action: "preview" | "rollback" }>();
  const [work, setWork] = useState<ProposalStatus>();
  const [sending, setSending] = useState(false);
  const [failed, setFailed] = useState(false);
  const pending = sending || (!!receipt && (!work || ["queued", "claimed"].includes(work.status)) && !failed);
  const point = receipt?.action === "preview" ? work?.rollback : undefined;

  useEffect(() => {
    if (!receipt) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout>;
    async function read(id: string) {
      try {
        const result = await skillProposalsApi.status(id, controller.signal);
        if (controller.signal.aborted) return;
        setWork(result);
        if (["queued", "claimed"].includes(result.status)) timer = setTimeout(() => { void read(id); }, 2000);
      } catch {
        if (!controller.signal.aborted) setFailed(true);
      }
    }
    void read(receipt.id);
    return () => { controller.abort(); clearTimeout(timer); };
  }, [receipt]);

  async function submit(target?: SkillRollbackPoint) {
    if (pending) return;
    setSending(true);
    setReceipt(undefined);
    setWork(undefined);
    setFailed(false);
    try {
      const { id } = target ? await skillProposalsApi.rollback(skill, target) : await skillProposalsApi.previewRollback(skill);
      setReceipt({ id, action: target ? "rollback" : "preview" });
    } catch { setFailed(true); }
    finally { setSending(false); }
  }

  return <div className="skill-review-actions">
    <button type="button" className="c-button c-button--ghost" disabled={pending} onClick={() => { void submit(); }}>
      {t("skills.findRollback")}
    </button>
    {pending && <p role="status">{t(receipt?.action === "rollback" ? "skills.decisionQueued" : "skills.loading")}</p>}
    {point && <div>
      <dl className="skill-review-meta">
        <dt>{t("skills.rollbackVersion", { number: point.number })}</dt><dd><code>{point.digest}</code></dd>
      </dl>
      <button type="button" className="c-button" onClick={() => { void submit(point); }}>{t("skills.rollback")}</button>
    </div>}
    {work?.outcome === "rollback_preview" && !point && <p role="status">{t("skills.noRollback")}</p>}
    {receipt?.action === "rollback" && work?.outcome === "applied" && <p role="status">{t("skills.rollbackApplied")}</p>}
    {failed && <p role="alert">{t("skills.rollbackFailed")}</p>}
    {work && !pending && !failed && !["applied", "rollback_preview"].includes(work.outcome ?? "") &&
      <p role="status">{t("skills.rollbackUnavailable")}</p>}
  </div>;
}
