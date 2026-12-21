# Ensayo supervisado de Agenda en el grupo de prueba

Continúa [DomusMind #401](https://github.com/juangcarmona/domusmind/issues/401) con el receptor, planificador y controles de Telegram de DomusMind. La cualificación local usa PostgreSQL desechable y transporte simulado. La autorización del ensayo conectado y la confirmación en un teléfono se registran por separado. [Runbook del operador](README-telegram.md) · [Especificación de Telegram](../openspec/specs/telegram/spec.md)

## Confirmaciones previas de Juan

| Dato | Qué acordar en privado |
| --- | --- |
| Bot y grupo | Identidad numérica del bot de prueba y confirmación de que DomusMind será su único receptor. Grupo privado de prueba y su ID numérico. Confirmar que el bot es administrador con los permisos mínimos, es el único bot del grupo y no tiene webhook ni otro consumidor. Referencia al secreto en el almacén protegido. |
| Responsables | Operador que instala, observa y puede volver atrás. Gestor del hogar de prueba que acredita toda la lista, emite y revoca el permiso. Cada persona participante dispone de su propia cuenta de Telegram y sesión DomusMind de ensayo. |
| Teléfono | Participante autorizado que confirmará recepción, dispositivo con la sesión de Telegram ya abierta y persona responsable de verificar hora y recuento en ese mismo grupo. Basta una etiqueta de prueba, sin número de teléfono ni identificador de dispositivo. |
| Ventana | Fecha, hora y zona IANA explícitas, fuera de las horas de silencio. Reservar tiempo para la única ocurrencia, la pausa inmediata y la verificación posterior con datos sintéticos. |

## Cualificar sin Telegram

En un checkout limpio con los paquetes fijados, usar una base PostgreSQL 17 **desechable y local** en `DOMUSMIND_TEST_POSTGRES`. Las pruebas crean esquemas por caso. Los dobles de transporte atestiguan, reciben y responden desde el proceso de prueba. El receptor de producción se ejecuta con esos dobles y reloj controlado. Ejecutar:

```bash
node --test scripts/check-telegram-compose.test.mjs
dotnet test tests/backend/DomusMind.Infrastructure.Tests --filter 'FullyQualifiedName~TelegramAgendaReceiverQualificationTests|FullyQualifiedName~TelegramReceiverConflictTests|FullyQualifiedName~TelegramPublicationPostgreSqlTests'
```

Antes de autorizar el ensayo, exigir cero fallos y cero omisiones en ese filtro. Verificar manifiesto inicialmente deshabilitado, habilitación explícita del trabajo, roster incompleto denegado, prueba y vínculo de ambos miembros, un intento ante dos barridos, cambios de membresía y permiso tras producir, incertidumbre sin reenvío, y pausa más reinicio conservando la marca diaria. Los estados de entrega simulados no prueban recepción en un teléfono. Ensayar el registro de esa recepción con un marcador «simulado» y mantener el campo real pendiente.

## Activar y observar una sola ocurrencia

1. **Preflight.** Registrar SHA revisado, digest de imagen, etiqueta OCI, proyecto y entorno de prueba, modo deshabilitado de partida, imagen de retorno y respaldo consistente. Usar instalación aislada con PostgreSQL, Data Protection, bot, grupo y datos de ensayo propios. Validar el manifiesto con el comprobador redactor. Tras la autorización conectada, habilitar Telegram en la aplicación única según el runbook y comprobar una época activa. Un webhook, error de tipo 409 o duda sobre quién recibe bloquea el ensayo. Conservar configuración y actualizaciones mientras se reconcilia.
2. **Demostrar la audiencia.** En Ajustes → Telegram, emparejar el grupo privado, comprobar sus ajustes y cotejar manualmente la lista íntegra de participantes y administradores del cliente Telegram con las identidades vinculadas. Cada persona realiza su propio desafío desde su sesión autenticada. El gestor atestigua la lista completa, con sus miembros autorizados y el único bot. Recuento, comprobación individual y continuidad del receptor complementan esa atestación. Registrar hora, cantidad, estado `Verified` y época de forma redactada. Si aparece un tercero o falta una evidencia, pausar y volver a atestiguar.
3. **Probar el horario.** Conceder lectura de Agenda con alcance mínimo y caducidad que cubra la ventana. Seleccionar solo el productor determinista de Agenda. Crear un único trabajo deshabilitado, registrar fecha local prevista, zona y horas de silencio, y habilitarlo explícitamente tras revisar la divulgación. Verificar la pieza sintética prevista y que se excluyen entradas privadas de control. Observar la ejecución dentro de la ventana de frescura, fuera de las horas de silencio. Para #401, comprobar también la mención original en español, el silencio ante conversación ordinaria y la continuidad de envíos Herd autorizados cuando corresponda al entorno y a su autorización.
4. **Registrar entrega.** Cruzar la referencia redactada al trabajo/ocurrencia y su estado. `Confirmed` es el acuse de Telegram. Pedir al participante que confirme que recibió exactamente una publicación en el teléfono del grupo previsto, con hora y etiqueta del dispositivo. Pausar el trabajo inmediatamente después del resultado terminal para limitar el ensayo a una sola ocurrencia.
5. **Revocar.** Desde la sesión del gestor, retirar la concesión y comprobar los controles redactados. Verificar el rechazo de una nueva lectura o envío autorizado por la concesión anterior en el entorno acordado. La prueba de retirar el permiso entre producción y envío se ejecuta de forma determinista en el simulador. Si la persona deja el grupo de prueba, repetir solo la comprobación de audiencia y observar la pausa. Registrar cada cambio y su efecto por separado.
6. **Gestionar incertidumbre.** Si aparece `Uncertain`, pausar, preservar la marca diaria, anotar hora y categoría y reconciliar visualmente con el participante. La ausencia de confirmación en el teléfono no autoriza reenvío. Si el fallo no ocurre en el ensayo conectado, registrar la prueba equivalente del simulador. Evitar inducir una pérdida real de acuse para obtener evidencia.

## Rollback y acta

Pausar el trabajo con su revisión actual, revocar el permiso de prueba, deshabilitar Telegram y confirmar que el receptor quedó detenido antes de cualquier cambio de propietario. Preservar el control de ocurrencias y los registros de estado. Confirmar salud de la aplicación y compatibilidad de esquema antes de volver a la imagen anterior. Una restauración con datos nuevos requiere una ventana separada y su autorización. Un arranque con nueva época exige reconciliación y habilitación explícita antes de otra entrega.

El acta protegida recoge entorno, SHA/digest, hora UTC y zona, responsable, evidencia del roster sin identidades, correlación redactada de una ocurrencia, estado de Telegram, resultado de teléfono por separado, resultado de revocación y cierre de rollback. Excluir token, desafío, IDs de chat/persona en el acta compartida, cuerpos y capturas con datos de cuenta. Mantener el acceso delegado de [#387](https://github.com/juangcarmona/domusmind/issues/387) como una aceptación independiente.

[Política de operación y recuperación](../docs/architecture/08-crosscutting-concepts/telegram-safety-and-delivery.md) · [Bot API](https://core.telegram.org/bots/api#getchatmember)

| Campo de acta | Registro |
| --- | --- |
| Preflight y convocatoria | SHA, digest, imagen anterior, entorno, ventana UTC/IANA, responsables y autorización. |
| Audiencia y trabajo | Atestación completa, época, recuento, concesión y marca de ocurrencia por referencias redactadas. |
| Resultado automático | `Confirmed`, `Uncertain`, `Skipped` u otro estado observado, hora UTC y número de intentos. |
| Participante en teléfono | `recibido una vez`, `no observado` o `duplicado`, hora, etiqueta de dispositivo y confirmación de la persona. Simulado y conectado llevan resultados distintos. |
| Cierre | Revocación o cambio de audiencia, pausa, deshabilitación, salud tras rollback e incidencias aún abiertas. |
