import { Link } from "react-router-dom";
import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../../api/request";

type Row = { entityId: string; room: string; kind: string };
type Group = { home: string; status: string; rows: Row[]; needsReview: number };
type Review = { expiresAt: string; appliedAt: string | null; canConfirm: boolean; homes: Group[] };

const root = "/api/home/classification-offers";

export function HomeClassificationReview({ requestId }: { requestId: string }) {
  const { t } = useTranslation("agents");
  const [review, setReview] = useState<Review>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<"stale" | "failed">();
  const url = `${root}/${encodeURIComponent(requestId)}`;

  useEffect(() => {
    const controller = new AbortController();
    void request<Review>(url, { signal: controller.signal }).then(value => {
      if (!controller.signal.aborted) setReview(value);
    }).catch(() => undefined);
    return () => controller.abort();
  }, [url]);

  async function confirm() {
    if (!review || busy) return;
    setBusy(true);
    setError(undefined);
    try {
      setReview(await request<Review>(`${url}/confirm`, { method: "POST" }));
    } catch (failure) {
      const status = (failure as { status?: number }).status;
      setError(status === 409 || status === 404 ? "stale" : "failed");
    } finally { setBusy(false); }
  }

  if (!review) return null;
  const count = review.homes.reduce((sum, home) => sum + home.rows.length, 0);
  return <section className="chat-home-offers" aria-label={t("homeClassification.title")}>
    <h3>{t("homeClassification.title")}</h3>
    {review.homes.map(home => <article key={home.home}>
      <strong>{home.home}</strong>
      <p>{t(`homeClassification.status.${home.status}`, { count: home.rows.length })}</p>
      {home.status === "AreaReviewRequired" && <Link to="/settings?tab=homes">{t("homeClassification.openConnections")}</Link>}
      {home.needsReview > 0 && <p>{t("homeClassification.needsReview", { count: home.needsReview })}</p>}
      {home.rows.length > 0 && <details>
        <summary>{t("homeClassification.details")}</summary>
        <ul>{home.rows.map(row => <li key={row.entityId}>
          <strong>{row.room}</strong>{" · "}{t(`homeClassification.kind.${row.kind}`, { defaultValue: row.kind })}{" · "}<code>{row.entityId}</code>
        </li>)}</ul>
      </details>}
    </article>)}
    {review.appliedAt ? <p role="status">{t("homeClassification.applied", { count })}</p>
      : review.canConfirm && <button type="button" disabled={busy || error === "stale"} onClick={() => { void confirm(); }}>
        {t(busy ? "homeClassification.saving" : "homeClassification.confirm", { count })}
      </button>}
    {error && <p role="alert">{t(`homeClassification.${error}`)}</p>}
  </section>;
}
