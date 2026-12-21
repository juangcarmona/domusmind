# Agenda del grupo en una pantalla

Propuesta móvil en Ajustes → Telegram. La tarjeta del grupo y el formulario usan el orden de lectura de la [superficie de DomusMind](../../../../../../design/surface-system.md). El [prototipo interactivo](group-agenda.html) usa un grupo, un calendario y un reloj ficticios. El contexto es Chats y el corte es la configuración de publicaciones de Agenda.

## Vista del gestor

1. **Agenda del grupo.** Mostrar el grupo actual con estado «Verificado». Mostrar «Vincular mi cuenta» o «Verificar grupo» solo cuando esa acción bloquea la configuración. Después de resolverla, recargar la autoridad y conservar la selección local. La identidad y el grupo siguen usando los flujos existentes.
2. **Qué se comparte.** «Toda la Agenda compartible» o «Elegir elementos». Mostrar planes, tareas fechadas y listas compartidas que contribuyen entradas fechadas. Seleccionar recursos reales, no habilitar tipos nuevos de contenido. Ocultar calendarios personales, notas y contenido fuera de alcance. Ninguna selección implícita activa envíos.
3. **Cuándo se publica.** Campo de hora local, zona IANA visible y confirmada, y «Próxima ejecución» calculada por el servidor con las reglas vigentes. Mostrar horas de silencio dentro de «Horario». Si la hora queda dentro de ellas, explicar que no hay próxima ejecución y mantener la activación bloqueada hasta elegir una válida. Tras guardar, usar la próxima ejecución de la revisión confirmada.
4. **Consentimiento y acción.** Reunir destinatario, alcance, hora, zona, caducidad y tratamiento por Telegram junto al botón «Activar publicación». Indicar que la autorización propuesta corresponde a esa publicación. Pedir nueva confirmación tras un cambio material o recuperación de permiso. Un permiso vencido ofrece «Revisar y renovar» en la misma ficha.
5. **Volver.** La ficha muestra «Activa» o «Pausada» con Editar y Pausar donde corresponda. Editar conserva los valores vigentes en un borrador local. «Confirmar cambios» sustituye la configuración solo tras alcanzar una decisión definitiva. Una pausa conserva el horario y la marca del día.

El gestor abre el trabajo que desea gestionar. Trabajos preexistentes mantienen su nombre, estado, permisos y acciones. Durante el ensayo #401 la propuesta se revisa con datos ficticios. El trabajo habilitado del ensayo conserva su configuración.

## Qué es UX y qué requiere aprobación

Agrupar alcance, hora, zona, destino, vista previa, comunicación del consentimiento y pausa es UX sobre las reglas existentes. El cambio semántico es autorizar lectura **para una publicación** y habilitarla en una misma confirmación, aunque falte una concesión interactiva compatible. El trabajo se vincula a su propio consentimiento y su vencimiento. Editar un trabajo heredado puede seguir usando su concesión actual, con reconfirmación del alcance y sin ampliarla. El uso de autoridad nueva para ese trabajo requiere una migración explícita de ese trabajo, preservando identidad y marca de ocurrencia.

Proponer una mutación de aplicación sobre la configuración de esa publicación. Confirmar identidad gestora, revisión de configuración, generación de vínculo, última evidencia de audiencia y versión de divulgación. Verificar evidencia externa antes de la escritura y comprobar dentro de la transacción que sus autoridades locales siguen vigentes. Vincular el resultado de la intención a la misma transacción que la revisión. El cliente conserva una clave de intención durante el envío y su reintento. El servidor deduplica dentro del hogar y confirma que la petición coincide con la original. Dos pestañas sobre la misma publicación compiten por su revisión. Una respuesta perdida se reconcilia con esa intención antes de habilitar otro intento.

El scheduler solo lee una revisión activa y confirmada. Antes de producir y de cada envío vuelve a comprobar alcance, audiencia y autoridad. Una edición atómica conserva la marca diaria y deja inservible el trabajo pendiente con revisión antigua. Un fallo de edición mantiene la revisión previa si sigue autorizada. Un fallo de la audiencia aplica la pausa segura aunque el guardado falle. El envío ya iniciado conserva las reglas vigentes de confirmación o incertidumbre. No se repite una ocurrencia incierta.

La propuesta vive dentro del módulo actual. El receptor, las fuentes de Agenda, la responsabilidad del scheduler y la política de entrega siguen el [ADR de Telegram](../../../../../../architecture/09-architecture-decisions/ADR-0014-own-telegram-polling-and-publications-in-domusmind.md).

## Casos de aceptación

| Situación | Resultado |
| --- | --- |
| Gestor con grupo verificado elige elementos y 09:00 y lee el resumen | Ve grupo, alcance, zona, consentimiento y primera ejecución antes de activar. La aplicación registra una sola configuración habilitada y su autoridad exacta. |
| No está vinculado, roster incierto o permiso vencido | Explicar la acción necesaria junto a la ficha. Guardar la intención local y volver a revisar alcance y consentimiento. Ningún envío se habilita mientras falte evidencia. |
| Otro gestor cambió el trabajo, el grupo o el consentimiento desde que se abrió | Detectar conflicto, recargar el estado actual y permitir revisar el borrador. Una revisión obsoleta no adquiere autoridad. |
| Doble pulsación, timeout al confirmar o reintento con la misma intención | Una revisión y como máximo una futura ocurrencia para ese horario. Sin confirmación, mostrar «Comprobando activación» y recuperar el resultado antes de otra intención. |
| Falla guardar, o se pierde la audiencia al producir | Cero envíos bajo la nueva revisión. Sin autorización vigente, tampoco sale el resultado preparado. Se conservan el borrador de edición y las marcas de ejecución. |
| Editar hora después de una ejecución o pausar | Se conserva la marca del día. La configuración previa queda invalidada tras confirmar el cambio. Pausar detiene trabajo y reintentos pendientes. |
| La hora pasó, cae en silencio o atraviesa cambio de horario | Usar los cálculos vigentes de fecha local, silencio y horario de verano. La vista previa nunca promete un envío que el scheduler saltará. |
| Se habilita publicación con consentimiento exclusivo de ese trabajo | Funciona el horario autorizado. Una mención sigue requiriendo su concesión interactiva vigente. Los otros trabajos y concesiones conservan su propio estado. |

En móvil usar controles nativos, etiquetas persistentes y foco visible. Los estados de guardado y error se anuncian al cambiar. En Chromium se comprobaron reflujo a 360 y 430 px, activación con consentimiento, doble pulsación, edición con retorno de foco, silencio y pausa. Para repetir los estados ficticios del prototipo, abrir el HTML con `?estado=vinculo`, `?estado=audiencia`, `?estado=permiso` o `?estado=error`. La prueba de navegador ejercita el borrador visual. La transacción, la idempotencia persistente y el plazo deben verificarse en la implementación. Queda por comprobar teclado completo, lector de pantalla y texto ampliado en la entrega.
