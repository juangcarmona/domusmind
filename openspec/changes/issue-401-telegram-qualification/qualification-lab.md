# Agenda determinista · cualificación local

<!-- pdac-scope: none reason="Revision-bound test evidence for the existing Telegram specification." -->

Base verificada en GitHub: `juangcarmona/domusmind`, ID `1176806574`, `main` en `a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7`. Las pruebas nuevas viven en el worktree de cualificación. Contexto de Chats, receptor y publicación Daily Agenda de Telegram. Autoridades: [Telegram OpenSpec](../../specs/telegram/spec.md), [ADR-0014](../../../docs/architecture/09-architecture-decisions/archive/ADR-0014-own-telegram-polling-and-publications-in-domusmind.md) y [#401](https://github.com/juangcarmona/domusmind/issues/401).

## Entorno

PostgreSQL 17.12 desechable en loopback con migraciones reales y esquema aislado por escenario. La prueba ejecuta `TelegramIngressWorker`, su comprobante persistido de recepción, el planificador, el productor determinista y la entrega actuales. El límite de Telegram se suplanta con actualizaciones, metadatos de membresía y respuestas de envío controladas. El reloj, los dos miembros y todos los datos de Agenda son sintéticos.

| Escenario | Evidencia |
| --- | --- |
| Audiencia y datos permitidos | El receptor observa las pruebas de las dos cuentas. Una lista incompleta queda en `audience_changed`. La lista completa pasa a `Verified`. Solo se entrega al grupo acordado, sin datos marcados como privados ni llamadas de inferencia. |
| Ocurrencia duplicada | Dos ejecuciones concurrentes del planificador crean una sola ocurrencia. El registro queda en `Confirmed` tras un único envío simulado. No se repite al volver a invocar la entrega o el planificador. |
| Tercero o cambio de audiencia | La actualización de membresía recibida tras producir la Agenda invalida la autorización. La ocurrencia queda en `Cancelled` y hay cero envíos. |
| Revocación | Revocar la concesión después de producir cancela el envío. El resultado reutilizable se descarta. |
| Entrega incierta | Una única llamada simulada devuelve `transport_unknown`. Se conserva `Uncertain` y la marca del día impide volver a producir o enviar. Las pruebas existentes también comprueban recuperación tras reinicio y retención de esa marca. |

## Resultado

- Build Release de la solución pasó con 12 avisos NuGet de dependencias.
- Suite .NET con PostgreSQL pasó con 1.175 pruebas y una omitida, la integración viva opcional de Yaker. Incluye las cuatro pruebas añadidas en `TelegramAgendaReceiverQualificationTests`.
- Las seis comprobaciones del manifiesto Compose de Telegram pasaron.
- ProductShape 0.26.0 y 0.22.0 validaron el modelo y las citas de la documentación. Pasaron los overlays con 0.26.0, OpenSpec y ArcShape 0.4.0, incluidos enlaces, diagramas y lint de arquitectura.

Sigue pendiente una prueba supervisada con grupo y bot de ensayo autorizados, acciones de vinculación de cada participante, recibo de Telegram y confirmación de un teléfono. Cambiar el roster y revocar desde esa sesión mientras el trabajo está en curso. El simulador certifica el control local, y #401 conserva el estado abierto para la aceptación conectada.

## Continuación del ensayo supervisado

En el worktree iniciado en `dc174a89e04c6fd9ceed7cfe40759944376dab31`, el [runbook para el operador](../../../deploy/README-telegram-agenda-pilot.md) enlaza la verificación aislada con el acta de una eventual sesión conectada.

- Pasaron 19 pruebas de Agenda, conflictos de receptor y publicación con PostgreSQL 17.12 desechable y cero omisiones. La nueva prueba pausa el trabajo con su revisión vigente, detiene el receptor y arranca el mismo tipo de receptor en una nueva época. Persisten la pausa, la ejecución cancelada y la marca del día. El doble contabiliza cero envíos.
- El manifiesto Compose se resolvió y pasó el comprobador redactor en la secuencia `false → true → false`, usando digest, token y URL ficticios. El ensayo solo ejecutó `config`. No instaló una imagen ni inició un contenedor de DomusMind para Telegram.
- Pasaron el build Release y 1.176 pruebas .NET, con una omisión de la integración viva opcional de Yaker. El grupo, las sesiones y la confirmación de teléfono siguen pendientes de autorización y ensayo.

La simulación de revocación del grupo no constituye la aceptación independiente del conector privado de [#387](https://github.com/juangcarmona/domusmind/issues/387).
