import { useTranslation as useUiTranslation } from "react-i18next";
import { isBffMode } from "../../../auth/authMode";
import { useState, type FormEvent } from "react";
import { useAuth } from "../../../auth/AuthProvider";
import type { ApiError } from "../../../api/authApi";

interface Props {
  onLogout?: () => void;
}

export function ProfilePage({ onLogout }: Props) {
  const { t: uiText } = useUiTranslation("common");
  const bffMode = isBffMode();
  const { user, logout, refreshToken, changePassword } = useAuth();

  const [currentPw, setCurrentPw] = useState("");
  const [newPw, setNewPw] = useState("");
  const [pwMessage, setPwMessage] = useState<string | null>(null);
  const [pwError, setPwError] = useState<string | null>(null);
  const [pwLoading, setPwLoading] = useState(false);

  async function handleChangePassword(e: FormEvent) {
    e.preventDefault();
    setPwError(null);
    setPwMessage(null);
    setPwLoading(true);
    try {
      await changePassword(currentPw, newPw);
      setPwMessage(uiText("literal.passwordChanged"));
      onLogout?.();
    } catch (err) {
      setPwError((err as ApiError).message ?? uiText("literal.passwordFailed"));
    } finally {
      setPwLoading(false);
    }
  }

  async function handleRefresh() {
    const ok = await refreshToken();
    if (!ok) onLogout?.();
  }

  return (
    <div style={{ maxWidth: 480, margin: "60px auto", padding: 24 }}>
      <h2>{uiText("literal.profile")}</h2>

      <section style={{ marginBottom: 24, padding: 16, border: "1px solid #ccc", borderRadius: 8 }}>
        <h3>{uiText("literal.currentUser")}</h3>
        <p><strong>{uiText("literal.userId")}</strong> {user?.userId}</p>
        <p><strong>{uiText("literal.email")}</strong> {user?.email ?? "—"}</p>
        <div style={{ display: "flex", gap: 8 }}>
          {!bffMode && <button onClick={handleRefresh} style={styles.button}>{uiText("literal.refreshToken")}</button>}
          <button
            onClick={async () => { await logout(); onLogout?.(); }}
            style={{ ...styles.button, background: "#e55" }}
          >
            {uiText("literal.logOut")}</button>
        </div>
      </section>

      {!bffMode && <section style={{ padding: 16, border: "1px solid #ccc", borderRadius: 8 }}>
        <h3>{uiText("literal.changePassword")}</h3>
        <form onSubmit={handleChangePassword} style={styles.form}>
          <label>
            {uiText("literal.currentPassword")}<input
              type="password"
              value={currentPw}
              onChange={(e) => setCurrentPw(e.target.value)}
              required
              style={styles.input}
            />
          </label>
          <label>
            {uiText("literal.newPassword")}<input
              type="password"
              value={newPw}
              onChange={(e) => setNewPw(e.target.value)}
              required
              minLength={8}
              style={styles.input}
            />
          </label>
          {pwError && <p style={{ color: "crimson", margin: 0 }}>{pwError}</p>}
          {pwMessage && <p style={{ color: "green", margin: 0 }}>{pwMessage}</p>}
          <button type="submit" disabled={pwLoading} style={styles.button}>
            {pwLoading ? uiText("literal.changingPassword") : uiText("literal.changePassword")}
          </button>
        </form>
      </section>}
    </div>
  );
}

const styles = {
  form: { display: "flex", flexDirection: "column" as const, gap: 12 },
  input: { display: "block", width: "100%", marginTop: 4, padding: "6px 8px", boxSizing: "border-box" as const },
  button: { padding: "8px 16px", cursor: "pointer" } as const,
};
