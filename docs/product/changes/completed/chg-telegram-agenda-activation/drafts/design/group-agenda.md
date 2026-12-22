# Agenda del grupo en una pantalla

Propuesta móvil en Ajustes → Telegram. La tarjeta del grupo sigue el orden de lectura de la [superficie de DomusMind](../../../../../../design/surface-system.md). El [prototipo interactivo](group-agenda.html) usa un grupo, un calendario y un reloj ficticios.

1. **Grupo.** Mostrar el destino actual y «Grupo verificado». Si falta vínculo o verificación, abrir el control correspondiente y volver a esta ficha con el horario de borrador.
2. **Agenda compartida del hogar.** Mostrar qué recibirá el grupo, incluidos los cambios futuros que el hogar comparta. El gestor da acceso explícito una vez. Internamente se usa `Agenda` con `allSharedResources` y sin lista de IDs. Tras conectar, la ficha explica cómo preguntar mediante una mención de Telegram y ofrece «Retirar acceso».
3. **Publicación automática.** Mostrar estado, hora, zona IANA y silencio. El gestor activa el horario explícitamente y ve la próxima ocurrencia según el scheduler vigente. Puede cambiar la hora o pausar independientemente. Pausar conserva el horario y la marca del día, y permite seguir preguntando. Revocar acceso detiene preguntas y publicaciones.
4. **Recuperar.** Sin verificación o con consentimiento invalidado, mostrar el motivo y la acción requerida. Tras reconciliar, revisar una vez el nuevo consentimiento. Mantener el horario recuperable y pedir activación explícita si quedó suspendido.

La clasificación de una fuente personal se cambia de forma explícita en el contexto que comparte esa fuente. Consentir en la ficha consulta la parte compartible del día y conserva la privacidad de la fuente.

## Vigencia y compatibilidad

Hoy la autorización de lectura dura de 1 a 30 días y el scheduler referencia la concesión vigente. Proponer un acceso explícito ligado al grupo verificado, gestor, alcance Agenda y revisión de divulgación, sin vencimiento periódico mientras esas condiciones sigan vigentes. Revocar, cambiar el destino o perder evidencia bloquea la lectura y el envío. Recobrar certeza de la audiencia requiere reconciliación. Una audiencia o divulgación nueva exige renovar el consentimiento una vez para el grupo. La autorización se comprueba antes de leer y antes de enviar.

Conservar la vigencia, el alcance y la configuración de los trabajos existentes. Una migración requiere aprobación expresa del gestor y conserva identidad, revisiones y marca diaria. Para el piloto vigente se usa el camino anterior. El cambio de vigencia necesita aceptación de producto. Si se exige caducidad máxima, usar una renovación de grupo con el horario guardado.

Las acciones de acceso y horario son independientes. Una concesión de lectura deja intactos los envíos. El horario solo queda habilitado con consentimiento vigente y una revisión confirmada. Usar control de versión e idempotencia por intención. Si una respuesta se pierde, consultar el resultado de esa intención. Una edición confirmada conserva historial y deja inservible la revisión de entrega anterior. Un fallo preserva la última configuración válida, sujeta a que la autoridad todavía esté vigente. Una entrega incierta sigue sin reenvío automático.

## Sustituir un envío anterior

La ficha muestra el nombre, la hora, el huso y la próxima ejecución del envío actual. Conservarlo es la opción inicial. El mismo grupo puede autorizar las consultas sin modificar el trabajo. Para cambiar el envío, elegir «Sustituirlo por el resumen de Agenda», revisar la hora y confirmar de forma explícita.

La confirmación retira el trabajo anterior y habilita el resumen en la misma transacción. Conserva el diario de entregas y la marca del día civil ya tratado. Si el huso cambió, usa el instante registrado de la ocurrencia para convertir la marca. Con varios envíos habilitados, una entrega en curso o un cambio de huso sin historial suficiente, la ficha explica el motivo y permite conservar el envío.

## Casos de aceptación

| Situación | Resultado |
| --- | --- |
| El grupo ya tiene un envío a las 09:00 y el gestor quiere mantenerlo | Abrir la ficha, ver la vista previa y activar sólo consultas conserva el trabajo y su próxima ejecución. |
| Confirmar el cambio después de una entrega incierta | Conservar el recibo y presentar la primera ejecución elegible del resumen en el siguiente día. |
| Confirmar tras empezar a enviar el trabajo anterior | Mostrar el bloqueo de la ocurrencia. El envío anterior continúa. |
| Conectar un grupo verificado y luego crear un plan compartido | El nuevo plan entra en Agenda al corresponder al día. No aparece otra solicitud de permiso. |
| Preguntar sin horario, al activarlo y después de pausarlo | La consulta sigue disponible con la misma autorización. Las publicaciones se detienen mientras están pausadas. |
| Incluir un día siguiente o un dato privado de control | Ninguno aparece en la respuesta de hoy. Compartir una fuente es una decisión explícita de su contexto. |
| Revocar, cambiar bot/destino o perder certeza del roster | Cero nuevas divulgaciones mientras falta autoridad. Ver y recuperar el horario sin activarlo implícitamente. |
| Cambio de hora concurrente, doble pulsación o timeout | Una revisión por intención. La ocurrencia conserva su marca. Una anterior ya incierta no se repite. |
| Hora pasada, en silencio, inexistente o repetida por DST | Usar fecha local y políticas vigentes. La vista previa muestra la próxima ejecución elegible. |
| Agenda sin entradas o fuente temporalmente indisponible | La primera se identifica como vacía. La segunda no afirma que el día esté libre. |

El escenario `?estado=audiencia` del prototipo prueba el bloqueo hasta verificar. En el recorrido normal probar consentimiento, programación, edición de hora, pausa y retirada. Los cambios del prototipo viven en memoria y la transacción, vigencia y revalidación real son pruebas de la implementación futura.
