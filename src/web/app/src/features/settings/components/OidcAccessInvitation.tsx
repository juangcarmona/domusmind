import { useAppDispatch } from "../../../store/hooks";
import { fetchMembers } from "../../../store/householdThunks";
import { useId, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useQueryClient } from "@tanstack/react-query";
import { request } from "../../../api/request";

export function OidcAccessInvitation({ familyId = "", memberId = "", initialEmail, recovery = false, operator = false, isManager, pending }: {
  familyId?: string; memberId?: string; initialEmail?: string | null; recovery?: boolean; operator?: boolean;
  isManager?: boolean; pending?: boolean;
}) {
  const { t } = useTranslation("auth");
  const inputId = useId();
  const dispatch = useAppDispatch();
  const queries = useQueryClient();
  const [email, setEmail] = useState(initialEmail ?? "");
  const [link, setLink] = useState("");
  const [message, setMessage] = useState("");
  const [saving, setSaving] = useState(false);
  const path = `/api/families/${familyId}/members/${memberId}/access-invitation`;
  async function invite(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const fields = new FormData(e.currentTarget);
    const destination = operator
      ? `/api/platform/families/${encodeURIComponent(String(fields.get("family")))}/members/${encodeURIComponent(String(fields.get("member")))}/recovery`
      : path;
    setSaving(true); setMessage(""); setLink("");
    try {
      const result = await request<{ path: string }>(destination, { method: "PUT", body: JSON.stringify({ email, recovery }) });
      setLink(window.location.origin + result.path);
      if (!operator) await dispatch(fetchMembers(familyId));
      if (recovery) void queries.invalidateQueries({ queryKey: ["recovery-notices"] });
    } catch { setMessage(t("invitationRejected")); }
    finally { setSaving(false); }
  }
  async function revoke() {
    setSaving(true); setMessage("");
    try { await request(path, { method: "DELETE" }); setLink(""); setMessage(t("invitationRevoked")); await dispatch(fetchMembers(familyId)); }
    catch { setMessage(t("invitationRejected")); }
    finally { setSaving(false); }
  }
  return <section style={{ width: "100%" }}>
    <h3>{t(recovery ? "recoverAccess" : "householdAccess")}</h3>
    {recovery && <p>{t("recoveryHint")}</p>}
    <p>{t("invitationManagerHint")}</p>
    <form onSubmit={invite}>
      {operator && <>
        <label>{t("familyId")}<input className="form-control" name="family" required disabled={saving} onChange={() => setLink("")} /></label>
        <label>{t("memberId")}<input className="form-control" name="member" required disabled={saving} onChange={() => setLink("")} /></label>
      </>}
      <label htmlFor={inputId}>{t("email")}</label>
      <input id={inputId} className="form-control" type="email" value={email} required readOnly={pending}
        disabled={saving} onChange={e => { setEmail(e.target.value); setLink(""); }} />
      <div className="modal-footer">
        <button className="btn" disabled={saving}>{t("createInvitation")}</button>
        {!operator && !isManager && (pending || recovery) && <button type="button" className="btn btn-ghost" disabled={saving} onClick={revoke}>{t("revokeInvitation")}</button>}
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
