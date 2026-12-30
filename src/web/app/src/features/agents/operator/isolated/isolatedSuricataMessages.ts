export function isolatedSuricataMessages(language?: string) {
  const es = language?.startsWith("es");
  return {
    title: es ? "Suricata · diagnóstico aislado" : "Suricata · isolated diagnosis",
    readOnly: es ? "Volver a solo lectura" : "Back to read-only",
    scope: es ? "Ejecuta un diagnóstico con las lecturas originales de memoria, carga y tiempo de actividad. El agente no puede cambiar el nodo ni acceder a sus archivos."
      : "Run a diagnosis with the original memory, load and uptime readings. The agent cannot change the node or access its files.",
    node: es ? "Nodo y ejecutor" : "Node and executor",
    loading: es ? "Cargando el diagnóstico privado…" : "Loading private diagnosis…",
    unavailable: es ? "Este diagnóstico no está disponible para tu perfil. No se muestran datos del nodo." : "This diagnosis is unavailable for your profile. Node data is hidden.",
    reload: es ? "Volver a cargar" : "Reload",
    question: es ? "Pregunta para el diagnóstico" : "Diagnosis question",
    run: es ? "Ejecutar diagnóstico aislado" : "Run isolated diagnosis",
    retry: es ? "Recuperar la misma petición" : "Recover the same request",
    unconfirmed: es ? "No se pudo confirmar la petición. Reintentar recupera la misma petición." : "The request could not be confirmed. Retry recovers the same request.",
    stop: es ? "Solicitar parada" : "Request stop",
    stopping: es ? "Parada solicitada; esperando confirmación del nodo." : "Stop requested; waiting for node confirmation.",
    stopFailed: es ? "No se pudo confirmar la solicitud de parada. Puedes volver a solicitarla." : "The stop request could not be confirmed. You can request it again.",
    stopped: es ? "Sin proceso pendiente de parada." : "No process is awaiting stop.",
    unknown: es ? "El resultado es desconocido. No se volverá a ejecutar esta petición automáticamente." : "The outcome is unknown. This request will not run again automatically.",
    unconfirmedStop: es ? "La parada no está confirmada; no se puede iniciar otro diagnóstico." : "Stop is unconfirmed; another diagnosis cannot start.",
    facts: es ? "Lecturas originales" : "Original readings",
    interpretation: es ? "Interpretación de Suricata" : "Suricata interpretation",
    progress: es ? "Progreso observado" : "Observed progress",
    status: (value: string) => (({
      queued: es ? "En cola" : "Queued", claimed: es ? "En curso" : "In progress", completed: es ? "Completado" : "Completed",
      failed: es ? "No completado" : "Not completed", expired: es ? "Plazo vencido" : "Deadline expired",
      Starting: es ? "Preparando la ejecución" : "Preparing execution", Running: es ? "Diagnóstico en curso" : "Diagnosis running",
      Succeeded: es ? "Diagnóstico completado" : "Diagnosis completed", Failed: es ? "Diagnóstico fallido" : "Diagnosis failed",
      Refused: es ? "Ejecución no admitida" : "Execution refused", Cancelled: es ? "Cancelado" : "Cancelled",
      Stopping: es ? "Parada pendiente" : "Stop pending", Unknown: es ? "Resultado desconocido" : "Outcome unknown",
    } as Record<string, string>)[value] ?? (es ? "Estado no disponible" : "State unavailable")),
  };
}
