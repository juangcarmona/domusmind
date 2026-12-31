import { Link } from "react-router-dom";
import { useEffect, useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../../api/request";
import "./home-classification-review.css";

type Row = { entityId: string; room: string; kind: string };
type Group = { home: string; status: string; rows: Row[]; needsReview: number };
type Review = { expiresAt: string; appliedAt: string | null; canConfirm: boolean; homes: Group[] };

const root = "/api/home/classification-offers";

export function HomeClassificationReview({ requestId }: { requestId: string }) {
  const { t, i18n } = useTranslation("agents");
  const heading = useId();
  const [review, setReview] = useState<Review>();
  const [busy, setBusy] = useState(false);
  const [elapsedDeadline, setElapsedDeadline] = useState<string>();
  const [error, setError] = useState<"stale" | "failed">();
  const url = `${root}/${encodeURIComponent(requestId)}`;

  useEffect(() => {
    const controller = new AbortController();
    void request<Review>(url, { signal: controller.signal }).then(value => {
      if (!controller.signal.aborted) setReview(value);
    }).catch(() => undefined);
    return () => controller.abort();
  }, [url]);

  const deadline = review?.canConfirm ? review.expiresAt : undefined;
  const expired = deadline !== undefined && deadline === elapsedDeadline;

  useEffect(() => {
    if (!deadline) return;
    const timeout = window.setTimeout(() => setElapsedDeadline(deadline), Math.max(0, Date.parse(deadline) - Date.now()));
    return () => window.clearTimeout(timeout);
  }, [deadline]);

  async function confirm() {
    if (!review?.canConfirm || busy || expired || error === "stale") return;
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
  const date = review.appliedAt ?? review.expiresAt;
  const displayTime = new Intl.DateTimeFormat(i18n.resolvedLanguage, { dateStyle: "medium", timeStyle: "short" }).format(new Date(date));

  return <section className="home-classification-review" aria-labelledby={heading}>
    <header className="home-classification-review__header">
      <h3 id={heading}>{t("homeClassification.title")}</h3>
      {count > 0 && <span>{t("homeClassification.batchCount", { count })}</span>}
    </header>
    <div className="home-classification-review__homes">
      {review.homes.map(home => <ClassificationHome key={home.home} home={home} />)}
    </div>
    {(review.appliedAt || review.canConfirm) && <footer className="home-classification-review__footer">
      {review.appliedAt ? <>
        <p className="home-classification-review__applied" role="status">{t("homeClassification.applied", { count })}</p>
        <time dateTime={date}>{t("homeClassification.appliedAt", { date: displayTime })}</time>
      </> : <>
        <time dateTime={date}>{t("homeClassification.expiresAt", { date: displayTime })}</time>
        <button type="button" disabled={busy || expired || error === "stale"} onClick={() => { void confirm(); }}>
          {t(busy ? "homeClassification.saving" : "homeClassification.confirm", { count })}
        </button>
      </>}
    </footer>}
    {(error || expired) && <p className="home-classification-review__error" role="alert">
      {t(`homeClassification.${expired ? "expired" : error}`)}
    </p>}
  </section>;
}

function ClassificationHome({ home }: { home: Group }) {
  const { t } = useTranslation("agents");
  const rooms = new Map<string, Row[]>();
  for (const row of home.rows) {
    const room = rooms.get(row.room);
    if (room) room.push(row);
    else rooms.set(row.room, [row]);
  }

  return <article className="home-classification-review__home">
    <h4>{home.home}</h4>
    <p>{t(`homeClassification.status.${home.status}`, { count: home.rows.length })}</p>
    {home.status === "AreaReviewRequired" && <Link to="/administration/connections">{t("homeClassification.openConnections")}</Link>}
    {home.needsReview > 0 && <p className="home-classification-review__secondary">
      {t("homeClassification.needsReview", { count: home.needsReview })}
    </p>}
    {home.rows.length > 0 && <details>
      <summary>{t("homeClassification.details")}</summary>
      {[...rooms].map(([room, rows]) => <section key={room} className="home-classification-review__room">
        <h5>{room}</h5>
        <ul>{rows.map(row => <li key={row.entityId}>
          <code>{row.entityId}</code>
          <span>{t(`homeClassification.kind.${row.kind}`, { defaultValue: row.kind })}</span>
        </li>)}</ul>
      </section>)}
    </details>}
  </article>;
}
