# Cualificación del piloto sintético de Documentos

Este corte implementa el recorrido de prueba del [Product Change](../change.md) y el [ADR-0017 propuesto](../../../../../architecture/09-architecture-decisions/archive/ADR-0017-own-documents-and-project-search.md). El dueño del documento registra título y procedencia, guarda un PDF o un enlace HTTPS, busca por título y elige qué miembros con acceso al hogar pueden leerlo. El permiso de gestión corresponde al dueño. La sesión de cada miembro se verifica en cada lectura y descarga. Una operación que empezó antes de la revocación puede haber entregado bytes al cliente.

## Entorno del ensayo

- Crear un directorio dedicado al volumen con modo `0700` y dueño igual al usuario del backend Linux. Usar una ruta absoluta, sin enlaces simbólicos en la ruta y fuera de la raíz pública. Crear aparte un spool privado para el formulario ASP.NET.
- Configurar `Documents__Enabled=true`, `Documents__PrivateRoot=<volumen privado>` y `ASPNETCORE_TEMP=<spool privado>`. El acceso por defecto está desactivado. Montar el mismo volumen para todas las instancias escritoras del piloto y usar la misma base PostgreSQL. Mantener el volumen y el spool fuera del proxy estático.
- Aplicar la migración `20261221230100_HouseholdDocumentsPilot` a una base aislada. El backend usa sus migraciones habituales al arrancar. La migración solo añade `household_documents`, `household_document_revisions` y `household_document_grants`.
- Verificar el límite del proxy para aceptar un cuerpo multipart de hasta 10 MiB + 64 KiB. Prever 100 MiB de archivos promovidos por hogar, una fase privada de hasta 10 MiB extra bajo el bloqueo de escritura del hogar y espacio para el spool HTTP, que recibe solicitudes antes de procesar el agregado. El cómputo incluye versiones retenidas y archivos huérfanos. El máximo de páginas del piloto es 200. Las referencias HTTPS conservan metadata y proveedor sin que DomusMind solicite el enlace.
- La validación estricta de PDF analiza su estructura en el proceso web de forma síncrona. El paso de análisis no tiene aislamiento ni cancelación interna. El piloto usa exclusivamente PDF sintéticos. Antes de admitir originales reales hay que decidir el tratamiento de contenido activo, aislamiento y límites de CPU/memoria, escaneo o cuarentena, límites y retención definitivos. La admisión de archivos reales requiere decidir también el examen antivirus.

La pantalla móvil es `/documents`. La API autenticada parte de `/api/families/{familyId}/documents`. Admite `GET` con `title` y `offset`, `GET /{documentId}`, `POST /pdf`, `POST /external`, `GET /{documentId}/pdf`, `PUT /{documentId}/pdf` y `PUT /{documentId}/readers`. El PDF vigente viaja como adjunto y la aplicación usa el visor del dispositivo para abrirlo. Una cita a una revisión anterior devuelve 409 al descargar. Los bytes anteriores se conservan para custodia y restauración según el corte, sin explorador de historial ni acciones de archivo, restauración o borrado del documento. Los reintentos de carga o sustitución usan el mismo `requestId`. Los cambios incluyen `expectedVersion` para rechazar una edición que perdió la carrera.

## Respaldo, recuperación y reversión

1. Parar las escrituras y descargas del piloto antes de capturar el respaldo. Guardar PostgreSQL y el volumen juntos, con un identificador de corte común. El spool se puede recrear vacío.
2. En un entorno separado, restaurar la base y el volumen bajo el mismo identificador. Comparar por hogar las parejas `family_id` y `household_document_revisions.id` del manifiesto con `<family_id sin guiones>/<id sin guiones>.pdf`. Comprobar modo, longitud y SHA-256 de cada versión registrada. Conservar todas las versiones registradas durante el ensayo.
3. Con las escrituras detenidas y tras confirmar que la base es el corte correcto, clasificar como huérfanos los ficheros sin fila y las etapas temporales. Guardar un respaldo antes de retirarlos de la cuota. Un fallo de commit posterior a la promoción puede dejar un original sin fila. Queda inaccesible y se conserva en disco hasta la conciliación. Un original registrado ausente o con una longitud distinta produce indisponibilidad en la descarga. El estado separa la habilitación de Documentos de la disponibilidad del volumen. La ficha, el enlace HTTPS y el cambio de permisos siguen operativos cuando falla el volumen.
4. Antes de abrir lecturas, conciliar cambios de permisos posteriores al respaldo, probar la matriz de dos miembros, y comprobar en otro directorio una descarga que falla cuando falta el original. Si se activó un índice, reconciliar revisiones y retiradas con el diario de Yaker antes de volver a ofrecer búsqueda de contenido. El respaldo de originales se toma del volumen privado y de PostgreSQL.
5. Para revertir el despliegue piloto, desactivar `Documents__Enabled` y restaurar la imagen anterior coordinada. Conservar el respaldo y el volumen. Volver a una base previa a la migración elimina las filas del piloto y exige autorización independiente.

Quedan por decidir retención, archivo, borrado, salida del dueño, recuperación habitual, RPO/RTO y registro de infraestructura. El operador necesita una ubicación en el servidor de casa, UID/GID, espacio para original y spool, un corte de restauración conjunto y un entorno de cualificación separado. La asociación ya está cualificada con un activo autorizado del mismo hogar en el candidato. La aceptación del flujo de #252 y su proyección siguen pendientes. [PR #246](https://github.com/juangcarmona/domusmind/pull/246) · [#252](https://github.com/juangcarmona/domusmind/issues/252) · [#255](https://github.com/juangcarmona/domusmind/issues/255)

En la copia sintética de PostgreSQL 17 y del volumen privado se verificaron los hashes, longitudes y permisos de las dos versiones conservadas. Al reiniciar la copia, A abrió la revisión vigente y B recibió una denegación para ficha y descarga tras la revocación. El enlace registrado durante la caída del volumen seguía disponible para A. La prueba cubre la revocación incluida en el corte. La conciliación de revocaciones posteriores al respaldo requiere el registro de operación aplicable antes de abrir lecturas.

## Repetición móvil

En un backend local y una base dedicados al ensayo, crear la familia en español y provisionar dos cuentas `@example.invalid`. La persona A sube y gestiona. La persona B tiene acceso al hogar y recibe acceso al PDF durante el ejercicio. El script comprueba subida y descarga del menú, búsqueda por título, contrato y factura generados durante la prueba, registro de enlace externo, concesión, reemplazo y revocación.

```bash
DOCUMENTS_PILOT_ORIGIN=<http://127.0.0.1:5325> \
DOCUMENTS_OWNER_EMAIL=doc-owner@example.invalid \
DOCUMENTS_READER_EMAIL=doc-reader@example.invalid \
node scripts/documents-browser-qualification.mjs
```

Pasar las contraseñas sintéticas al proceso en `DOCUMENTS_OWNER_PASSWORD` y `DOCUMENTS_READER_PASSWORD`. Elegir `DOCUMENTS_READER_DISPLAY` si la segunda cuenta tiene otro nombre visible. Si Playwright necesita un Chromium instalado fuera de su ruta por defecto, pasar `DOCUMENTS_TEST_CHROMIUM`.

## Búsqueda de contenido opcional

La búsqueda por título consulta PostgreSQL. «Buscar dentro de los PDF» usa Yaker cuando el piloto de índice está configurado. El dueño puede activar el índice al subir el PDF o desde su ficha, comprobar una publicación pendiente y retirar texto del índice. Las referencias externas siguen la búsqueda por título. Cada cita muestra el documento, la revisión del archivo y las páginas del pasaje. La ruta de descarga acepta la revisión exacta de la cita y comprueba la autorización y la revisión vigente de nuevo.

La interfaz usa `GET` y `POST /{documentId}/index` y `POST /search/content` bajo la ruta de Documentos. La respuesta identifica vacío, incidencias de disponibilidad y permisos en el canal de DomusMind. El transporte de Yaker, los pares exactos y sus límites se rigen por el [contrato candidato de índice restringido](../../../../../integrations/yaker-household-document-candidate.md).


## Asociación con Mis cosas

Después de integrar la base de activos #357, el propietario del documento puede asociarlo a un activo vigente del mismo hogar desde su ficha. Desde Mis cosas se abre un listado filtrado por activo que usa las concesiones vigentes de Documentos. Desvincular conserva el original, las revisiones y los permisos. Archivar un activo conserva la asociación existente. La asociación funciona también para referencias HTTPS y no publica el archivo ni su procedencia a personas sin una concesión.

El interruptor de instalación `Documents__Enabled` habilita los recorridos privados de Documentos. Los ensayos emplean únicamente archivos sintéticos. Antes de promover, coordinar respaldo coherente de PostgreSQL y volumen, restauración probada y aislamiento del spool y originales. El parser verifica estructura y admite un tamaño limitado. El análisis del PDF sigue siendo síncrono y la validación estructural no aporta análisis antimalware. Un PDF sin texto extraíble queda disponible en Documentos por título y como descarga.

El coordinador verificó también un PDF sintético de una sola imagen desde el móvil. La descarga conservó exactamente los bytes, la búsqueda por título encontró el documento y el índice comunicó «no contiene texto extraíble». El análisis estructural con PdfPig es síncrono, sin aislamiento interno ni escaneo de malware. Acordar la custodia real, la retención y la protección de bytes y derivados en reposo antes de admitir originales del hogar.
