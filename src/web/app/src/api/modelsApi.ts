import { request } from "./request";

export interface ModelInUse {
  name: string;
  model: string;
  isLocal: boolean;
}

export const modelsApi = {
  inUse: (familyId: string) => request<ModelInUse[]>(`/api/families/${familyId}/models`),
};
