# Leer la Agenda compartida por Telegram

En el receptor actual, escribe «Hey, @usuario_del_bot! ¿Qué hay hoy?» y selecciona el bot en el selector de Telegram. El lector resuelve «hoy» como fecha civil en la zona del hogar consentida y usa la proyección tipada de Agenda de DomusMind que también alimenta la publicación determinista. Revalida persona, permiso y audiencia antes de entregar.

El candidato local presenta esa proyección como texto en Telegram con fecha en español, «Todo el día», «Por hora» y, si hacen falta, «En curso» y «Sin hora». Cada línea conserva su origen como plan, tarea o lista. La respuesta se atribuye a DomusMind e incluye un enlace a la misma fecha de la Agenda autenticada. Esta es la adaptación al canal de un resultado estructurado e interactivo. El `agenda_get` MCP existente entrega contenido estructurado a su cliente autorizado. La capacidad delegada `mcp.agenda.read` de Herd para menores tiene otra audiencia y conserva su propio alcance.

## Cobertura y paridad

| Visibilidad | Qué se puede demostrar hoy |
| --- | --- |
| Proyección Telegram compartida | Planes nativos programados, tareas pendientes fechadas y elementos temporales de listas compartidas. Con alcance «todos los recursos compartidos» incluye entradas nuevas que cumplan las reglas. Las exclusiones, límite de 20 y aviso de corte se conservan. |
| Agenda del navegador | Compone también fuentes como rutinas, planificación de comidas y notas de la cronología. El contrato de Telegram actual deja esas fuentes fuera de alcance. Las entradas externas personales son del titular. |
| Paridad propuesta | Reusar la semántica de la Agenda web fuente a fuente con una proyección validada para toda la audiencia. Definir qué campos de rutinas, comidas y notas son compartibles y cómo continuar un día que supera el presupuesto de Telegram. La respuesta parcial debe indicarlo y ofrecer el enlace fechado. |

Invocar el endpoint web o MCP con la sesión de quien pregunta no acredita permiso para todos los destinatarios. Mantener la proyección de grupo y sus filtros hasta que cada ampliación esté aprobada. La política de calendario personal sigue en el contexto de la fuente. En una falta de autorización no se responde con contenido. Si una lectura del día falla temporalmente pero la audiencia sigue vigente, se comunica «La Agenda no está disponible». Un conjunto autorizado acreditado como vacío dice «No hay entradas compartidas para este día».

## Reproducción sintética

Con `DOMUSMIND_TEST_POSTGRES` contra PostgreSQL local desechable y sin Telegram conectado:

```bash
dotnet test tests/backend/DomusMind.Infrastructure.Tests --filter FullyQualifiedName~TelegramReadAnswerPostgreSqlTests
```

- A las 23:10 UTC del día anterior, la mención con «¿Qué hay hoy?» devuelve la fecha civil siguiente de Madrid. Incluye un plan de todo el día, uno por la tarde y uno nuevo por la mañana añadido después del alta. Se ordenan por hora, excluyen mañana y el control externo privado, y enlazan a la fecha en DomusMind.
- La publicación pausada no impide la consulta. La prueba de alcance granular anterior sigue verificando que un permiso heredado no se amplía. La prueba de fallo sintético distingue ausencia de filas de un timeout de la proyección.
- El texto literal «Hey, Herd! ¿Qué hay hoy?» y el texto con aspecto de mención pero sin entidad de Telegram no abren lecturas. El alias literal sería una propuesta separada con un marcador inequívoco, pruebas de citas, reenvíos y otros bots, y descarte temprano de conversación ordinaria.

## Camino de capacidades

La dirección es invocar operaciones de DomusMind de forma natural, con contratos tipados, permisos propios y resultados legibles. Entregar cada operación con su condición de audiencia, manejo de resultado vacío o fallo y pruebas de autorización.

| Entrega | Alcance |
| --- | --- |
| Agenda | Pregunta explícita y publicación voluntaria bajo el consentimiento de Agenda compartida propuesto. Completar paridad por fuente tras revisar divulgación. |
| Tareas | La lectura vigente cubre pendientes autorizadas. Revisar la selección de fecha y visibilidad antes de ampliar consultas. |
| Listas | La lectura vigente cubre listas compartidas autorizadas y sus elementos. Excluir listas privadas y revisión independiente antes de escribir. |
| Áreas | La lectura vigente cubre áreas activas autorizadas y responsable principal. La edición requiere su propia operación y confirmación. |
| Mutaciones | Las peticiones del canal conducen al Inbox autenticado actual. Una operación futura de alta o cambio tendría que exigir las mismas autorizaciones y confirmaciones de DomusMind, con resultado verificable. |

Los permisos de Agenda no añaden Tareas, Listas o Áreas como operaciones, acceso general a documentos privados ni acceso al espacio de operador de Herd. Una futura delegación a un agente requiere selección expresa, ámbito mínimo y revalidación del destino.
