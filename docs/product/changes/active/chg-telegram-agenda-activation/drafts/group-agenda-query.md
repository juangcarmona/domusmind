# Consulta explícita de Agenda en el grupo

En el receptor actual, el texto original de un humano vinculado debe venir con la entidad Telegram de mención del bot emparejado, o una mención por ID que coincida. Escribe «Hey, @usuario_del_bot! ¿Qué toca hoy?» eligiendo el bot real en el selector de Telegram. También sirve «@usuario_del_bot ¿Qué toca hoy?». La pregunta consulta el día civil de la zona consentida. Una concesión de lectura de Agenda válida para el grupo es un requisito distinto del trabajo programado. La respuesta va al mismo grupo y muestra el día, las entradas autorizadas y «DomusMind · consulta directa». No necesita un LLM.

## Reproducción sintética

La prueba `WhatIsOnTodayRequiresTheRealMentionAndReadsOnlyThePermittedCivilDay` entrega actualizaciones sintéticas al procesador de ingreso que usa el receptor actual. Usa un reloj a las 23:10 UTC con fecha civil del día siguiente en Madrid, PostgreSQL desechable y el transporte de salida simulado.

| Entrada | Resultado comprobado |
| --- | --- |
| `Hey, @fixture_bot! ¿Qué toca hoy?` con entidad de mención | Una respuesta al mensaje en el grupo, con fecha 22 y zona Europe/Madrid. Devuelve el plan permitido. Omite el plan de fuera del alcance, el día siguiente y la entrada externa. Cero inferencias. |
| `Hey, Herd! ¿Qué toca hoy?` como texto ordinario | Cero ejecuciones, lecturas de Agenda y envíos. |
| Texto que parece una mención, sin entidad, o una mención a otro bot | Se descarta antes de leer Agenda. |

```bash
dotnet test tests/backend/DomusMind.Infrastructure.Tests --filter FullyQualifiedName~WhatIsOnTodayRequiresTheRealMentionAndReadsOnlyThePermittedCivilDay
```

Definir `DOMUSMIND_TEST_POSTGRES` contra PostgreSQL local desechable y comprobar que la prueba no se omite. La verificación sintética no acredita acuse de Telegram ni recepción en un teléfono. [Comportamiento aceptado](../../../../../../openspec/specs/telegram/spec.md#requirement-process-actual-mentions-and-discard-ordinary-conversation)

## Conversación más amplia

Para Agenda basta el lector directo y la mención. El asistente ya tiene una vía de inferencia explícitamente consentida para peticiones compatibles, con contexto compartible y sin historial de grupo. Para invocar a un agente concreto de Herd harían falta una selección explícita de agente, una operación con permisos y atribución, minimización de contexto, un contrato de salida y una nueva comprobación de la audiencia antes de entregar. La vía delegada de #387 es privada y por persona. Su concesión no autoriza divulgar esa Agenda a un grupo. Mantener el receptor actual y la ruta directa disponible.

Si Juan prefiere que la cadena literal «Hey, Herd» actúe como llamada, hace falta otro cambio de producto. Una alternativa para revisar sería un comando de Agenda reservado y dirigido al bot, con una entidad de comando de Telegram. Una frase libre por sí sola puede aparecer en conversación ordinaria. Cualquier activador nuevo debe demostrar con pruebas que una cita, reenvío, texto ordinario, otro bot y nombre parecido no activan nada. La recomendación inicial es usar el selector de mención. La pregunta de recordatorios queda para un corte futuro tras elegir qué se quiere recordar, cuándo y a quién.
