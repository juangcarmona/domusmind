import { request } from "./request";

export interface RegisterAssetRequest {
  name: string;
  category: string;
  make?: string;
  model?: string;
  serialNumber?: string;
}

export interface HouseholdAsset {
  id: string;
  familyId: string;
  name: string;
  category: string;
  make: string | null;
  model: string | null;
  serialNumber: string | null;
  status: "Active" | "Archived";
  managementBasis: string | null;
  parentAssetId: string | null;
  locationId: string | null;
  responsibleMemberId: string | null;
  responsibleAreaId: string | null;
}

function assetPath(familyId: string) {
  return `/api/families/${familyId}/assets`;
}

export const assetsApi = {
  list: (familyId: string, signal?: AbortSignal) =>
    request<HouseholdAsset[]>(assetPath(familyId), { signal }),

  categories: (familyId: string, signal?: AbortSignal) =>
    request<string[]>(`${assetPath(familyId)}/categories`, { signal }),

  register: (familyId: string, body: RegisterAssetRequest) =>
    request<HouseholdAsset>(assetPath(familyId), { method: "POST", body: JSON.stringify(body) }),
};
