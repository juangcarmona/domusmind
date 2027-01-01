import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { request } from "../../../api/request";

export const GMAIL_CALLBACK_PATH = "/settings/oauth/gmail/callback";
const connectionsPath = "/api/personal/gmail/connections";
const redirectUri = () => window.location.origin + GMAIL_CALLBACK_PATH;

interface Mailbox {
  connectionId: string;
  address: string;
}

export function GmailConnectionsSection() {
  const { t } = useTranslation("settings");
  const navigate = useNavigate();
  const [mailboxes, setMailboxes] = useState<Mailbox[]>([]);
  const [pending, setPending] = useState(true);
  const [failed, setFailed] = useState(false);
  const callback = useRef<Promise<Mailbox> | null>(null);

  useEffect(() => {
    let current = true;
    if (window.location.pathname === GMAIL_CALLBACK_PATH && !callback.current) {
      const params = new URLSearchParams(window.location.search);
      const authorizationCode = params.get("code");
      const state = params.get("state");
      void navigate(GMAIL_CALLBACK_PATH, { replace: true });
      callback.current = authorizationCode && state
        ? request<Mailbox>(connectionsPath, {
          method: "POST",
          body: JSON.stringify({ authorizationCode, state, redirectUri: redirectUri() }),
        })
        : Promise.reject(new Error("Missing Gmail consent"));
    }

    async function load() {
      try {
        try {
          await callback.current;
        } catch {
          if (current) setFailed(true);
        }
        const result = await request<Mailbox[]>(connectionsPath);
        if (current) setMailboxes(result);
      } catch {
        if (current) setFailed(true);
      } finally {
        if (current) setPending(false);
      }
    }

    void load();
    return () => { current = false; };
  }, [navigate]);

  async function connect() {
    setFailed(false);
    setPending(true);
    try {
      const { authorizationUrl } = await request<{ authorizationUrl: string }>(
        connectionsPath + "/auth-url?" + new URLSearchParams({ redirectUri: redirectUri() }),
      );
      window.location.assign(authorizationUrl);
    } catch {
      setFailed(true);
      setPending(false);
    }
  }

  async function disconnect(mailbox: Mailbox) {
    if (!window.confirm(t("gmail.disconnectConfirm", { address: mailbox.address }))) return;
    setFailed(false);
    setPending(true);
    try {
      await request<void>(connectionsPath + "/" + mailbox.connectionId, { method: "DELETE" });
      setMailboxes(current => current.filter(item => item.connectionId !== mailbox.connectionId));
    } catch {
      setFailed(true);
    } finally {
      setPending(false);
    }
  }

  return (
    <section className="settings-section" aria-busy={pending}>
      <h2 className="settings-section-title">{t("gmail.title")}</h2>
      <p className="settings-description">{t("gmail.description")}</p>
      <p className="settings-description">
        {t("gmail.permissionNotice")}{" "}
        <a href="https://myaccount.google.com/connections" target="_blank" rel="noopener noreferrer">
          {t("gmail.googleAccountAccess")}
        </a>
      </p>
      {failed && <p className="form-error" role="alert">{t("gmail.error")}</p>}
      <div className="calendar-connections-list">
        {mailboxes.map(mailbox => (
          <div className="calendar-connection-card" key={mailbox.connectionId}>
            <div className="calendar-connection-header">
              <span>{mailbox.address}</span>
              <button className="btn btn-danger btn-sm" type="button" disabled={pending}
                onClick={() => void disconnect(mailbox)}>
                {t("gmail.disconnect")}
              </button>
            </div>
          </div>
        ))}
      </div>
      <button className="btn btn-primary" type="button" disabled={pending} onClick={() => void connect()}>
        {t("gmail.connect")}
      </button>
    </section>
  );
}
