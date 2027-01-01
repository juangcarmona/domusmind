import { useAppDispatch } from "../../../store/hooks";
import { fetchMembers } from "../../../store/householdThunks";
import { useId, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../../api/request";

export function OidcAccessInvitation({ familyId, memberId, initialEmail, isManager, pending }: {
  familyId: string; memberId: string; initialEmail?: string | null;
  isManager: boolean; pending: boolean;
}) {
  const { t } = useTranslation("auth");
  const inputId = useId();
  const dispatch = useAppDispatch();
  const [email, setEmail] = useState(initialEmail ?? "");
  const [link, setLink] = useState("");
  const [message, setMessage] = useState("");
  const [saving, setSaving] = useState(false);
  const path = `/api/families/${familyId}/members/${memberId}/access-invitation`;
  async function invite(e: FormEvent) {
    e.preventDefault();
    setSaving(true); setMessage(""); setLink("");
    try {
      const result = await request<{ path: string }>(path, { method: "PUT", body: JSON.stringify({ email }) });
      setLink(window.location.origin + result.path);
      await dispatch(fetchMembers(familyId));
    } catch (error) { setMessage((error as { message?: string }).message ?? t("invitationRejected")); }
    finally { setSaving(false); }
  }
  async function revoke() {
    setSaving(true); setMessage("");
    try { await request(path, { method: "DELETE" }); setLink(""); setMessage(t("invitationRevoked")); await dispatch(fetchMembers(familyId)); }
    catch { setMessage(t("invitationRejected")); }
    finally { setSaving(false); }
  }
  return <section style={{ width: "100%" }}>
    <h3>{t("householdAccess")}</h3>
    <p>{t("invitationManagerHint")}</p>
    <form onSubmit={invite}>
      <label htmlFor={inputId}>{t("email")}</label>
      <input id={inputId} className="form-control" type="email" value={email} required readOnly={pending}
        onChange={e => setEmail(e.target.value)} />
      <div className="modal-footer">
        <button className="btn" disabled={saving}>{t("createInvitation")}</button>
        {pending && !isManager && <button type="button" className="btn btn-ghost" disabled={saving} onClick={revoke}>{t("revokeInvitation")}</button>}
      </div>
    </form>
    {link && <><label htmlFor={`${inputId}-link`}>{t("invitationLink")}</label>
      <input id={`${inputId}-link`} className="form-control" value={link} readOnly onFocus={e => e.target.select()} />
      <button className="btn btn-ghost" onClick={async () => {
        try { await navigator.clipboard.writeText(link); setMessage(t("invitationCopied")); }
        catch { setMessage(t("copyManually")); }
      }}>{t("copyInvitation")}</button></>}
    {message && <p role="status">{message}</p>}
  </section>;
}
