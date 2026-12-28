# Documentos en el móvil

Propuesta de diseño para [CHG-HOUSEHOLD-DOCUMENTS-001](../../../change.md), basada en el [sistema de superficies de DomusMind](../../../../../../../design/surface-system.md). Conservar la barra superior, búsqueda y lista compacta. Abrir la ficha como pantalla apilada en el móvil y como inspector en escritorio. La acción Atrás conserva filtro, resultados y posición. La entrada «Documentos» vive en el menú autenticado del piloto.

## Subir y abrir el menú

1. **Documentos → Añadir → Subir PDF.** Abrir el selector del sistema. Al elegir [Menú de enero, ejemplo](menu-enero-sintetico.pdf), pedir título y permitir indicar el mes. Mostrar el nombre seleccionado antes de enviar.
2. **Quién puede abrirlo.** La selección inicial propuesta es «Solo tú». Confirmar esa opción o elegir miembros concretos. Mostrar la selección junto a «Guardar documento».
3. **Subiendo → Validando → Guardado.** Anunciar cambios con un estado accesible. Mientras se valida, la ficha provisional pertenece al uploader y el original permanece inaccesible. Un fallo conserva los campos y ofrece reintentar con la misma intención o elegir un archivo. Tras guardar, la nueva ficha muestra título, mes y audiencia.
4. **Buscar «menú enero» → Abrir PDF.** La acción principal obtiene la revisión activa mediante una ruta autenticada. El piloto usa el visor del dispositivo a partir de una descarga autorizada. Ofrecer «Descargar PDF» si el sistema no tiene visor. Una revocación exige cerrar futuras lecturas y evitar copias en caché compartida. Una descarga previa queda en el dispositivo.

## Registrar un enlace

Desde «Añadir → Enlace externo», pedir título, URL HTTPS y audiencia. Mostrar el dominio en la ficha autorizada y «Abrir en el proveedor». El proveedor aplica su propio inicio de sesión o permiso. DomusMind guarda el enlace y su política de visibilidad. El servidor no visita la URL ni genera miniaturas. Usar `<https://example.org/menu-enero.pdf`> como dato de formulario. Para probar el permiso externo, sustituirlo por una URL sintética de un proveedor de pruebas con sus propias cuentas.

## Entrega posterior · asociar un documento a un activo

Una vez disponible el activo autorizado de #235, en «Mis cosas → [activo] → Documentos → Asociar existente», el selector muestra solo Documentos elegibles para el miembro actual. Tras elegir uno, confirmar el vínculo y mantener su audiencia. La tarjeta del activo muestra el título y el enlace solo si el miembro puede descubrir ambos. Si pierde acceso a uno, desaparecen la tarjeta y cualquier contador que revelaría el vínculo. «Quitar vínculo» elimina la relación y vuelve a la ficha del activo. El documento sigue en su biblioteca. El menú del colegio se deja sin activo. Para probar el caso positivo, asociar el enlace externo que describe la bicicleta de prueba o usar el mismo PDF como manual sintético de un activo de pruebas.

## Aceptación propuesta

Usar dos sesiones independientes de un hogar de prueba. A puede añadir y administrar documentos. B empieza sin acceso al PDF ni al enlace. Para la entrega posterior, ambos pueden consultar el activo de prueba. Para revisar el permiso del proveedor, conceder a B el enlace en DomusMind y denegarle la apertura en el proveedor. En una segunda pasada, concederle acceso al proveedor y verificar la apertura.

| Paso | Evidencia esperada |
| --- | --- |
| A sube el menú como privado. B busca «menú» y sigue un enlace directo en su propia sesión. | A abre el PDF con el texto correcto. B obtiene un resultado vacío y una respuesta genérica de recurso no disponible. No se divulgan nombre, ruta interna ni existencia. |
| A concede lectura del PDF a B. B vuelve a abrirlo y prueba administrar permisos. A retira el acceso. | B lee la misma revisión mientras la concesión está vigente y carece de controles de administración. Tras la retirada, la biblioteca y nuevas descargas vuelven a denegar. |
| A registra una referencia externa y concede a B acceso al registro. | A abre el enlace en el proveedor. B distingue el registro visible de la descarga denegada por el proveedor. Conceder permiso allí permite abrir sin alterar la política de DomusMind. |
| Se corta la primera carga. Después se interrumpe una sustitución de un PDF guardado. | La carga cortada no crea un original disponible. Reintentar no crea duplicados. Tras fallar el reemplazo la revisión anterior sigue disponible con los permisos vigentes. |
| Se restaura PostgreSQL y el volumen desde el mismo punto lógico en otro entorno. | Coinciden revisiones y bytes. Las revocaciones se aplican antes de servir. Faltantes quedan indisponibles. Ningún enlace interno expone una ruta física. |

En la entrega posterior de asociación, A enlaza la referencia a una bicicleta de prueba. B ve el activo y solo los documentos autorizados para B. Al quitar el vínculo, el registro sigue disponible en Documentos y el original permanece en el proveedor. Este escenario depende de [#252](https://github.com/juangcarmona/domusmind/issues/252) y [#362](https://github.com/juangcarmona/domusmind/issues/362).

Probar en pantallas de 360 y 430 px, además de teclado y lector de pantalla. Mantener el foco al regresar de la ficha y anunciar progreso, errores y permisos sin depender del color. La aceptación conectada depende del código de [#249](https://github.com/juangcarmona/domusmind/issues/249), [#251](https://github.com/juangcarmona/domusmind/issues/251) y [#254](https://github.com/juangcarmona/domusmind/issues/254). El diseño y el archivo de prueba no acreditan el recorrido ejecutado.
