import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { homeReferencesApi, type HomeReference } from "./homeReferencesApi";

export function RememberedHomeReferences() {
  const { t, i18n } = useTranslation("agents");
  const [references, setReferences] = useState<HomeReference[]>();
  const [listFailed, setListFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [pending, setPending] = useState<string>();
  const [removalFailed, setRemovalFailed] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    void homeReferencesApi.list(controller.signal)
      .then(items => { if (!controller.signal.aborted) setReferences(items); })
      .catch(() => { if (!controller.signal.aborted) setListFailed(true); });
    return () => controller.abort();
  }, [attempt]);

  async function remove(id: string) {
    if (pending) return;
    setPending(id);
    setRemovalFailed(false);
    try {
      await homeReferencesApi.remove(id);
      setReferences(items => items?.filter(item => item.id !== id));
    } catch (error) {
      if ((error as { status?: number }).status === 404) {
        setReferences(items => items?.filter(item => item.id !== id));
      } else {
        setRemovalFailed(true);
      }
    } finally {
      setPending(undefined);
    }
  }

  return <section className="chats-conversation remembered-home-references" id="remembered-home-references"
    aria-labelledby="remembered-home-references-title">
    <header>
      <h2 id="remembered-home-references-title">{t("homeReferences.title")}</h2>
      <p>{t("homeReferences.scope")}</p>
    </header>
    <div className="remembered-home-reference-items">
      {listFailed ? <div role="alert">
        <p>{t("homeReferences.loadFailed")}</p>
        <button type="button" className="chats-secondary"
          onClick={() => { setListFailed(false); setAttempt(value => value + 1); }}>{t("conversation.retry")}</button>
      </div> : !references ? <p role="status">{t("homeReferences.loading")}</p>
        : references.length === 0 ? <p role="status">{t("homeReferences.empty")}</p>
          : <ul>
            {references.map(fact => <li key={fact.id}>
              <div>
                <strong>{fact.home ? t("homeReferences.boiler", { home: fact.home }) : t("homeReferences.unavailable")}</strong>
                <time dateTime={fact.confirmedAt}>{t("homeReferences.confirmed", {
                  date: new Intl.DateTimeFormat(i18n.resolvedLanguage, { dateStyle: "medium" }).format(new Date(fact.confirmedAt)),
                })}</time>
              </div>
              <button type="button" className="chats-secondary" disabled={!!pending}
                onClick={() => { void remove(fact.id); }}>{t("homeReferences.forget")}</button>
            </li>)}
          </ul>}
      {removalFailed && <p role="alert">{t("homeReferences.removeFailed")}</p>}
    </div>
  </section>;
}
