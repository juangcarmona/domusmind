import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { suricataApi } from "./suricataApi";

export function OperatorSuricataLink() {
  const [available, setAvailable] = useState(false);
  useEffect(() => {
    const controller = new AbortController();
    void suricataApi.profile(controller.signal).then(() => {
      if (!controller.signal.aborted) setAvailable(true);
    }).catch(() => { if (!controller.signal.aborted) setAvailable(false); });
    return () => controller.abort();
  }, []);
  return available ? <Link to="/chats/operator/suricata">Suricata</Link> : null;
}
