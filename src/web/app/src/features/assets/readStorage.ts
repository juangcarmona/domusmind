import type { AssetStorage } from "../../api/assetsApi";

export function readStorage(form: FormData, previousVintage?: number | null): AssetStorage {
  const quantity = form.get("quantity");
  const vintage = form.get("vintage");
  return {
    placement: String(form.get("placement") ?? "").trim() || null,
    quantity: quantity ? Number(quantity) : null,
    vintage: form.has("vintage") ? vintage ? Number(vintage) : null : previousVintage ?? null,
  };
}
