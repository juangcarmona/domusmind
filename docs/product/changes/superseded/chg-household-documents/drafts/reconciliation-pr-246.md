# Revisión localizada contra el PR #246

Repositorio `juangcarmona/domusmind`, ID `1176806574`. Head del PR abierto y en borrador `bb834cd71eaa26ed871c2a4573e43bce41d15b17`. Base del PR `b4f77ad01ca87d2de33682d24ea2b7eee9e4cb15`. Modelo aceptado revisado en `a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7`. El destino de revisión es la propuesta existente. [PR #246](https://github.com/juangcarmona/domusmind/pull/246) · [Decisión de producto #247](https://github.com/juangcarmona/domusmind/issues/247)

```bash
git diff --binary bb834cd71eaa26ed871c2a4573e43bce41d15b17 HEAD -- docs/product/changes/active/chg-household-documents
```

| Diferencia frente al head del PR | Disposición candidata |
| --- | --- |
| Contexto e IDs del PR | Reutilizar `CHG-HOUSEHOLD-DOCUMENTS-001` y los artefactos de Document, versión, concesión y asociación. La modificación propuesta de alcance añade Documentos a la base vigente. La restricción general hogar-primero ya admite ese mismo límite de membresía y se conserva en su redacción aceptada. |
| Primer recorrido | Biblioteca autenticada, subir PDF sintético, abrir la revisión autorizada, registrar enlace HTTPS, buscar por título y comprobar la audiencia. #249, #250, #251, #253 y #254 pueden entregar con dos miembros y sin entidades de Assets. |
| Cuidado del contexto | #360 conserva el papel de referencias de Household Assets. Para un vínculo a un Documento, #252 ya cuenta en el candidato sintético con un activo resuelto y autorizado y vista en #362. El producto puede aceptar esa extensión por separado. El documento y el activo mantienen sus propias reglas de acceso y ciclo de vida. |
| Reconciliación de la base | La consolidación de tres ideas repetidas en Roadmap se revisa como cambio de borrador en esta rama. El ADR-0017 de ArcShape contiene la propuesta de custodia. Revisar esas dos piezas junto con el delta de Documentos después de actualizar el PR a la base vigente. |

## Decisiones para cerrar #247 y #248

Las cifras son propuestas para el ensayo sintético. Requieren decisión antes de convertirlas en límites del producto.

| Decisión | Candidato y prueba |
| --- | --- |
| Formato y cuotas | Un PDF estructuralmente válido por carga, sin cifrar, hasta 10 MiB por archivo y 100 MiB por hogar de ensayo. Reservar cuota para cargas simultáneas y contar bytes en staging y versiones retenidas. El piloto acota proxy y streaming y valida estructura. Para archivos reales, acordar política de contenido activo, aislamiento, cuarentena o escaneo, además de cifras y presupuesto de retención. |
| Audiencia y proveedor | A confirma «Solo tú» o concede acceso a B. B puede leer durante la concesión y sigue sin administrar. A revoca y B pierde futuras búsquedas y descargas. Una referencia HTTPS permanece bajo autorización externa para abrir el original. Confirmar facultades de gestión, salida del uploader y posible acceso excepcional. |
| Ciclo de vida | El original solo se hace disponible tras persistir los bytes y registrar versión y concesiones. Repetir una intención de subida no crea una segunda versión. Una sustitución fallida conserva la versión activa. Las revisiones previas quedan custodiadas y el endpoint de descarga expone la vigente. Confirmar acceso histórico, retención de sustituidas, archivo, restauración, borrado y vencimiento de respaldos. |
| Recuperación | Tomar un corte coherente de PostgreSQL, volumen y estado de revocaciones, restaurarlo en equipo de prueba separado y comprobar integridad, acceso concedido, retirada posterior al corte y tratamiento de bytes faltantes antes de abrir lecturas. El orquestador fija RPO/RTO, custodia de claves y operador de recuperación. |

La [matriz móvil y menú de pruebas](design/surfaces/documents.md) definen el ensayo de A y B. La lectura del PDF se puede repetir localmente con un extractor estricto y el texto del martes como control. El [piloto sintético](synthetic-pilot.md) registra el recorrido implementado, los límites del ensayo y la recuperación para revisión. La aprobación de producto y la aceptación operativa siguen pendientes.

[ADR-0017 propuesto](../../../../../architecture/09-architecture-decisions/archive/ADR-0017-own-documents-and-project-search.md)
