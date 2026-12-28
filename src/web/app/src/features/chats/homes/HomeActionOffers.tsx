import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../../api/request";

type HomeOffer = { code: string; description: string; expiresAt: string };
type HomeResult = {
  status: "Done" | "ResultUnknown" | "NotSent" | "AlreadyUsed" | "Cancelled";
  description: string | null;
  reportedValue: string | null;
  reportedAt: string | null;
};

const root = "/api/home/action-offers";

export function HomeActionOffers({ responseRevision }: { responseRevision: number }) {
  const { t, i18n } = useTranslation("agents");
  const [offers, setOffers] = useState<HomeOffer[]>([]);
  const [selected, setSelected] = useState<string>();
  const [working, setWorking] = useState(false);
  const [unconfirmed, setUnconfirmed] = useState(false);
  const [result, setResult] = useState<HomeResult>();
  const [reload, setReload] = useState(0);
  const attempted = useRef(new Set<string>());

  useEffect(() => {
    const controller = new AbortController();
    void request<HomeOffer[]>(root + "/", { signal: controller.signal }).then(items => {
      if (!controller.signal.aborted) setOffers(items.filter(offer => !attempted.current.has(offer.code)));
    }).catch(() => { if (!controller.signal.aborted) setOffers([]); });
    return () => controller.abort();
  }, [reload, responseRevision]);

  async function complete(code: string, operation: "confirm" | "cancel") {
    if (working) return;
    setWorking(true);
    setResult(undefined);
    setUnconfirmed(false);
    try {
      setResult(await request<HomeResult>(`${root}/${encodeURIComponent(code)}/${operation}`, { method: "POST" }));
    } catch { setUnconfirmed(true); }
    finally {
      setOffers(current => current.filter(offer => offer.code !== code));
      setSelected(undefined);
      setWorking(false);
      if (operation === "confirm") attempted.current.add(code);
      else setReload(value => value + 1);
    }
  }

  if (offers.length === 0 && !result && !unconfirmed) return null;
  return <section className="chat-home-offers" aria-labelledby="chat-home-offers-title">
    <h3 id="chat-home-offers-title">{t("homeActions.title")}</h3>
    {offers.map(offer => <article key={offer.code}>
      <p>{offer.description}</p>
      <time dateTime={offer.expiresAt}>{t("homeActions.expires", {
        date: new Date(offer.expiresAt).toLocaleString(i18n.resolvedLanguage),
      })}</time>
      <div>
        {selected === offer.code ? <>
          <button type="button" disabled={working} onClick={() => { void complete(offer.code, "confirm"); }}>
            {t("homeActions.confirm")}
          </button>
          <button type="button" className="chats-secondary" disabled={working}
            onClick={() => { void complete(offer.code, "cancel"); }}>
            {t("homeActions.cancelOffer")}
          </button>
        </> : <button type="button" className="chats-secondary" disabled={working}
          onClick={() => setSelected(offer.code)}>{t("homeActions.review")}</button>}
      </div>
    </article>)}
    {result && <p role="status">{t(`homeActions.results.${result.status}`, { defaultValue: t("homeActions.unconfirmed") })}
      {result.reportedValue && result.reportedAt ? ` · ${result.reportedValue} · ${new Date(result.reportedAt).toLocaleString(i18n.resolvedLanguage)}` : ""}
    </p>}
    {unconfirmed && <p role="alert">{t("homeActions.unconfirmed")}</p>}
  </section>;
}
