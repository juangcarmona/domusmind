import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { request, requestBlob } from "../../../api/request";

type Camera = { connectionId: string; home: string; entityId: string; room: string };
type Snapshot = { url: string; label: string };
const cameraKey = (camera: Camera) => `${camera.connectionId}/${camera.entityId}`;

export function HomeCameras({ familyId, connectionIds }: { familyId: string; connectionIds?: readonly string[] }) {
  const { t } = useTranslation("agents");
  const [cameras, setCameras] = useState<Camera[]>();
  const [selected, setSelected] = useState("");
  const [listFailed, setListFailed] = useState(false);
  const [captureFailed, setCaptureFailed] = useState(false);
  const [loading, setLoading] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [image, setImage] = useState<Snapshot>();
  const snapshot = useRef<AbortController>(null);
  const root = `/api/families/${encodeURIComponent(familyId)}/homes`;
  const camera = cameras?.find(item => cameraKey(item) === selected);

  useEffect(() => {
    const controller = new AbortController();
    void request<Camera[]>(root + "/cameras", { signal: controller.signal }).then(result => {
      if (!controller.signal.aborted) {
        setCameras(connectionIds ? result.filter(camera => connectionIds.includes(camera.connectionId)) : result);
        setListFailed(false);
      }
    }).catch(() => { if (!controller.signal.aborted) setListFailed(true); });
    return () => controller.abort();
  }, [root, attempt, connectionIds]);

  useEffect(() => () => snapshot.current?.abort(), []);
  useEffect(() => () => { if (image) URL.revokeObjectURL(image.url); }, [image]);

  async function capture() {
    if (!camera || loading) return;
    const controller = new AbortController();
    snapshot.current = controller;
    setLoading(true);
    setImage(undefined);
    setCaptureFailed(false);
    try {
      const result = await requestBlob(`${root}/${encodeURIComponent(camera.connectionId)}/cameras/${encodeURIComponent(camera.entityId)}/snapshot`,
        { method: "POST", cache: "no-store", signal: controller.signal });
      if (controller.signal.aborted) return;
      if (result.type !== "image/jpeg" && result.type !== "image/png") throw new Error("Unsupported camera image");
      const label = `${camera.home} · ${camera.room}`;
      setImage({ label, url: URL.createObjectURL(result) });
    } catch { if (!controller.signal.aborted) setCaptureFailed(true); }
    finally { if (!controller.signal.aborted) setLoading(false); }
  }

  return <section className="chat-camera-panel" aria-labelledby="chat-camera-title">
    <h2 id="chat-camera-title">{t("camera.title")}</h2>
    {listFailed ? <p role="alert">{t("camera.listFailed")}{" "}
      <button type="button" className="c-button c-button--ghost chats-secondary" onClick={() => setAttempt(value => value + 1)}>{t("conversation.retry")}</button>
    </p> : !cameras ? <p role="status">{t("camera.loading")}</p> : !cameras.length ? <p>{t("camera.empty")}</p> : <>
      <div className="chat-camera-controls">
        <div className="chat-camera-selection">
          <label htmlFor="chat-camera-select">{t("camera.choose")}</label>
          <select id="chat-camera-select" value={selected} disabled={loading} onChange={event => {
            setSelected(event.target.value);
            setImage(undefined);
            setCaptureFailed(false);
          }}>
            <option value="">{t("camera.placeholder")}</option>
            {cameras.map(item => <option key={cameraKey(item)} value={cameraKey(item)}>
              {item.home} · {item.room}{cameras.filter(candidate => candidate.home === item.home && candidate.room === item.room).length > 1 ? ` · ${item.entityId}` : ""}
            </option>)}
          </select>
        </div>
        <button className="c-button" type="button" disabled={!camera || loading} onClick={() => { void capture(); }}>{t("camera.capture")}</button>
        {image && <button className="c-button c-button--ghost chats-secondary" type="button" onClick={() => setImage(undefined)}>{t("camera.hide")}</button>}
      </div>
      {loading && <p role="status">{t("camera.waiting")}</p>}
      {captureFailed && <p role="alert">{t("camera.unavailable")}</p>}
      {image && <img className="chat-snapshot" src={image.url} alt={t("camera.image", { label: image.label })} />}
    </>}
  </section>;
}
