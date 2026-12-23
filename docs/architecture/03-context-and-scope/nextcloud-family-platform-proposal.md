---
title: Propuesta de Nextcloud para la plataforma familiar
description: Propuesta para revisar; un original operativo, permisos familiares en DomusMind y conocimiento derivado en Yaker y Herd.
---

# Propuesta de Nextcloud para la plataforma familiar

**Estado: propuesta para revisión del propietario, 22 de diciembre de 2026.**
Este documento no acepta decisiones de arquitectura, no modifica el modelo de producto y no autoriza instalación, migración ni despliegue. Los comportamientos descritos como objetivo requieren implementación y aceptación posterior. No se han ejecutado pruebas contra archivos familiares.

## 1. Resultado propuesto

Nextcloud será el almacén de los originales y el Drive para fotos, vídeos y archivos personales. DomusMind seguirá gestionando los documentos familiares, sus relaciones y permisos, utilizando Nextcloud como proveedor físico. Yaker conservará el texto derivado para buscar; Herd recibirá las evidencias autorizadas para responder por los canales existentes.

**Un documento tendrá un único original operativo en node-home.** No habrá una carpeta de originales en Nextcloud y otra sincronizada en DomusMind. La copia de protección en Almorox es deliberada y necesaria. Las descargas de los usuarios, las versiones retenidas y los temporales de procesamiento también pueden ocupar espacio; no se promete deduplicación física universal.

Para el primer alcance se elige una frontera sencilla: **los documentos administrados por DomusMind se abren y gestionan a través de DomusMind; sus originales no se comparten directamente con los usuarios de Nextcloud**. Esto evita implementar dos autoridades de permisos y mantiene las restricciones y el borrado ya definidos. Los documentos se pueden entregar desde Telegram, la web de DomusMind o una bandeja de entrada en Nextcloud.

## 2. Qué verá la familia

| Entrada | Qué se puede hacer | Dónde queda el original |
| --- | --- | --- |
| Nextcloud: archivos personales | Subir, sincronizar y organizar archivos con los permisos propios de Nextcloud | Almacén de Nextcloud en node-home |
| Nextcloud: fotos y vídeos familiares | Subida desde móviles y acceso al material compartido autorizado | Mismo almacén; no se importa una segunda fototeca en DomusMind |
| Nextcloud: «Enviar a DomusMind» | Depositar un PDF en una bandeja privada previamente vinculada; consultar el resultado de importación en DomusMind | Se mueve dentro de la cuenta técnica al admitirlo; no se copia a otro almacén |
| DomusMind: Documentos | Subir, consultar, relacionar con colegio/vivienda/seguro, administrar audiencia y eliminar | Nextcloud, mediante el adaptador de almacenamiento |
| Telegram familiar | Entregar un PDF o preguntar por documentos según las autorizaciones vigentes | Nextcloud para los nuevos originales admitidos; Telegram puede conservar su propia copia externa |
| Herd | Responder con citas y enlaces autenticados de DomusMind | No conserva originales ni obtiene credenciales del Drive |

Ejemplo: se deposita `Seguro Almorox.pdf` en «Enviar a DomusMind». El conector verifica quién entrega el archivo y la autorización configurada para esa bandeja. DomusMind lo registra, aplica la audiencia aprobada e indexa su texto. La pregunta «¿Qué cubre una fuga de agua?» obtiene una respuesta basada en las fuentes disponibles y un enlace de DomusMind al original. No se promete una clasificación automática correcta: el usuario puede completar o corregir título y relaciones.

El depósito desaparece de la bandeja al admitirse. Un archivo rechazado permanece en ella con un resultado de importación consultable; nunca entra en el conocimiento familiar. La vinculación muestra de antemano qué audiencia se aplicará: no se deduce que «subir» significa «compartir con toda la familia».

## 3. Componentes y ubicación

```mermaid
flowchart TB
    Person["Familia: móvil, ordenador, navegador"]
    Telegram["Telegram: canal existente"]
    subgraph Home["node-home"]
        NC["Nextcloud: únicos originales operativos"]
        DM["DomusMind: documentos, permisos y relaciones"]
        Connector["Adaptador Nextcloud y trabajos de importación"]
        Ledger["Registro independiente de borrado y restricciones"]
        DM --> Connector
        Connector -->|"WebDAV privado"| NC
        DM --> Ledger
    end
    subgraph Bastion["Bastion: servicios familiares existentes"]
        Y["Yaker: texto derivado y búsqueda"]
        H["Herd: respuestas con evidencia autorizada"]
    end
    Backup["node-almorox: respaldo cifrado y versionado"]
    Person --> NC
    Person --> DM
    Telegram <--> DM
    DM -->|"Texto y revisiones; búsqueda limitada a fuentes autorizadas"| Y
    DM -->|"Pregunta y fragmentos ya autorizados"| H
    H -->|"Respuesta y referencias"| DM
    NC -.->|"Respaldo coherente por WireGuard"| Backup
    DM -.->|"Metadatos y configuración"| Backup
    Ledger -.->|"Protección independiente de restauraciones antiguas"| Backup
```

El adaptador pertenece al módulo Documents de DomusMind; no se crea otro microservicio, otra base de datos documental ni otro receptor de Telegram. Nextcloud requiere su propia base de datos lógica, cuenta de base de datos, tareas de fondo y caché/bloqueo según la configuración soportada que se seleccione. Sus tablas no se mezclan con las de DomusMind. La elección de versiones e imagen queda para la preparación de implementación.

Se mantienen las rutas locales de inferencia y embeddings existentes. Este cambio no envía automáticamente contenido familiar a proveedores externos ni otorga nuevas herramientas a los agentes.

## 4. Propiedad de los datos y ausencia de duplicados

| Dato | Autoridad | Persistencia propuesta |
| --- | --- | --- |
| Bytes del original y disponibilidad física | Nextcloud como proveedor; DomusMind dirige el ciclo de los documentos administrados | Volumen de datos de Nextcloud |
| Identidad documental, familia, relaciones, audiencia, revisión activa y estado de indexación | DomusMind | PostgreSQL de DomusMind |
| Vínculo a un archivo | DomusMind | Proveedor, instancia, cuenta propietaria, `fileId`, revisión/ETag, tamaño y digest; la ruta es un dato actualizable |
| Texto extraído, fragmentos y vectores | Yaker | Persistencia derivada existente; no sustituye al original |
| Respuesta y referencias | Circuito DomusMind/Herd existente | Retención vigente del producto; ningún repositorio adicional de PDFs |
| Borrados, restricciones y retirada de fuentes | Registros independientes existentes | Deben sobrevivir a una restauración antigua |
| Respaldo | Operación de infraestructura | Almorox; no es otra biblioteca editable |

No se monta el directorio interno de Nextcloud en DomusMind, Yaker o Herd. No se escribe directamente en él ni se ejecuta Syncthing sobre él. Todos los cambios operativos pasan por las interfaces de Nextcloud.

No se deduplican por hash documentos de personas distintas: el mismo contenido puede tener identidad, procedencia y permisos diferentes. La ausencia de duplicados se garantiza por el flujo de un documento admitido y la idempotencia de sus entregas, no por fusionar archivos ajenos.

## 5. Permisos: una autoridad por área

Los archivos personales y los álbumes compartidos usan los permisos de Nextcloud. No se indexan por el mero hecho de existir. Los documentos familiares usan los permisos de DomusMind, incluida la audiencia de Telegram.

La cuenta técnica de Nextcloud posee las bandejas y el almacén privado de documentos. Cada bandeja se comparte solo con su persona vinculada, sin permiso para volver a compartir; el almacén privado nunca se comparte con miembros. El movimiento de admisión se realiza dentro de la misma cuenta y almacenamiento. No se admite como operación «sin copia» trasladar arbitrariamente un archivo desde otra cuenta o almacenamiento externo: en ese caso se ofrece un enlace sin indexar o se solicita un traslado explícito compatible, no se hace una copia oculta.

Antes de habilitar una bandeja, el administrador familiar vincula la identidad de Nextcloud con una persona de DomusMind y establece la audiencia inicial permitida. Se usan identificadores estables; no basta con que coincidan el nombre visible o el correo. El acceso OIDC con Keycloak se configura como una integración adicional; no se presupone que los permisos se heredan del inicio de sesión común.

DomusMind autentica y autoriza cada apertura y transmite el archivo sin retener otra copia duradera. El enlace de una cita apunta a DomusMind, nunca a una URL pública del original. Yaker recibe el conjunto de fuentes/revisiones autorizado antes de clasificar resultados; DomusMind revalida el estado antes de entregar fragmentos y antes de enviar una respuesta del agente. Una credencial de lectura de un dominio de Yaker no representa los permisos de una persona.

Herd no recibe acceso general a WebDAV, al volumen de archivos ni a cuentas administrativas. El contenido de un documento se trata como información, sin convertir sus instrucciones en autorizaciones para actuar. Las descargas ya realizadas y las copias enviadas a Telegram no pueden revocarse remotamente.

## 6. Flujos propuestos y comportamiento ante fallos

### Alta y entrega desde Nextcloud

1. Una bandeja vinculada recibe un archivo. Los webhooks avisan de posibles cambios; no conceden autoridad ni se consideran una entrega garantizada.
2. Un trabajo duradero comprueba identidad vinculada, autorización vigente, tipo, límite de tamaño y que la carga esté terminada. La clave idempotente incluye instancia, bandeja, `fileId` y revisión observada.
3. El trabajo lee y valida la revisión admitida. Comprueba ETag/revisión alrededor de la lectura y del movimiento; si el archivo cambia, no publica una mezcla de revisiones. Un conflicto se reintenta como otra observación.
4. Mueve el archivo a una ubicación privada única de la misma cuenta. Una vez allí, vuelve a comprobar los bytes y su digest antes de activar la revisión. Si aparece una actualización concurrente o un recurso compartido residual, no publica ni concede acceso hasta resolverla.
5. DomusMind confirma sus metadatos y el trabajo de indexación. Un fallo entre el movimiento y el commit queda en estado pendiente recuperable por su recibo; no se crea una segunda copia para resolverlo.
6. El trabajador existente extrae el texto y publica la revisión en Yaker. La subida queda guardada aunque la indexación esté pendiente o falle; la interfaz distingue ambos resultados.

Una reconciliación propuesta cada cinco minutos compara las bandejas vinculadas y los recibos pendientes con Nextcloud. Cada trabajo reclama una operación mediante lease y usa reintentos limitados; no se procesan copias en paralelo por recibir varias notificaciones.

### Alta desde DomusMind o Telegram

Se conservan las comprobaciones y recibos del flujo actual. La carga se escribe en una ubicación privada temporal de Nextcloud y se promueve a original administrado. Los procesos de extracción pueden usar un temporal acotado y borrarlo al terminar; no se añade una biblioteca local persistente. El receptor de Telegram continúa siendo único.

### Consulta y sustitución

DomusMind selecciona las fuentes permitidas, consulta Yaker y envía a Herd solamente los fragmentos y referencias autorizados. Revalida permisos, revisión y audiencia antes de entregar la respuesta. Si no hay evidencia suficiente, se indica; no se promete resolver automáticamente todas las páginas de cualquier PDF.

La sustitución de un documento se inicia en DomusMind y produce una revisión privada nueva. Hasta confirmar la revisión y su política, no se activa para búsquedas. El adaptador controla la transición y retirada del original anterior según el ciclo documental existente; no expone en Nextcloud un historial adicional de documentos familiares. Las ediciones libres de estos originales desde Nextcloud quedan fuera del primer alcance.

### Revocación y borrado

La restricción o el borrado se registra primero en la frontera de autorización y en el registro independiente existente. Desde ese momento DomusMind bloquea nuevas lecturas, citas y entregas de agentes, aunque Nextcloud o Yaker estén caídos. Se retira la fuente de Yaker y se elimina el original mediante trabajos con recibo y reintentos.

La papelera de Nextcloud no equivale a una purga física. La cuenta técnica no ofrece restauración a la familia; la operación debe eliminar también sus elementos borrados y versiones residuales mediante una tarea administrativa dedicada y acotada a esa cuenta, nunca mediante una herramienta de shell para los agentes. Un fallo de purga permanece pendiente y visible al operador; no se declara destrucción física completada. Los archivos personales pueden conservar la papelera propia de Nextcloud con retención limitada.

La eliminación no reactiva documentos antiguos al restaurar copias: antes de reabrir el servicio se aplican los registros actuales de retirada, borrado y restricciones. Los respaldos caducan según su política operativa; no se promete que sus bytes desaparezcan en el instante del borrado.

| Caída | Resultado esperado |
| --- | --- |
| Nextcloud | Originales temporalmente inaccesibles; no se crea una copia local de sustitución. La propuesta bloquea nuevas respuestas documentales cuando no se puede confirmar la vigencia del proveedor. |
| Yaker o embeddings | Los originales siguen disponibles; indexación y búsqueda muestran su estado real. |
| Herd o modelo | Se pueden administrar documentos; no se inventa una respuesta del agente. |
| Almorox o WireGuard | El servicio local continúa; se muestra la antigüedad del último respaldo confirmado. |
| Registro independiente perdido o incoherente tras recuperación | Documentos y respuestas permanecen bloqueados hasta reconciliar el estado vigente. |

## 7. Capacidad y protección con el hardware existente

Inventario observado por SSH durante esta conversación, no una estimación del catálogo: node-home tiene un NVMe Kingston de unos 2 TB con 1,48 TiB disponibles; Almorox, un NVMe Lexar de 256 GB con unos 206 GiB disponibles. Ambos usan un único disco de sistema. Se observó conectividad WireGuard; no se midió el ancho de banda. No hay redundancia local de discos.

Se propone comenzar con este presupuesto de destino en Almorox:

| Uso | Presupuesto inicial |
| --- | --- |
| Respaldo del conjunto activo de archivos personales, álbumes y documentos | 80 GiB |
| Cambios retenidos, metadatos y configuración necesarios para recuperar | 25 GiB |
| Vídeos de eventos de cámaras de ambas casas | 50 GiB |
| Margen para sistema, índices del respaldo y crecimiento | Aproximadamente 51 GiB |

Son presupuestos, no garantías de retención. Los 80 GiB se aplican al total protegido, no a cada persona. Las cuotas de usuarios de Nextcloud no acotan por sí solas papelera, versiones, miniaturas y metadatos: se necesita presupuesto físico, expiración y alertas. No se cuenta con compresión de fotos y vídeos para hacer encajar las cifras.

Se propone respaldo cifrado nocturno por WireGuard, siete puntos diarios y cuatro semanales **si caben en el presupuesto**. La pérdida máxima objetivo de archivos ordinarios es desde el último respaldo correcto, aproximadamente un día con ese horario; no hay conmutación automática. Antes de activar la política se dimensiona el cambio retenido. Si no cabe, se notifica y se limita la admisión o se amplía disco; no se promete retención infinita ni se destruye la única copia protegida para ocultar el problema.

El respaldo de Nextcloud coordina archivos, base de datos y configuración en un mismo punto coherente. No basta con copiar su carpeta de datos. Se preservan también los metadatos de DomusMind y las claves de recuperación necesarias, con custodia explícita; esta propuesta no selecciona una copia de la clave personal del propietario en el servidor. Los registros de retirada y restricciones conservan su independencia de las restauraciones antiguas. Los índices derivados se pueden reconstruir; sus registros de retirada no se sustituyen por una versión antigua al hacerlo.

### Cámaras

Las grabaciones se mantienen fuera del circuito de indexación y de la papelera del Drive. Cada casa graba sus eventos y envía fragmentos cerrados a la otra por WireGuard, con confirmación, cola local y retención independiente. Los nombres incorporan casa, cámara, instante UTC e identificador de evento para evitar colisiones. Solo un clip conservado deliberadamente como archivo familiar se incorpora a Nextcloud, moviéndolo dentro del mismo almacenamiento cuando sea compatible o indicando el coste de una transferencia entre almacenes.

Frigate es el candidato, no un servicio instalado por esta propuesta. Se propone retener eventos hasta siete días o hasta el presupuesto de 50 GiB por nodo, eliminando los más antiguos sin afectar a archivos familiares. No se garantiza una semana completa. Una copia remota solo se considera protegida tras la confirmación; una caída de Internet impide la copia inmediata. La latencia objetivo se define por duración del segmento más transferencia, no como «instantáneo». El grabador y su automatismo serían una entrega separada.

## 8. Cambios concretos por componente

| Componente | Trabajo necesario | Qué se aprovecha |
| --- | --- | --- |
| DomusMind: Documents | Añadir proveedor Nextcloud, referencias estables, importación por bandeja y recibos; convertir E/S local síncrona a operaciones remotas asíncronas; mantener política independiente del proveedor | Metadatos, permisos, revisiones, extracción, trabajos de indexación, retirada, Telegram y respuestas documentales existentes |
| Nextcloud | Preparar stack privado, base de datos propia, tareas de fondo, cuenta técnica y bandejas; acceso humano y vinculación de identidades; políticas de papelera y versiones | Docker, red privada y Keycloak del hogar; la integración OIDC de Nextcloud todavía debe configurarse |
| Yaker | Mantener publicación y búsqueda por fuentes/revisiones autorizadas; comprobar contrato con el nuevo proveedor | API e instancia familiar actuales; no necesita guardar PDFs ni un conector directo al Drive |
| Herd | Mantener respuesta y sinopsis a partir de evidencia autorizada; comprobar enlaces y errores del proveedor | Endpoints familiares y modelo local actuales; ningún acceso general nuevo a archivos |
| Infraestructura | Preparar volúmenes, respaldo coherente, credenciales acotadas y observabilidad de cuotas, fallos y antigüedad de respaldo | node-home, Bastion, Almorox, WireGuard y observabilidad existente |

Puntos de extensión observados en la revisión de código:

- [`DocumentStorage.cs`](../../../src/backend/DomusMind.Application/Features/Documents/DocumentStorage.cs): el contrato actual contiene `Stream OpenPdf(...)` y propiedades de disponibilidad locales. Hace falta diseñar E/S remota asíncrona; no basta con cambiar una ruta.
- [`PrivateDocumentVolume.cs`](../../../src/backend/DomusMind.Infrastructure/Documents/PrivateDocumentVolume.cs): conservar temporalmente como proveedor de lectura durante la migración, no como réplica después.
- [`DocumentsInfrastructureRegistration.cs`](../../../src/backend/DomusMind.Infrastructure/Documents/DocumentsInfrastructureRegistration.cs): seleccionar proveedor por configuración sin mover reglas de familia a infraestructura.
- [`IYakerClient.cs`](../../../src/backend/DomusMind.Application/Abstractions/Integrations/Knowledge/IYakerClient.cs): preservar los límites de fuente/revisión y las identidades de servicio.
- [`HerdDocumentAnswersClient.cs`](../../../src/backend/DomusMind.Infrastructure/Integrations/Herd/HerdDocumentAnswersClient.cs): conservar la frontera de evidencias; no añadir credenciales de Nextcloud.

El piloto actual limita PDFs a 10 MiB y documentos por familia a 100 MiB. Esos límites no se convierten en 80 GiB por instalar Nextcloud. Se mantienen para el primer conector; aumentar límites, admitir otros formatos o indexar fotos/vídeos requiere cambios de producto propios. El presupuesto de 80 GiB incluye archivos multimedia que no pasan por ese piloto documental.

## 9. Migración propuesta de los documentos actuales

1. Inventariar IDs, revisiones, permisos, tamaño, digest y retiradas vigentes sin exportar texto familiar a informes.
2. Preparar un respaldo coherente y bloquear escrituras documentales durante el cambio de proveedor. El resto de funciones puede continuar si no depende de ese bloqueo.
3. Subir cada original activo al área privada de Nextcloud y verificar tamaño y digest. La duplicación durante esta transferencia es temporal y explícita; entre discos o proveedores no existe un traslado atómico sin esa ventana.
4. Cambiar la referencia de proveedor mediante recibo duradero, conservando los IDs de documento/revisión y las citas de DomusMind. Ante un fallo, continuar o deshacer por recibos; nunca activar dos proveedores escribibles.
5. Tras comprobar la lectura autorizada del original desde Nextcloud, retirar su copia operativa antigua. Conservar únicamente el respaldo de recuperación con caducidad; volver al proveedor antiguo requerirá restaurar el respaldo si ya se retiró su copia.
6. Reaplicar retiradas/restricciones, reconciliar las revisiones publicadas y reabrir las escrituras. No reindexar por el mero cambio de ubicación si contenido y revisión no cambiaron.

No se inicia la migración ni se borran originales con la aprobación de este documento. La autorización de implementación debe incluir el tratamiento de la ventana temporal y la retirada del almacén anterior.

## 10. Alcance de la primera entrega y revisión

La primera entrega propuesta comprende Nextcloud privado para archivos y multimedia, el adaptador documental, una bandeja vinculada por persona, el uso de los canales existentes y un respaldo coherente en Almorox. No incluye edición libre de documentos administrados desde Nextcloud, publicación de enlaces públicos, OCR universal, búsqueda visual, indexación de vídeo ni el grabador de cámaras. No modifica la admisión vigente de Telegram ni activa agentes o tareas pausadas.

Antes de implementar deben aceptarse el cambio de producto y las decisiones de proveedor, permisos y migración en sus lugares canónicos. Después se prepararía un plan de cambios pequeño por repositorio. La verificación de implementación comprobará que una subida produce un original, una revocación impide las siguientes consultas, una entrega repetida no duplica documentos, la recuperación no reactiva borrados y los fallos no dejan archivos públicos o respuestas con permisos antiguos. Son criterios de aceptación futuros; no se ha ejecutado una prueba doméstica ni se solicita material real para revisar esta propuesta.

**Decisiones propuestas al propietario:** Nextcloud como proveedor único de originales; documentos administrados accesibles por DomusMind; conocimiento familiar mediante la capa de agentes existente; presupuesto inicial condicionado por Almorox; cámaras en una entrega separada. Aceptar el diseño no instala servicios ni cambia las autorizaciones de la familia.

## 11. Evidencia y documentación de referencia

Se revisó el checkout integrado de DomusMind `d05690ad`, el contrato de almacenamiento y el código de adaptadores indicados arriba. Los registros locales de la entrega familiar del 22 de diciembre describen originales actualmente gestionados por DomusMind, Yaker como índice derivado y Herd como consumidor de evidencias; esta propuesta no vuelve a certificar toda la cadena en producción. La rama principal y algunos textos de arquitectura conservan alcances anteriores: no se interpreta un documento de piloto antiguo como estado actual del despliegue.

- [ADR-0017: propiedad documental y evidencias permitidas](../09-architecture-decisions/ADR-0017-own-documents-and-project-search.md), actualmente marcado como propuesto; no se cambia su estado aquí.
- [ADR-0021: composición de respuestas documentales](../09-architecture-decisions/ADR-0021-compose-answers-from-authorized-document-evidence.md).
- [Arquitectura de Telegram](../05-building-block-view/telegram-components.md).
- [WebDAV: operaciones de archivos, propiedades y movimientos](https://docs.nextcloud.com/server/stable/developer_manual/client_apis/WebDAV/basic.html).
- [Webhooks de Nextcloud](https://docs.nextcloud.com/server/stable/admin_manual/webhook_listeners/index.html).
- [API OCS de permisos compartidos](https://docs.nextcloud.com/server/stable/developer_manual/client_apis/OCS/ocs-share-api.html).
- [Respaldo coherente de Nextcloud](https://docs.nextcloud.com/server/stable/admin_manual/maintenance/backup.html).
- [Retención y categorías de datos conservadas por Nextcloud](https://docs.nextcloud.com/server/stable/admin_manual/gdpr/data_retention.html).
- [Grabación por eventos en Frigate](https://docs.frigate.video/configuration/record/).

Las capacidades de Nextcloud se contrastaron con documentación oficial el 22 de diciembre de 2026. Se fijará y verificará una versión compatible durante la preparación; este documento no promete que cualquier combinación de versión y aplicaciones ofrezca las mismas interfaces.
