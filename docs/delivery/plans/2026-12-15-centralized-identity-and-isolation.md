# Metaplan: identidad compartida y aislamiento familiar

Fecha: 2026-12-15. Estado: propuesta para revisión del propietario; sin issues nuevos publicados, migración, despliegue ni cambios operativos.

Base: [impacto y diseño](../assessments/2026-12-15-keycloak-security-impact.md), [revisión adversarial](../assessments/2026-12-15-keycloak-adversarial-review.md), #281 y #387 existentes. Este plan no cambia producto ni convierte propuestas/ADRs en decisiones aceptadas.

## Resultado y organización

Un acceso común para personas en las aplicaciones familiares, con permisos propios en cada aplicación, agentes con concesiones acotadas y una red que limite el daño de un móvil, agente, aplicación pública o VPS comprometido.

Coordinar el programa compartido desde `infra.homelab`, porque Keycloak, VPN, DNS, certificados, segmentación y recuperación no pertenecen a una única aplicación. DomusMind conserva una épica de adopción y la autoridad sobre sus permisos. Herd conserva la identidad/aislamiento de agentes y su adaptador. No hacen falta un repositorio nuevo ni una plataforma de microservicios para comenzar.

| Propietario | Entrega | Repositorio verificado |
| --- | --- | --- |
| Infraestructura | IdP, red, TLS/DNS, aislamiento, backup, operación | `juangcarmona/infra.homelab`, ID `1121582538` |
| DomusMind | OIDC/BFF, invitaciones, identidad interna, autorización/concesiones y aceptación de dominio | `juangcarmona/domusmind`, ID `1176806574` |
| Herd | Gateway/identidad de instancia, enrollment/adaptador, secretos y pruebas conjuntas | `juangcarmona/herd`, ID `1491140602` |
| Propietario de la instalación | Decisiones de exposición, migración, recuperación y consentimiento familiar | Aprobación real; no sustituida por un resultado de CI |

En cada entrega remota hay que revalidar repositorio/ID y revisión. Un coordinador mantiene la matriz conjunta y bloqueos; los repositorios no deben remitirse unos a otros sin una dependencia concreta. No se delegó trabajo en agentes para esta investigación.

## Secuencia y dependencias

```mermaid
flowchart TD
  P0[P0: inventario y decisiones] --> P1[P1: contratos y ADR]
  P1 --> P2[P2: red privada y Keycloak de prueba]
  P2 --> P3[P3: DomusMind OIDC/BFF e invitaciones]
  P1 --> P4[P4: spike de emisor MCP]
  P3 --> P5[P5: Herd y concesiones preservadas]
  P4 --> P5
  P2 --> P6[P6: contención, recuperación y revisión]
  P5 --> P6
  P6 --> P7[P7: despliegue supervisado y aceptación familiar]
```

Son dependencias de entregables, no autorización para lanzar agentes ni ejecutar trabajos simultáneos. Antes de tocar la red, disponer de acceso de recuperación al host que no dependa de la ruta modificada.

### P0. Inventario efectivo y decisiones del propietario

Trabajo: contrastar el inventario versionado con edge-hub, node-home, Bastion, router y dispositivos. Empezar por lectura acotada; recoger evidencia sanitizada y guardar configuración completa solo en almacenamiento privado. No volcar `wg showconf`, `.env`, `docker inspect` completo ni archivos de claves a logs/chat.

- Lista de aplicaciones, propietarios, listeners, interfaces, publicación IPv4/IPv6 y resolución DNS interna/externa.
- Camino de cada vhost público, peer/categoría de peer, forwarding, firewall INPUT/FORWARD, backend de firewall Docker y acceso directo a puertos.
- Dependencias de salida: IdP, Graph, Telegram polling, modelos, calendarios ICS, clientes MCP cloud, renovación de certificados y recuperación de email.
- Clasificación por zonas: familiar, IoT, aplicaciones privadas, publicadas, agentes/gateway, almacenamiento y gestión. Determinar qué fronteras existen y cuáles son solo lógicas.
- Cuenta/instalación actual: resolver con el propietario si hay que conservar datos y GUID. #281 excluye migración: no asumir que esa exclusión autoriza perder los datos.
- Decidir VPN fuera de casa, acceso desde LAN controlada, excepciones públicas, menores sin email propio, disponibilidad/revocación global y objetivos RPO/RTO.

Salida: diagrama observado, matriz origen→destino/puerto, lista de servicios que seguirán públicos y registro de decisiones pendientes/aceptadas. Gate: no pasar a configuración final de red ni migración sin esas decisiones; sí preparar pruebas sintéticas.

### P1. Contratos y decisiones arquitectónicas

DomusMind: reutilizar CHG-PRODUCTION-OIDC-001 y #281 para lo ya aprobado. Solo proponer Product Changes para diferencias reales: preservación/vinculación de instalaciones existentes, identidades sin email individual o cambio de modelo de delegación. El borrador amplio MCP no implica aprobación de escrituras.

Crear ADR nuevo con el ArcShape fijado por el repositorio en `docs/architecture/09-architecture-decisions/`, supersediendo exclusivamente la elección local de ADR-0002 y conservando la separación identidad/miembro. No reescribir ADR aceptados ni asignar número sin revisar el índice. Resolver de forma explícita ADR-0013 Proposed y la transición del emisor MCP.

Contratos mínimos: `(iss, sub)` único → GUID interno; invitación y primer administrador; sesión/CSRF/logout; baja local/global y fallos; identidad de instancia/concesión Herd; nombres de scopes/audiencias y clientes por aplicación; versión exacta del proveedor y del protocolo. Actualizar secciones arc42 03, 05, 06, 07, 08, 09, 10 y 11 según sus responsabilidades, sin una arquitectura paralela en este plan.

Gate: documentos coherentes con producto y revisión de escenarios T01–T20, con riesgos residuales aceptados por quien corresponda. Especificar baja local y concesión como primera petición posterior a confirmación; baja global con latencia medible y mecanismo concreto.

### P2. Infraestructura compartida reproducible

En infra.homelab, proponer un stack Keycloak y BD/usuario propios, con versión y digest revisados, configuración no secreta versionada y secretos provisionados privadamente. Decidir ubicación/VM con datos de capacidad y recuperación. Evitar alojar la identidad compartida en el runtime de agentes o en el VPS público por comodidad.

Configurar realm familiar y clientes separados por aplicación/entorno, sin registro público por defecto ni roles administrativos para las apps. Autenticadores y recuperación según dispositivos reales; probar passkeys/MFA y cuenta administrativa separada.

Preparar HTTPS/emisor estable, DNS privado, renovación de certificados, paths y red de gestión restringidos incluso desde el frontal de login. Cerrar puerto de gestión del IdP a usuarios familiares. No publicar la BD. Definir límites de procesos y salidas necesarias.

Aplicar segmentación solo en un cambio operativo revisado y recuperable. La VPN familiar no da acceso a SSH/BD/Docker/inferencia; el VPS llega solo a backends publicados aprobados; agentes acceden por su gateway; gestión evita la raíz de confianza del VPS público. Probar reglas IPv4/IPv6 y Docker después de reiniciar.

Gate: matriz real de conexiones permitidas/denegadas, certificados normales desde móvil y backends, y restauración sintética. Un contenedor healthy no satisface estos criterios.

### P3. DomusMind: completar #281

Slices: autenticación transversal; Family/ProvisionMemberAccess, AcceptAccessInvitation, Disable/EnableMemberAccess y gestión de invitaciones según terminología aceptada; Setup/InitializeSystem; controlador de sesión y cliente web. Los nombres de slices nuevos son candidatos hasta revisar el código al implementar.

| Archivos/área actuales | Cambio mínimo coherente |
| --- | --- |
| `Api/Auth/BffAuthenticationExtensions.cs`, `DevelopmentBffIdentityMapper.cs`, `DevelopmentBffTicketStore.cs` | Separar fixtures de desarrollo; configurar OIDC de producción y sesiones persistentes/revocables apropiadas al despliegue. Mantener el BFF en el host API existente |
| `Api/Controllers/SessionController.cs`, `AuthController.cs`, `SetupController.cs`, `McpOAuthController.cs` | Sesión/CSRF/claim de operador; retirar recorridos de contraseña humana, incluido consentimiento MCP |
| `Application/Abstractions/Security/ICurrentUser.cs`, `Infrastructure/Auth/CurrentUserAccessor.cs` | Adaptar identidad externa a GUID local sin contaminar Domain ni aceptar `sub` de servicio como persona |
| `Infrastructure/Auth/AuthUser.cs`, mappings y migraciones | Persistir vínculos/invitaciones/estado local sin credenciales de persona; índices únicos y consumo atómico |
| `Application/Features/Family/*MemberAccess*`, `Features/Setup/*`, contratos correspondientes | Sustituir contraseña temporal por invitación; disabled conserva vínculo/registro y deniega sesiones vigentes; no llama a Admin API de Keycloak |
| `src/web/app/src/auth`, `features/auth`, `features/settings`, `api/request.ts`, `lib/tokenStorage.ts` | Login externo, invitaciones y estado de acceso; cookie/CSRF; retirar producción localStorage/password/reset y ajustar SSE/descargas |
| `deploy/`, distribución/AppHost, OpenAPI y `docs/devops.md` | Configuración OIDC de producción, secretos privados, health y operaciones sin activar automáticamente un proveedor |

Si se acepta conservación de la instalación: inventario privado de GUID/vínculos, backup probado, designación individual e invitaciones/vinculación supervisada con prueba externa. No importar hashes ni autoasociar por email. Conservar históricos y permisos; impedir dobles vínculos y reapropiación. Definir rollback de datos y de autoridad antes del corte.

Gate: PostgreSQL real para carreras/constraints, navegador real para sesión/CSRF/logout/invitación/cambio de cuenta, rutas alternativas de acceso revisadas y denegación tras baja. No presentar esto como realizado por el piloto actual.

### P4. Spike acotado: mantener o sustituir el emisor MCP

Usar solo identidades/datos sintéticos. Registrar versión exacta de Keycloak, SDK MCP, adaptadores y flags; no instalar extensiones de terceros para sortear un fallo sin revisar su mantenimiento y privilegios.

Comparar A: OpenIddict conserva emisión/revocación MCP y usa OIDC para autenticar al adulto, frente a B: Keycloak emite y DomusMind conserva concesión/consentimiento. A es la propuesta inicial; B no queda aceptada por este informe.

Para B demostrar discovery protegido, emisor de realm distinto del recurso, PKCE y callbacks exactos, soporte `resource`/audiencia de la versión elegida, scopes, cliente permitido, identificación de concesión individual y exclusión de tokens humanos/de otros servicios. El soporte experimental RFC 8707 se acepta expresamente o se rechaza; no relajar recurso/audiencia para aprobar el spike.

Demostrar refresh/rotación, consentimiento local del adulto, pérdida de su autoridad, separación de menores, revocación inmediata local y bloqueo global del proveedor según contrato. Comprobar si hace falta adaptar almacenamiento de concesiones fuera de OpenIddict. Los claims antiguos de un JWT no pueden ser la única fuente de autoridad.

Salida: matriz de resultados y decisión de ADR. Si B no pasa, conservar A y sus costes operativos documentados, con responsable y fecha de revisión. La épica inicial no puede llamarse «retirada completa del emisor» si sigue OpenIddict. No añadir UMA, PDP externo, token exchange o service accounts sin necesidad demostrada.

### P5. Herd: preservar #387 y adaptar solo lo necesario

Mantener identidad por kernel, UID de instancia, manifiesto y concesión independiente. Sin contraseñas humanas, miembros ficticios, tokens en contexto, claves VPN en agentes ni accesos nuevos a gestión. Los secretos siguen en el adaptador/gateway confiable.

Si se elige A, comprobar que el enrollment existente funciona con login OIDC del adulto y mantiene scopes/concesión/revocación. Si se elige B, adaptar `src/Herd.Core/DomusMindCredentials.cs`, `DomusMindAgendaAdapter.cs`, `run/domusmind_access.py`, `run/domusmind_enroll.py` y pruebas: retirar la suposición de emisor en raíz y endpoint fijo, conservando lista de emisores/endpoints autorizados, TLS y protección SSRF.

Herd conserva solo `domusmind.children.resolve` y `domusmind.agenda.read` del primer contrato. DomusMind deniega familia/menores ajenos, scopes generales y escrituras. Tratar «vacío», «denegado», «no disponible» y «ambiguo» como resultados distintos. Comprobar la autoridad de zona horaria en la revisión/runtime que se entregue: las notas de ramas posteriores no prueban su presencia en main.

Gate: enrollment y consulta sintéticos completos, mismo bearer rechazado en siguiente lectura tras revocar, refresh antiguo rechazado, caché/replay sin payload familiar posterior a revocación y separación de instancias. La consulta real permanece ligada al consentimiento de adulto y selección de menores.

### P6. Contención y recuperación

Ejecutar la matriz T01–T20 con evidencia por versión/configuración. Revisar especialmente gateway comprometido, hub que falsifica orígenes, puertos directos IPv6 y exfiltración por el proveedor de inferencia. Una capacidad de lectura autorizada no habilita publicación arbitraria en Telegram o Internet.

Probar backups de BD y material de identidad/DP necesarios, restauración aislada, expiración/renovación TLS, rotación y pérdida de IdP/DNS/BD. Impedir que un restore active sesiones, invitaciones o concesiones retiradas. Ensayar bloqueo de un dispositivo, cuenta, cliente y concesión sin depender del SSO averiado.

La revisión propia de este informe no es independiente. Antes de activación, solicitar una revisión adicional explícitamente autorizada con hallazgos, correcciones y revalidación; no lanzar revisores autónomos por defecto.

Gate: fallos cerrados, permisos negativos probados, recuperación desde consola/canal confiable y riesgos residuales documentados. No exigir alta disponibilidad distribuida si el RTO doméstico permite restauración simple.

### P7. Corte y aceptación familiar supervisados

Antes de ejecutar: revisión e imágenes exactas, backup/restauración verificados, aprobación del corte, procedimiento de rollback y adulto disponible para consentimiento. Conservar datos/volúmenes y otros servicios. Configurar red con mecanismo de recuperación y comprobar primero el nuevo acceso en paralelo a una sesión administrativa de emergencia.

Después del corte: verificar rutas privadas/públicas reales y rechazo directo, login desde un móvil fuera de casa con VPN, uso sin VPN denegado conforme a la política elegida, invitación y baja de cuenta de prueba. Hacer una consulta real acotada de #387 y revocar su concesión desde el adulto; la siguiente consulta debe negar datos. Registrar resultados privados sin nombres, eventos o tokens en issues.

Si falla: pausar conexión/publicación afectada, revocar autoridad que se haya emitido y volver a una configuración revisada. No reactivar contraseñas ni concesiones antiguas como rollback automático; la compatibilidad con el contrato OIDC debe estar decidida antes del corte. El rollback binario por sí solo no revierte consentimiento ni migración.

## Borrador de épica DomusMind

### Título

Adoptar identidad OIDC compartida y preservar autorización familiar y de agentes bajo acceso privado.

### Problema

DomusMind mantiene credenciales locales aunque su producto aprobado requiere OIDC. Hay varias aplicaciones familiares y agentes Herd con acceso delegado. Se necesita un inicio de sesión común y una frontera que siga denegando acceso indebido cuando se compromete un dispositivo, aplicación, agente o VPS público.

### Resultado esperado

DomusMind usa un proveedor OIDC configurado, Keycloak como referencia de la instalación doméstica, sin contraseñas locales en los recorridos humanos de producción. Conserva su modelo de personas/familias y permisos. La integración Herd mantiene consentimiento acotado y revocación, y solo es accesible por las rutas de red expresamente habilitadas.

### Trabajo vinculado

- Reutilizar [#281](https://github.com/juangcarmona/domusmind/issues/281) como implementación OIDC/BFF/invitaciones; no crear un duplicado.
- Mantener [#387](https://github.com/juangcarmona/domusmind/issues/387) como contrato de acceso/aceptación Herd, junto a [#234](https://github.com/juangcarmona/domusmind/issues/234) para hardening MCP cuando corresponda.
- Crear solo después de revisar este borrador las dependencias faltantes: decisión de migración, ADR, preservación de concesiones/transición de emisor y aceptación de seguridad/recuperación.
- Vincular al programa de infraestructura y a la entrega Herd por URLs reales cuando existan; sin inventar números ni tratar este texto como issue publicado.

### Criterios de aceptación

- [ ] Producto, OpenSpec y ADR/arc42 describen el mismo límite de autenticación y permisos; se ha resuelto explícitamente la conservación de la instalación existente.
- [ ] Configuración de proveedor inválida/ausente no admite usuarios ni habilita un fallback local; no queda login con contraseña en MCP, setup o web de producción.
- [ ] Cuenta desconocida no entra; invitación de un uso y primer administrador restringido vinculan `(iss, sub)` a una sola persona; GUID/datos conservados según decisión aprobada.
- [ ] Sesión de servidor, cookie protegida, CSRF/origen, logout, expiración y cambio de cuenta pasan en navegador real; no hay tokens de producción en almacenamiento accesible a JavaScript.
- [ ] Baja local y retirada de concesión deniegan la siguiente petición con credenciales previas; baja global tiene mecanismo, latencia y fallos probados.
- [ ] Roles del IdP no sustituyen autorización por familia/recurso ni convierten al manager en administrador del IdP.
- [ ] #387 conserva adulto, agente/instancia, familia, menores, capacidad y caducidad; cambio de emisor no amplía permisos; prueba real autorizada y revocación quedan evidenciadas por separado.
- [ ] Dispositivo familiar/VPS/agente no llegan a gestión/BD/inferencia fuera de sus permisos; proxy, backend directo e IPv6 pasan la matriz observada de infraestructura.
- [ ] Backup/restauración, rotación y pérdida de IdP no resucitan autoridad ni crean acceso abierto; procedimiento de incidente se puede ejecutar fuera del SSO.
- [ ] Validaciones locales, CI de revisión exacta, revisión adicional, despliegue, consentimiento y aceptación familiar tienen evidencias separadas.

### Fuera de alcance

Conversión a microservicios; extracción de reglas de negocio a Keycloak; administración familiar autónoma por agentes; nuevos permisos de escritura; acceso público general; migración masiva de todas las aplicaciones; alta disponibilidad distribuida sin necesidad comprobada. La retirada de OpenIddict solo entra si el propietario elige B y el spike supera los gates.

## Esfuerzo y riesgos de planificación

El impacto es alto en identidad/acceso y operación, medio en la integración web por el piloto reutilizable, y bajo en cambios del dominio si se mantienen sus fronteras. Migración de cuentas y extracción completa MCP son los mayores multiplicadores. No hay evidencia suficiente para prometer días: estimar después de P0/P1 y del spike, separando ingeniería de ventanas de corte, recuperación y participación familiar.

Orden de valor: primero conocer/cerrar rutas excesivas de los servicios actuales; después identidad compartida e invitaciones; después validar la transición de concesiones y recuperación. No esperar al final del programa para limitar que un móvil o VPS llegue a gestión.

## Validación de esta investigación

Solo se añaden tres documentos de investigación/plan. No se modifican producto, especificaciones, ADR, backend, frontend ni infraestructura. El registro de comprobaciones y sus límites se añade al análisis principal tras ejecutar las validaciones documentales; no se atribuyen a este trabajo tests de implementación o aceptación operativa.
