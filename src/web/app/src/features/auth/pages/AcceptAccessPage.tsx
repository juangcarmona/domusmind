import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../../api/request";
import { HouseholdLogo } from "../../../components/HouseholdLogo";

export function AcceptAccessPage() {
  const { t } = useTranslation("auth");
  const [token] = useState(() => {
    const incoming = window.location.hash.slice(1);
    if (incoming) sessionStorage.setItem("domusmind.invitation", incoming);
    window.history.replaceState(null, "", "/access");
    return sessionStorage.getItem("domusmind.invitation") ?? "";
  });
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  async function accept(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError("");
    try {
      await request("/api/access/accept", { method: "POST", body: JSON.stringify({ token }) });
      sessionStorage.removeItem("domusmind.invitation");
      window.location.assign("/");
    } catch (e) {
      if ((e as { status?: number }).status === 401) window.location.assign("/api/session/login");
      else setError(t("invitationRejected"));
    } finally { setSaving(false); }
  }

  return <main className="auth-wrap"><div className="auth-card">
    <div className="auth-logo"><HouseholdLogo size={40} /></div>
    <h1>{t("householdAccess")}</h1>
    <p>{token ? t("acceptInvitationHint") : t("invitationRequired")}</p>
    {error && <p className="error-msg" role="alert">{error}</p>}
    {token && <form onSubmit={accept}><button className="btn auth-submit" disabled={saving}>
      {saving ? t("signingIn") : t("acceptInvitation")}</button></form>}
    <a className="btn btn-ghost" href="/api/session/login?switchAccount=true">{t("switchAccount")}</a>
  </div></main>;
}
