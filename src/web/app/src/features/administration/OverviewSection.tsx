import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { OverviewItem } from "./overview";
import { useOverview, type OverviewSource } from "./useOverview";

/** What waits for the operator and what needs attention. It only links: each section decides and confirms. */
export function OverviewSection({ sources }: { sources: readonly OverviewSource[] }) {
  const { t } = useTranslation("nav");
  const overview = useOverview(sources);
  if (!overview) return <p role="status">{t("administrationLoading")}</p>;
  const { waiting, attention, unread } = overview;

  return <div className="administration-overview">
    {unread.length > 0 && <p role="alert">{t("overview.unread", { sources: unread.map(name => t(name)).join(", ") })}</p>}
    {!waiting.length && !attention.length && !unread.length && <p>{t("overview.nothing")}</p>}
    {waiting.length > 0 && <Items title={t("overview.waiting")} items={waiting} />}
    {attention.length > 0 && <Items title={t("overview.attention")} items={attention} />}
  </div>;
}

function Items({ title, items }: { title: string; items: readonly OverviewItem[] }) {
  const { t, i18n } = useTranslation("nav");
  const { t: tAgents } = useTranslation("agents");
  const subject = (item: OverviewItem) => item.job ? tAgents(`jobs.${item.job}`, { defaultValue: item.job })
    : item.skill ? tAgents(`catalog.${item.skill}.name`, { defaultValue: item.skill }) : item.subject;
  const detail = (item: OverviewItem) => item.job && item.detail
    ? new Date(item.detail).toLocaleString(i18n.resolvedLanguage, { dateStyle: "short", timeStyle: "short" }) : item.detail;

  return <section aria-label={title}>
    <h2>{title}</h2>
    <ul>
      {items.map(item => <li key={`${item.kind}:${item.key}`}>
        <Link to={item.to}>{subject(item)}</Link>
        <span>{[t(`overview.kinds.${item.kind}`), detail(item)].filter(Boolean).join(" · ")}</span>
      </li>)}
    </ul>
  </section>;
}
