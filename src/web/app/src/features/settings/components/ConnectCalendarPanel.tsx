import { useState, useEffect } from "react";
import { useTranslation } from "react-i18next";
import { useAppDispatch } from "../../../store/hooks";
import { connectCalendar } from "../../../store/externalCalendarSlice";
import { externalCalendarApi, type CalendarOAuthProvider } from "../../../api/externalCalendarApi";
import type { ApiError } from "../../../api/request";

interface Props {
  familyId: string;
  memberId: string;
  provider: CalendarOAuthProvider;
  onConnected: () => void;
  onCancel: () => void;
}

export const CALENDAR_CALLBACK_PATHS = {
  outlook: "/settings/oauth/outlook/callback",
  google: "/settings/oauth/google-calendar/callback",
} as const;

export function ConnectCalendarPanel({ familyId, memberId, provider, onConnected, onCancel }: Props) {
  const { t } = useTranslation("settings");
  const { t: tCommon } = useTranslation("common");
  const dispatch = useAppDispatch();

  const [label, setLabel] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Complete only a callback initiated in this browser tab. The server binds state
  // to the authenticated user, family, member, redirect URI and PKCE verifier.
  useEffect(() => {
    const url = new URL(window.location.href);
    const code = url.searchParams.get("code");
    const state = url.searchParams.get("state");
    const providerError = url.searchParams.get("error");

    if (window.location.pathname !== CALENDAR_CALLBACK_PATHS[provider]) return;

    window.history.replaceState({}, "", window.location.pathname);

    if (providerError) {
      if (state) sessionStorage.removeItem(`${provider}-oauth:${state}`);
      // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
      setError(tCommon("failed"));
      return;
    }

    if (!code || !state) {
      setError(tCommon("failed"));
      return;
    }

    const transactionKey = `${provider}-oauth:${state}`;
    const stored = sessionStorage.getItem(transactionKey);
    sessionStorage.removeItem(transactionKey);

    if (!stored) {
      setError(tCommon("failed"));
      return;
    }

    let context: { familyId: string; memberId: string; redirectUri: string; label?: string };
    try {
      context = JSON.parse(stored) as typeof context;
    } catch {
      setError(tCommon("failed"));
      return;
    }

    setLoading(true);
    dispatch(
      connectCalendar({
        provider,
        familyId: context.familyId,
        memberId: context.memberId,
        body: { authorizationCode: code, state, redirectUri: context.redirectUri, accountDisplayLabel: context.label || undefined },
      }),
    )
      .unwrap()
      .then(() => onConnected())
      .catch((err: ApiError) => setError(err.message ?? tCommon("failed")))
      .finally(() => setLoading(false));
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  async function handleConnect() {
    setLoading(true);
    setError(null);
    try {
      const redirectUri = `${window.location.origin}${CALENDAR_CALLBACK_PATHS[provider]}`;
      const authUrl = await externalCalendarApi.getAuthUrl(familyId, memberId, provider, redirectUri);
      const state = new URL(authUrl).searchParams.get("state");
      if (!state) throw new Error("Calendar authorization URL did not include state.");

      sessionStorage.setItem(
        `${provider}-oauth:${state}`,
        JSON.stringify({ familyId, memberId, redirectUri, label: label.trim() }),
      );
      // Redirect to the selected provider.
      window.location.href = authUrl;
    } catch (err) {
      setError((err as ApiError).message ?? tCommon("failed"));
      setLoading(false);
    }
  }

  return (
    <div className="connect-outlook-panel">
      <h4 className="connect-outlook-title">{t(provider === "google" ? "connectedCalendars.connectGoogle" : "connectedCalendars.connectOutlookTitle")}</h4>
      <p className="connect-outlook-description">{t(provider === "google" ? "connectedCalendars.connectGoogleDescription" : "connectedCalendars.connectOutlookDescription")}</p>
      <p className="connect-outlook-description">
        {provider === "google" ? t("connectedCalendars.googleSharingExplanation") : t("connectedCalendars.sharingExplanation", "Eligible events are shared with your household by default. You can choose a label for each calendar and override individual events. Outlook-private events and events awaiting a privacy check show only Busy and their time.")}
      </p>

      {error && <p className="form-error">{error}</p>}

      <div className="form-group" style={{ maxWidth: 360 }}>
        <label htmlFor="outlook-label">{t("connectedCalendars.accountLabel")}</label>
        <input
          id="outlook-label"
          type="text"
          className="form-control"
          placeholder={t("connectedCalendars.accountLabelPlaceholder")}
          value={label}
          onChange={(e) => setLabel(e.target.value)}
          disabled={loading}
        />
      </div>

      <div className="connect-outlook-actions">
        <button
          type="button"
          className="btn btn-primary"
          onClick={handleConnect}
          disabled={loading}
        >
          {loading ? tCommon("loading") : t(provider === "google" ? "connectedCalendars.authorizeWithGoogle" : "connectedCalendars.authorizeWithMicrosoft")}
        </button>
        <button
          type="button"
          className="btn btn-secondary"
          onClick={onCancel}
          disabled={loading}
        >
          {tCommon("cancel")}
        </button>
      </div>
    </div>
  );
}
