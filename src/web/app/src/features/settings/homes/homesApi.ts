import { request } from "../../../api/request";

export type HomeEntity = {
  entityId: string;
  room: string | null;
  kind: string | null;
  classified: boolean;
  canBatchClassify?: boolean;
  canEditClassificationInBatch?: boolean;
  restricted: boolean;
  securityDevice: boolean;
  readable: boolean;
  readableWhenOpened: boolean;
  snapshot?: boolean;
  snapshotWhenOpened?: boolean;
  actions?: { verb: string; available: boolean; reason: string | null }[];
  reason: string | null;
};
export type HomeConnection = {
  id: string;
  homeId: string;
  name: string;
  openedToFamily: boolean;
  disclosureCurrent?: boolean;
  revision: number;
  entities: HomeEntity[];
};
export type HomeAreaPreview = {
  revision: number;
  available: boolean;
  assignments: {
    entityId: string;
    area: string;
    canSaveRoom?: boolean;
    display?: { entityName: string | null; deviceName: string | null } | null;
  }[];
  unmatched: string[];
  fingerprint?: string | null;
};
export type HomeDisclosure = { revision: string; statements: string[] };
type HomesOverview = { disclosure: HomeDisclosure; homes: HomeConnection[] };
export type HomeDirectoryEntry = {
  id: string;
  name: string;
  status: "disconnected" | "setup" | "closed" | "connected";
  connectionIds: string[];
  rooms: { name: string; deviceCount: number; devices?: { connectionId: string; entityId: string; kind: string | null }[] }[];
  hasCameras: boolean;
};
export type HomeDirectory = { canManage: boolean; homes: HomeDirectoryEntry[] };
type Classification = { room: string; kind: string; securityDevice: boolean };

const root = (familyId: string) => `/api/families/${encodeURIComponent(familyId)}/homes`;
const home = (familyId: string, homeId: string) => `${root(familyId)}/${encodeURIComponent(homeId)}`;
const entity = (familyId: string, homeId: string, entityId: string) =>
  `${home(familyId, homeId)}/entities/${encodeURIComponent(entityId)}`;

export const homesApi = {
  directory: (familyId: string, signal: AbortSignal) => request<HomeDirectory>(`${root(familyId)}/directory`, { signal }),
  list: (familyId: string, signal: AbortSignal) => request<HomesOverview>(root(familyId) + "/", { signal }),
  previewAreas: (familyId: string, homeId: string, expectedRevision: number) =>
    request<HomeAreaPreview>(`${home(familyId, homeId)}/area-preview?expectedRevision=${expectedRevision}`),
  saveSuggestedRooms: (familyId: string, homeId: string, expectedRevision: number, fingerprint: string) =>
    request<void>(`${home(familyId, homeId)}/suggested-rooms`, {
      method: "PUT", body: JSON.stringify({ expectedRevision, fingerprint }),
    }),
  open: (familyId: string, homeId: string, disclosureRevision: string) =>
    request<void>(`${home(familyId, homeId)}/open`, { method: "POST", body: JSON.stringify({ disclosureRevision }) }),
  close: (familyId: string, homeId: string) =>
    request<void>(`${home(familyId, homeId)}/close`, { method: "POST" }),
  classify: (familyId: string, homeId: string, entityId: string, values: Classification, expectedRevision: number) =>
    request<void>(`${entity(familyId, homeId, entityId)}/classification`, {
      method: "PUT", body: JSON.stringify({ ...values, expectedRevision }),
    }),
  classifyBatch: (familyId: string, homeId: string, entityIds: string[], values: { room?: string; kind?: string }, expectedRevision: number) =>
    request<void>(`${home(familyId, homeId)}/entities/classification`, {
      method: "PUT", body: JSON.stringify({ entityIds, ...values, expectedRevision }),
    }),
  restrict: (familyId: string, homeId: string, entityId: string, restricted: boolean, expectedRevision: number) =>
    request<void>(`${entity(familyId, homeId, entityId)}/restriction`, {
      method: "PUT", body: JSON.stringify({ restricted, expectedRevision }),
    }),
};
