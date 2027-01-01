import { request } from "./request";

// --- response types ---

export type CalendarOAuthProvider = "outlook" | "google";

export const CALENDAR_CALLBACK_PATHS = {
  outlook: "/settings/oauth/outlook/callback",
  google: "/settings/oauth/google-calendar/callback",
} as const;

export interface ExternalCalendarFeedSummary {
  feedId: string;
  defaultSharingLabel: string | null;
  shareWithHousehold?: boolean | null;
  calendarId: string;
  calendarName: string;
  isSelected: boolean;
  lastSuccessfulSyncUtc: string | null;
  windowStartUtc: string | null;
  windowEndUtc: string | null;
}

export interface ExternalCalendarConnectionSummary {
  connectionId: string;
  memberId: string;
  provider: string;
  providerLabel: string;
  accountEmail: string;
  accountDisplayLabel: string | null;
  selectedCalendarCount: number;
  forwardHorizonDays: number;
  scheduledRefreshEnabled: boolean;
  scheduledRefreshIntervalMinutes: number;
  lastSuccessfulSyncUtc: string | null;
  lastSyncAttemptUtc: string | null;
  lastSyncFailureUtc: string | null;
  status: string;
  isSyncInProgress: boolean;
  importedEntryCount: number;
  lastErrorCode: string | null;
  lastErrorMessage: string | null;
}

export interface AvailableCalendar {
  calendarId: string;
  calendarName: string;
  isDefault: boolean;
  isSelected: boolean;
}

export interface ExternalCalendarConnectionDetail extends ExternalCalendarConnectionSummary {
  tenantId: string | null;
  feeds: ExternalCalendarFeedSummary[];
  availableCalendars: AvailableCalendar[];
}

export interface ConnectCalendarAccountRequest {
  authorizationCode: string;
  state: string;
  redirectUri: string;
  accountDisplayLabel?: string;
}

export interface ConnectOutlookAccountResponse {
  connectionId: string;
  memberId: string;
  provider: string;
  providerAccountId: string;
  accountEmail: string;
}

export interface CalendarSelectionItem {
  calendarId: string;
  calendarName: string;
  isSelected: boolean;
}

export interface ConfigureConnectionRequest {
  selectedCalendars: CalendarSelectionItem[];
  forwardHorizonDays: number;
  scheduledRefreshEnabled: boolean;
  scheduledRefreshIntervalMinutes: number;
}

export interface ConfigureConnectionResponse {
  connectionId: string;
  selectedCalendarCount: number;
  forwardHorizonDays: number;
  scheduledRefreshEnabled: boolean;
  scheduledRefreshIntervalMinutes: number;
  status: string;
}

export interface SyncConnectionResponse {
  connectionId: string;
  status: string;
  syncedFeedCount: number;
  syncedEntryCount: number;
  syncCompletedAtUtc: string | null;
}

export interface CalendarSharingChoice {
  mode: "inherit" | "full" | "label";
  label: string | null;
  shareWithHousehold?: boolean;
}

export interface CalendarEntrySharing extends CalendarSharingChoice {
  connectionId: string;
}

export interface GetExternalCalendarEntryResponse {
  entryId: string;
  title: string;
  date: string;
  time: string | null;
  endDate: string | null;
  endTime: string | null;
  isAllDay: boolean;
  status: string;
  location: string | null;
  calendarName: string | null;
  providerLabel: string | null;
  openInProviderUrl: string | null;
}

// --- API functions ---

const baseUrl = (familyId: string, memberId: string) =>
  `/api/families/${familyId}/members/${memberId}/external-calendar-connections`;

export const externalCalendarApi = {
  listHouseholdStatuses: (familyId: string) =>
    request<{ memberId: string; connectionStatus: string }[]>(`/api/families/${familyId}/external-calendar-statuses`),

  getAuthUrl: async (familyId: string, memberId: string, provider: CalendarOAuthProvider, redirectUri: string) => {
    const response = await request<{ authUrl?: string; authorizationUrl?: string }>(
      `${baseUrl(familyId, memberId)}/${provider}/auth-url?redirectUri=${encodeURIComponent(redirectUri)}`,
    );
    const url = response.authUrl ?? response.authorizationUrl;
    if (!url) throw new Error("The calendar authorization URL is missing.");
    return url;
  },

  listConnections: (familyId: string, memberId: string) =>
    request<ExternalCalendarConnectionSummary[]>(baseUrl(familyId, memberId)),

  getConnectionDetail: (familyId: string, memberId: string, connectionId: string) =>
    request<ExternalCalendarConnectionDetail>(`${baseUrl(familyId, memberId)}/${connectionId}`),

  connectCalendar: (familyId: string, memberId: string, provider: CalendarOAuthProvider, body: ConnectCalendarAccountRequest) =>
    request<ConnectOutlookAccountResponse>(`${baseUrl(familyId, memberId)}/${provider}`, {
      method: "POST",
      body: JSON.stringify(body),
    }),

  configureConnection: (
    familyId: string,
    memberId: string,
    connectionId: string,
    body: ConfigureConnectionRequest,
  ) =>
    request<ConfigureConnectionResponse>(`${baseUrl(familyId, memberId)}/${connectionId}`, {
      method: "PUT",
      body: JSON.stringify(body),
    }),

  syncConnection: (familyId: string, memberId: string, connectionId: string) =>
    request<SyncConnectionResponse>(`${baseUrl(familyId, memberId)}/${connectionId}/sync`, {
      method: "POST",
      body: JSON.stringify({ reason: "manual" }),
    }),

  syncAllConnections: (familyId: string, memberId: string) =>
    request<{ requestedConnectionCount: number; acceptedConnectionCount: number }>(`${baseUrl(familyId, memberId)}/sync`, {
      method: "POST",
      body: JSON.stringify({ reason: "manual" }),
    }),

  disconnectConnection: (familyId: string, memberId: string, connectionId: string) =>
    request<unknown>(`${baseUrl(familyId, memberId)}/${connectionId}`, { method: "DELETE" }),

  setFeedSharing: (familyId: string, memberId: string, connectionId: string, feedId: string, body: CalendarSharingChoice) =>
    request<void>(`${baseUrl(familyId, memberId)}/${connectionId}/feeds/${feedId}/sharing`, {
      method: "PUT", body: JSON.stringify(body),
    }),

  getEntrySharing: (familyId: string, memberId: string, entryId: string) =>
    request<CalendarEntrySharing>(`/api/families/${familyId}/members/${memberId}/external-calendar-entries/${entryId}/sharing`),

  setEntrySharing: (familyId: string, memberId: string, connectionId: string, entryId: string, body: CalendarSharingChoice) =>
    request<void>(`${baseUrl(familyId, memberId)}/${connectionId}/entries/${entryId}/sharing`, {
      method: "PUT", body: JSON.stringify(body),
    }),

  getExternalEntry: (familyId: string, memberId: string, entryId: string) =>
    request<GetExternalCalendarEntryResponse>(
      `/api/families/${familyId}/members/${memberId}/external-calendar-entries/${entryId}`,
    ),
};
