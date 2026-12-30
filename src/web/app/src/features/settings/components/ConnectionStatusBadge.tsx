import { useTranslation } from "react-i18next";

interface Props {
  status: string;
}

/** The states that the product shows. Several states of the API are the same one for a person. */
const STATUS_LABELS = {
  idle: "pending",
  pending_initial_sync: "pending",
  success: "healthy",
  healthy: "healthy",
  syncing: "syncing",
  rehydrating: "syncing",
  partial_failure: "partialFailure",
  failed: "failed",
  needs_attention: "failed",
  auth_expired: "authExpired",
  disconnected: "disconnected",
} as const;

const STATUS_CLASS: Record<string, string> = {
  idle: "status-badge--pending",
  success: "status-badge--healthy",
  syncing: "status-badge--syncing",
  partial_failure: "status-badge--warning",
  failed: "status-badge--error",
  auth_expired: "status-badge--error",
  rehydrating: "status-badge--syncing",
  disconnected: "status-badge--muted",
  pending_initial_sync: "status-badge--pending",
  healthy: "status-badge--healthy",
  needs_attention: "status-badge--warning",
};

export function ConnectionStatusBadge({ status }: Props) {
  const { t } = useTranslation("settings");
  const known = STATUS_LABELS[status as keyof typeof STATUS_LABELS];
  const label = known ? t(`connectedCalendars.status.${known}`) : status;
  const cls = STATUS_CLASS[status] ?? "status-badge--muted";
  return <span className={`status-badge ${cls}`}>{label}</span>;
}
