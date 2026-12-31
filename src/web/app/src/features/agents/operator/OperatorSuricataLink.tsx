import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { suricataApi } from "./suricataApi";
import { maintenanceApi } from "./maintenance/maintenanceApi";
import { maintenanceMessages } from "./maintenance/maintenanceMessages";

/** The links that only the operator of the installation sees. Each one appears when the core lets this account use it. */
export function OperatorSuricataLink() {
  const { i18n } = useTranslation();
  const [available, setAvailable] = useState({ suricata: false, maintenance: false });
  useEffect(() => {
    const controller = new AbortController();
    const admit = (link: "suricata" | "maintenance", call: Promise<unknown>) => void call.then(
      () => { if (!controller.signal.aborted) setAvailable(current => ({ ...current, [link]: true })); }, () => undefined);
    admit("suricata", suricataApi.profile(controller.signal));
    admit("maintenance", maintenanceApi.machines(controller.signal));
    return () => controller.abort();
  }, []);
  return <>
    {available.suricata && <Link to="/chats/operator/suricata">Suricata</Link>}
    {available.maintenance && <Link to="/agents/operator/maintenance">{maintenanceMessages(i18n.resolvedLanguage).title}</Link>}
  </>;
}
