import { request } from "./request";

export interface AssetLocation {
  id: string;
  name: string;
  address: string | null;
  homeId?: string | null;
}

export interface AssetStorage {
  placement: string | null;
  quantity: number | null;
  vintage: number | null;
}

export interface RegisterAssetRequest {
  name: string;
  category: string;
  make?: string;
  model?: string;
  serialNumber?: string;
  locationId?: string;
  storage?: AssetStorage;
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
  revision: number;
  managementBasis: string | null;
  parentAssetId: string | null;
  locationId: string | null;
  responsibleMemberId: string | null;
  responsibleAreaId: string | null;
  storage?: AssetStorage | null;
}

function assetPath(familyId: string) {
  return `/api/families/${familyId}/assets`;
}

export const assetsApi = {
  locations: (familyId: string, signal?: AbortSignal) =>
    request<AssetLocation[]>(`/api/families/${familyId}/asset-locations`, { signal }),

  createLocation: (familyId: string, name: string, homeId: string | null) =>
    request<AssetLocation>(`/api/families/${familyId}/asset-locations`, { method: "POST", body: JSON.stringify({ name, homeId }) }),

  list: (familyId: string, signal?: AbortSignal) =>
    request<HouseholdAsset[]>(assetPath(familyId), { signal }),

  detail: (familyId: string, assetId: string) =>
    request<HouseholdAsset>(`${assetPath(familyId)}/${assetId}`, { cache: "no-store" }),

  categories: (familyId: string, signal?: AbortSignal) =>
    request<string[]>(`${assetPath(familyId)}/categories`, { signal }),

  register: (familyId: string, body: RegisterAssetRequest) =>
    request<HouseholdAsset>(assetPath(familyId), { method: "POST", body: JSON.stringify(body) }),

  update: (familyId: string, asset: HouseholdAsset, name: string, serialNumber: string | null) =>
    request<HouseholdAsset>(`${assetPath(familyId)}/${asset.id}`, {
      method: "PUT",
      body: JSON.stringify({
        name,
        serialNumber,
        category: asset.category,
        make: asset.make,
        model: asset.model,
        managementBasis: asset.managementBasis,
        parentAssetId: asset.parentAssetId,
        locationId: asset.locationId,
        responsibleMemberId: asset.responsibleMemberId,
        responsibleAreaId: asset.responsibleAreaId,
        expectedRevision: asset.revision,
        storage: asset.storage,
      }),
    }),

  setArchived: (familyId: string, asset: HouseholdAsset, archived: boolean) =>
    request<HouseholdAsset>(
      `${assetPath(familyId)}/${asset.id}/${archived ? "archive" : "restore"}?expectedRevision=${asset.revision}`,
      { method: "POST" },
    ),
};
