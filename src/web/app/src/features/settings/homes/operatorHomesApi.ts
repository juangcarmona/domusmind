import { request } from "../../../api/request";

type HomeOperation = { authorized: boolean; verified: boolean; observedDefinitionHash: string | null; reviewedDefinitionHash: string | null };

export type OperatorHome = {
  id: string;
  homeId: string;
  name: string;
  configured: boolean;
  enabled: boolean;
  assignedFamilyId: string | null;
  revision: number;
  readState: HomeOperation;
  catalogue: HomeOperation;
  camera?: HomeOperation;
  areas?: Pick<HomeOperation, "authorized" | "observedDefinitionHash">;
  areaLabels?: Pick<HomeOperation, "authorized" | "observedDefinitionHash">;
};

export type RegistrableHome = { id: string; label: string | null };

const base = "/api/operation/homes";
const update = <T>(id: string, route: string, body: unknown, method = "PUT") =>
  request<T>(`${base}/${encodeURIComponent(id)}/${route}`, { method, body: JSON.stringify(body) });

export const operatorHomesApi = {
  registrable: (signal: AbortSignal) => request<RegistrableHome[]>(`${base}/registrable`, { signal }),
  list: (signal: AbortSignal) => request<OperatorHome[]>(base, { signal }),
  compatibleServices: (id: string, revision: number) =>
    request<{ available: boolean; services: string[] }>(`${base}/${encodeURIComponent(id)}/compatible-services?expectedRevision=${revision}`),
  register: (connectionId: string, homeId: string, name: string) =>
    request<{ id: string }>(base, { method: "POST", body: JSON.stringify({ connectionId, homeId, name }) }),
  review: (id: string, observedDefinitionHash: string, expectedRevision: number) =>
    update<void>(id, "read-state/review", { observedDefinitionHash, expectedRevision }),
  reviewCatalogue: (id: string, observedDefinitionHash: string, expectedRevision: number) =>
    update<void>(id, "catalogue/review", { observedDefinitionHash, expectedRevision }),
  reviewAreas: (id: string, observedDefinitionHash: string, expectedRevision: number) =>
    update<void>(id, "areas/review", { observedDefinitionHash, expectedRevision }),
  reviewAreaLabels: (id: string, observedDefinitionHash: string, expectedRevision: number) =>
    update<void>(id, "areas/labels/review", { observedDefinitionHash, expectedRevision }),
  reviewCamera: (id: string, observedDefinitionHash: string, expectedRevision: number) =>
    update<void>(id, "camera/review", { observedDefinitionHash, expectedRevision }),
  verifyCamera: (id: string, entityId: string, expectedRevision: number) =>
    update<{ verified: boolean }>(id, "camera/verify", { entityId, expectedRevision }, "POST"),
  discover: (id: string, expectedRevision: number) =>
    update<{ verified: boolean; entityIds: string[] }>(id, "catalogue/discover", { expectedRevision }, "POST"),
  verify: (id: string, entityId: string, expectedRevision: number) =>
    update<{ verified: boolean }>(id, "read-state/verify", { entityId, expectedRevision }, "POST"),
  assign: (id: string, familyId: string) => update<void>(id, "assignment", { familyId }),
  enable: (id: string, enabled: boolean, expectedRevision: number) =>
    update<void>(id, "enabled", { enabled, expectedRevision }),
};
