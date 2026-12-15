# Keycloak, identidad familiar y aislamiento del homelab

Fecha: 2026-12-15. Estado: investigación y propuesta, sin decisión arquitectónica nueva ni activación.

## Conclusión

Centralizar la autenticación en Keycloak encaja con las aplicaciones internas y con el producto ya aprobado de DomusMind. Propongo hacerlo manteniendo la autorización de familias y concesiones de agentes en DomusMind, y la política de ejecución de agentes en Herd. El cambio no requiere convertir DomusMind en microservicios.

La reducción del alcance de una intrusión depende además de segmentar la red y los procesos. Una cuenta central, una VPN y un proxy HTTPS resuelven problemas distintos. Un móvil infectado puede usar una sesión legítima; un VPS comprometido puede usar las rutas privadas que tenga permitidas. Ninguno de esos escenarios se resuelve trasladando contraseñas a Keycloak.

La opción preferida para evaluar es acceso familiar privado por LAN/VPN controlada, administración separada y servicios públicos explícitos en una zona limitada. Es una propuesta pendiente de la preferencia del propietario y de comprobar las reglas efectivas. Keycloak solo privado con las aplicaciones aún públicas dejaría abierta parte de la superficie HTTP de estas últimas.

Entregables relacionados: [revisión adversarial](2026-12-15-keycloak-adversarial-review.md) y [metaplan y borrador de épica](../plans/2026-12-15-centralized-identity-and-isolation.md).

## Alcance y evidencia

Se leyeron documentación, contratos de producto, código, configuraciones versionadas e issues. No se entró por SSH en el VPS/node-home, no se examinaron claves, sesiones ni datos familiares, no se escanearon sistemas y no se cambiaron servicios. Las pruebas adversariales descritas son pruebas propuestas; esta revisión estática no constituye un pentest ni una revisión independiente.

| Repositorio | Identidad | Revisión inspeccionada | Límite |
| --- | --- | --- | --- |
| `juangcarmona/domusmind` | GitHub ID `1176806574` | `95e04978d26fb4130a2948e46e80a8f9d626ad00`, main remoto consultado | El checkout original está en otra revisión y tiene cambios; se preservó |
| `juangcarmona/herd` | GitHub ID `1491140602` | `c4a89102af5372d90127745b7148609672fbf2c5`, coincide con main remoto consultado | Se preservaron adjuntos locales; no se verificó despliegue |
| `juangcarmona/infra.homelab` | GitHub ID `1121582538` | `22f485ac50f8a2418fff612f267389706b494f4b`, main remoto consultado | Se leyó con `git show`, sin cambiar el checkout local anterior; snapshot operativo fechado 2026-11-22 |

CodeGraph no respondió en el intento acotado; la navegación se hizo con fuentes nativas. No se cargó material del toolkit retirado. Las notas históricas sirvieron para localizar la integración; las afirmaciones sobre código se contrastaron con las revisiones anteriores.

### Fuentes internas que gobiernan el diseño

- [Mapa documental](../../README.md), arc42 [05](../../architecture/05-building-block-view/README.md), [06](../../architecture/06-runtime-view/README.md), [07](../../architecture/07-deployment-view/README.md), [08](../../architecture/08-crosscutting-concepts/README.md) y [11](../../architecture/11-risks-and-technical-debt/README.md).
- Producto aplicado: [CHG-PRODUCTION-OIDC-001](../../product/changes/completed/chg-production-oidc-001/change.md), [proveedor OIDC](../../product/model/requirements/constraints/con-production-oidc-sign-in.md), [vinculación de identidad](../../product/model/business-rules/br-oidc-identity-bound-to-access.md), [ciclo de acceso](../../product/model/domain/lifecycles/lc-member-access.md) y [OpenSpec auth](../../../openspec/specs/auth/spec.md).
- [ADR-0002 Accepted](../../adr/0002-keep-authentication-local-and-separate-from-member-identity.md) conserva autenticación local; [ADR-0011 Accepted](../../adr/0011-pilot-oidc-bff-in-development.md) permite el piloto de desarrollo. [ADR-0013](../../adr/0013-protect-mcp-with-in-process-openiddict.md) sigue Proposed: código presente no equivale a ADR aceptado. Nuevas decisiones van en [arc42 sección 09](../../architecture/09-architecture-decisions/README.md), mediante el ArcShape fijado por el repositorio.
- [#281](https://github.com/juangcarmona/domusmind/issues/281) ya define OIDC/BFF/invitaciones y está abierta. [#387](https://github.com/juangcarmona/domusmind/issues/387) define el acceso acotado de Herd y está abierta. Los textos históricos de un issue no describen necesariamente el código actual.

## Rondas de investigación realizadas

| Ronda | Pregunta y método | Resultado que afecta al diseño |
| --- | --- | --- |
| 1. Situación actual | Contrastar main, producto, ADR, código y backlog | OIDC de producción está aprobado en producto, pendiente de implementación; reutilizar #281 |
| 2. Identidad y permisos | Seguir sesión, `ICurrentUser`, acceso familiar y consentimiento MCP | Conservar GUID internos y autorización del dominio; evitar roles familiares globales |
| 3. Red y exposición | Leer infra.homelab, Compose y proxy; contrastar WireGuard/Docker | El VPS publica aplicaciones mediante WireGuard; hacen falta reglas efectivas y pruebas por origen |
| 4. Agentes y protocolos | Inspeccionar Herd, OpenIddict y documentación oficial Keycloak/MCP | Herd fija emisor/rutas; migración directa requiere adaptación y spike de interoperabilidad |
| 5. Revisión adversarial | Atacar supuestos de VPN, SSO, sesiones, concesiones y recuperación | Correcciones y riesgos residuales en el documento enlazado |
| 6. Síntesis y entrega | Comparar alternativas, dependencias, gates y propiedad entre repos | Programa compartido con aceptación conjunta y épica DomusMind reutilizando el backlog |

## Qué existe realmente y cuánto afecta el cambio

| Área | Evidencia actual | Impacto propuesto |
| --- | --- | --- |
| Inicio de sesión | [AuthController](../../../src/backend/DomusMind.Api/Controllers/AuthController.cs), [configuración](../../../src/backend/DomusMind.Infrastructure/Auth/AuthInfrastructureExtensions.cs): contraseña local, JWT propio y refresh | Alto: sustituir producción, retirar también el login local de consentimiento MCP |
| Navegador | [tokenStorage](../../../src/web/app/src/lib/tokenStorage.ts) conserva ambos tokens en localStorage; [AuthProvider](../../../src/web/app/src/auth/AuthProvider.tsx) tiene una rama BFF | Medio/alto: convertir BFF en flujo de producción y quitar el recorrido de contraseñas y almacenamiento de tokens |
| Piloto Keycloak | [BffAuthenticationExtensions](../../../src/backend/DomusMind.Api/Auth/BffAuthenticationExtensions.cs) depende de Development; mapper por usuarios de prueba; ticket store en memoria | Alto: configuración, vinculación persistente, sesiones de producción, logout y pérdida de autoridad; no basta con habilitar una variable |
| Identidad interna | [ICurrentUser](../../../src/backend/DomusMind.Application/Abstractions/Security/ICurrentUser.cs), [CurrentUserAccessor](../../../src/backend/DomusMind.Infrastructure/Auth/CurrentUserAccessor.cs), `AuthUserId` | Medio: resolver `(iss, sub)` a GUID interno. No sustituir el GUID por correo ni por el `sub` externo |
| Acceso familiar | [FamilyAuthorizationService](../../../src/backend/DomusMind.Infrastructure/Auth/FamilyAuthorizationService.cs), miembros, `IsManager`, handlers | Se conserva su responsabilidad. Cambio relevante en invitaciones, acceso disabled y sesiones; ningún tipo Keycloak entra en Domain |
| Aprovisionamiento | [ProvisionMemberAccess](../../../src/backend/DomusMind.Application/Features/Family/ProvisionMemberAccess/ProvisionMemberAccessCommandHandler.cs) genera contraseña; [SetupController](../../../src/backend/DomusMind.Api/Controllers/SetupController.cs) inicializa con contraseña | Alto: invitación de un uso, primer administrador restringido al operador y prueba de email verificado según producto |
| Revocación humana | [JWT options](../../../src/backend/DomusMind.Infrastructure/Auth/JwtOptions.cs): 60 minutos por defecto; logout revoca refresh y documenta access tokens válidos hasta expirar | Alto: cumplir denegación de sesiones existentes. No confundir revocar refresh con invalidar access tokens ya emitidos |
| MCP | [McpOAuthController](../../../src/backend/DomusMind.Api/Controllers/McpOAuthController.cs), [middleware](../../../src/backend/DomusMind.Mcp/DependencyInjection/McpOAuthResourceAuthorizationMiddleware.cs): OpenIddict, scope, audiencia, usuario y familia actuales | Alto si se cambia el emisor; medio si primero se conserva el emisor y se cambia la autenticación humana a Keycloak |
| Datos y despliegue | `auth_users`, refresh, acceso familiar y OpenIddict comparten contexto/BD; [Compose](../../../deploy/docker-compose.yml) no incluye Keycloak | Medio/alto: separar credenciales externas, mantener referencias y añadir infraestructura de identidad con backup/restauración |

La función actual de autorización familiar comprueba la relación usuario/familia; no sustituye la comprobación de cuenta activa ni las reglas de cada operación. La revisión no presume que todos los endpoints estén protegidos de forma equivalente. El inventario de rutas debe cubrir REST, MCP, SSE, ficheros, suscripciones de calendario, setup y Telegram.

El producto y #281 excluyen migración/compatibilidad de instalaciones anteriores. El uso familiar existente obliga a resolver explícitamente si se conserva esa exclusión. Recomiendo preservar datos y GUID mediante un procedimiento de vinculación supervisado; eso amplía el alcance de #281 y requiere una decisión de producto, no una importación silenciosa de cuentas.

## Dónde vive cada responsabilidad

| Responsabilidad | Propietario recomendado | Ejemplo |
| --- | --- | --- |
| Cuenta humana, autenticadores, MFA/passkey, recuperación y SSO | Keycloak | Una cuenta de cada persona que necesite autenticarse en las aplicaciones |
| Registro familiar, parentescos, menor/adulto, manager, acceso a recursos | DomusMind | Ser manager de una familia concreta no convierte a nadie en administrador del realm |
| Invitaciones y estado de acceso de DomusMind | DomusMind | Deshabilitar aquí no elimina la cuenta ni el acceso a otras aplicaciones |
| Consentimiento y concesión de un agente | DomusMind | Adulto, integración, familia, menores seleccionados, capacidad, caducidad y revocación |
| Identidad de proceso y permiso para ejecutar herramientas | Herd | UID autenticado por kernel, manifiesto y concesión exacta independiente |
| Rutas, interfaces, puertos y segmentación | Infraestructura | Un móvil puede llegar al frontal familiar, pero no a SSH, PostgreSQL o inferencia |

Keycloak ofrece roles de realm/cliente y políticas sobre recursos; externalizar también autorización fina es técnicamente posible. Mi evaluación es que aquí duplicaría reglas cambiantes y datos familiares y añadiría sincronización y dependencia en cada decisión. Empezaría con clientes/scopes/roles técnicos por aplicación y dejaría las reglas familiares donde está su estado. Véase [Keycloak Authorization Services](https://www.keycloak.org/docs/latest/authorization_services/index.html).

Puede haber una cuenta Keycloak para cada persona, incluidos menores cuando se decida su acceso, sin activarles DomusMind. Los miembros del registro familiar sin login siguen existiendo. Las cuentas de agentes deben ser identidades técnicas o delegaciones explícitas; no miembros familiares ficticios. El requisito actual de invitación exige email verificado: menores sin email individual o con dirección compartida necesitan una decisión explícita, sin inventar una excepción.

## Diseño propuesto

```mermaid
flowchart TB
  M[Dispositivo familiar] --> V[Acceso LAN/VPN familiar restringido]
  V --> P[Frontal privado HTTPS]
  P --> K[Keycloak: autenticación y SSO]
  P --> B[DomusMind: BFF y sesión de servidor]
  B --> D[Autorización familiar y concesiones vigentes]
  D --> DB[(Datos DomusMind)]
  A[Agente restringido] --> G[Gateway Herd: identidad y política]
  G -->|HTTPS y credencial delegada| O[MCP: validación y concesión actual]
  O --> D
  ADM[Dispositivo de administración] --> MG[Canal de gestión separado]
  MG --> KA[Administración Keycloak y hosts]
  E[VPS público: solo publicaciones aprobadas] --> PUB[Zona de aplicaciones publicadas]
```

Es topología objetivo, no desplegada. La ubicación física/VM del IdP queda pendiente de inventario. Preferencia: infraestructura doméstica estable, aislada de la estación/fábrica de agentes, con base de datos y usuario propios. Una VM separada reduce el alcance respecto a compartir host/kernel; redes Docker distintas no equivalen a aislamiento frente al root del host.

### Personas y sesiones

1. El navegador llega al BFF por HTTPS y usa Authorization Code + PKCE con Keycloak. El BFF valida emisor, audiencia de su cliente, estado y nonce; URI de retorno y destinos posteriores permitidos exactamente.
2. Solo una invitación válida o la designación del primer administrador permite crear la vinculación única `(iss, sub) → identidad interna`. Tras ella se usa esa vinculación estable, aunque cambie el email.
3. El navegador recibe una referencia de sesión Secure/HttpOnly, de ámbito de host, sin tokens accesibles a JavaScript. El servidor mantiene lo necesario para renovación/logout en almacenamiento protegido. Las mutaciones requieren defensa CSRF y origen; SameSite por sí solo no basta.
4. Cada operación verifica acceso local y reglas del recurso. El estado disabled invalida la siguiente petición con una sesión previa. Separar logout local, logout SSO, bloqueo global de cuenta y retirada de acceso a una aplicación.
5. La baja global en Keycloak debe propagarse y probarse: backchannel logout validado y/o comprobación online según el diseño. Fijar una latencia máxima de bloqueo y el comportamiento ante fallo del canal; no prometer invalidación instantánea de un JWT validado offline.

La guía de [aplicaciones de navegador de IETF](https://datatracker.ietf.org/doc/html/rfc10017) describe el patrón BFF y sus límites. Mantener tokens en servidor reduce su exposición al navegador, pero una XSS o malware con control del dispositivo todavía puede ejecutar acciones en una sesión válida.

Un solo realm familiar, clientes separados por aplicación/entorno y cuenta administrativa separada es un punto de partida suficiente. Desarrollo usa realm y credenciales desechables distintos. Las aplicaciones no necesitan permisos `realm-admin` ni `manage-users` para autenticar personas. Evitar roles globales que den acceso por defecto a todas las aplicaciones.

### Herd: dos rutas de transición

La implementación actual conserva el adulto como sujeto OAuth y atribuye la integración mediante cliente, nombre y concesión. [Herd protege esas credenciales](https://github.com/juangcarmona/herd/blob/c4a89102af5372d90127745b7148609672fbf2c5/src/Herd.Core/DomusMindCredentials.cs) y su gateway aplica una segunda política. Debe mantenerse el vínculo entre instancia real de agente y concesión; un nombre de texto no prueba identidad.

| Ruta | Ventaja | Coste y condición |
| --- | --- | --- |
| A. Keycloak autentica humanos; OpenIddict sigue emitiendo para MCP durante la transición | Conserva protocolo y revocación existentes; separa entrega de #281 del reemplazo del emisor MCP | Adaptar login/consentimiento a sesión OIDC; quedan dos emisores con funciones distintas y una fecha/gate de reevaluación |
| B. Keycloak emite también para MCP | Unifica operaciones del emisor | Cambiar validación DomusMind, vinculación y almacenamiento de concesiones, cliente Herd, descubrimiento, claims, refresh y revocación; no es cambiar una URL |

Recomiendo A como primer incremento, y un spike acotado para B antes de adoptarla. Si el spike no satisface los controles, mantener A expresamente puede ser mejor que introducir una dependencia experimental. Si el objetivo exige retirar todo servidor OAuth de DomusMind, B debe constar como criterio de cierre adicional.

Herd [construye `oauth/token`](https://github.com/juangcarmona/herd/blob/c4a89102af5372d90127745b7148609672fbf2c5/src/Herd.Core/DomusMindCredentials.cs) y [restringe el emisor a raíz y el recurso al mismo host](https://github.com/juangcarmona/herd/blob/c4a89102af5372d90127745b7148609672fbf2c5/run/domusmind_enroll.py). Keycloak usa emisor de realm y endpoints diferentes. Adaptar el descubrimiento con emisores/endpoints permitidos, validación TLS y defensas SSRF; no sustituir restricciones por URLs arbitrarias del modelo.

La documentación oficial consultada marca [Resource Indicators y Client ID Metadata Documents como experimentales en Keycloak](https://www.keycloak.org/securing-apps/mcp-authz-server). Seleccionar una versión exacta soportada, comprobar sus flags y probar la matriz MCP; no inferir compatibilidad desde la etiqueta «soporta OAuth». La [especificación MCP](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization) exige comprobar recurso/audiencia y separar el servidor de autorización del recurso protegido.

Un service account con `client_credentials` autentica a una máquina; no prueba consentimiento de un adulto ni selecciona menores. No reemplazar por él la delegación existente sin modelo de producto y comprobación de concesión actual. La [documentación de Keycloak](https://www.keycloak.org/docs/latest/server_admin/index.html) distingue cuentas de servicio y autenticación de personas. El token exchange tampoco aporta por sí solo una cadena de revocación inmediata: [Keycloak documenta límites específicos](https://www.keycloak.org/securing-apps/token-exchange).

## VPN, VPS y exposición pública

El [README de infra.homelab](https://github.com/juangcarmona/infra.homelab/blob/22f485ac50f8a2418fff612f267389706b494f4b/README.md) documenta Internet → Nginx en edge-hub → WireGuard → node-home. El main remoto conserva Home Assistant en `8123` como única publicación pública; [retiró televisión/peticiones](https://github.com/juangcarmona/infra.homelab/blob/22f485ac50f8a2418fff612f267389706b494f4b/edge-hub/nginx/sites-enabled/README.txt). La copia local anterior aún contenía esos vhosts y no se usó como estado actual. No se encontró un vhost de DomusMind; los vhosts privados de la VPN tampoco están recogidos. Esto no demuestra qué está activo hoy en el VPS.

El mismo snapshot documenta `*.garciamiguel.net` resolviendo a la IP VPN de edge-hub, rutas hacia ambas LAN anunciadas en `AllowedIPs`, y Bastion sin peer WireGuard ni ruta al overlay. También describe DNS doméstico con Quad9 primario e interno secundario, por lo que los nombres internos no resuelven de forma uniforme. Son dependencias concretas para login y certificados: acordar un emisor HTTPS que funcione por LAN y VPN, sin cambiarlo según el cliente ni enviar el login doméstico al VPS por accidente.

Las rutas anunciadas hacia LAN no prueban forwarding efectivo: el propio README dice que los nodos no actúan como routers generales. Comprobar reglas e interfaces antes de afirmar aislamiento o conectividad. El [inventario de Bastion](https://github.com/juangcarmona/infra.homelab/blob/22f485ac50f8a2418fff612f267389706b494f4b/bastion/README.md) enumera Keycloak de desarrollo para Lighthouse Control Center y ScoreMap. Son antecedentes reutilizables para pruebas, no evidencia de un IdP familiar operativo; no promover ni compartir sus realms, secretos o autoridad de desarrollo.

| Opción | Beneficio | Límite |
| --- | --- | --- |
| Keycloak y aplicaciones privadas | Reduce la superficie HTTP familiar accesible desde Internet | Necesita VPN/DNS en móviles y segmentación incluso dentro de casa |
| Solo Keycloak privado, aplicaciones públicas | Oculta el login al exterior | API, ficheros, sesiones existentes y rutas anónimas aún pueden ser atacables; no equivale a aplicaciones privadas |
| Login público y aplicaciones públicas con MFA | Mejor acceso sin VPN e interoperabilidad con clientes alojados | Más superficie expuesta y dependencia de hardening/actualizaciones; requiere aceptación expresa |

La VPN autentica un peer, no la persona ni su estado de aplicación. WireGuard deja la distribución de claves a otras capas: [modelo oficial](https://www.wireguard.com/). Proponer un peer distinto por dispositivo, revocable individualmente, sin claves compartidas. `AllowedIPs` del cliente controla rutas y el del servidor asocia orígenes al peer; el filtrado por destino/puerto requiere firewall. La pertenencia a la red no implica confianza: [NIST SP 800-207](https://csrc.nist.gov/pubs/sp/800/207/final).

Flujos permitidos propuestos: dispositivos familiares → HTTPS del IdP/BFF y DNS interno; gateway Herd → MCP/endpoint de tokens exactos; aplicaciones → BD propia e IdP; administrador → gestión por canal separado. Denegar móvil/IoT/agente → hosts, SSH, BD, Docker API/socket, inferencia y gestión. Los agentes no reciben claves WireGuard; el gateway posee las credenciales necesarias.

El VPS debería alcanzar solo los backends que se decida publicar. Bloquear desde él Keycloak privado, paneles de gestión, DomusMind privado y redes de administración. Si el mismo hub WireGuard termina todas las conexiones y un atacante obtiene root, puede falsificar el tráfico que ese hub reenvía: una allowlist de IP del overlay no contiene ese caso. Separar el camino de administración del hub público y mantener TLS/autenticación de servicio de extremo a extremo donde corresponda.

Para Keycloak: hostname/emisor HTTPS estable alcanzable por navegador y backends, DNS interno o dividido, renovación de certificados verificable y sin `skip TLS verify`. La [configuración de hostname](https://www.keycloak.org/server/hostname) no bloquea la API administrativa; restringirla realmente en red/proxy, también por el hostname de login. Mantener administración, realm administrativo y puerto de gestión fuera del acceso familiar/público, y confiar solo en proxies explícitos: [guía de reverse proxy](https://www.keycloak.org/server/reverseproxy).

Docker publica en todas las interfaces cuando no se especifica una dirección en el mapeo de puertos; el Compose de DomusMind lo hace. Verificar IPv4/IPv6, acceso directo al backend, reglas de forwarding y backend iptables/nftables. [Docker advierte sobre la interacción con UFW](https://docs.docker.com/engine/network/packet-filtering-firewalls/): un estado «UFW activo» no prueba que un puerto publicado esté bloqueado.

### Integraciones afectadas por el acceso privado

Telegram usa polling saliente según la arquitectura actual: no necesita abrir un webhook. El callback OIDC de Microsoft Graph normalmente lo visita el navegador del usuario; comprobar las restricciones reales del proveedor, el redirect registrado y el acceso del dispositivo antes de cambiarlo. Suscripciones ICS desde servicios cloud y clientes MCP alojados fuera de la VPN podrían dejar de funcionar. Los callbacks servidor a servidor, si existen, requieren evaluación propia. No publicar toda la aplicación para resolver una única excepción.

## Operación, disponibilidad y alcance del compromiso

Keycloak pasa a ser una dependencia compartida para nuevos inicios de sesión y renovación. Definir qué sesiones existentes continúan, durante cuánto tiempo y con qué comprobación local; los cambios privilegiados y la creación/renovación de concesiones deben fallar cerrados si no puede verificarse autoridad. La comprobación de revocación elegida determina la dependencia de disponibilidad.

Usar base/usuario de BD propios, secretos fuera de Git y de los modelos, despliegue reproducible con versión/digest revisados, límites de recursos, monitorización de expiración/capacidad y actualización periódica. No hace falta un clúster para empezar; una restauración probada y un canal de recuperación operable son prioritarios. No debe depender del propio SSO el único acceso de emergencia a los hosts.

El backup debe incluir BD, claves/configuración necesarias y procedimiento seguro de restauración. Un export de realm no basta: [Keycloak documenta que omite sesiones, revocaciones y otros estados](https://www.keycloak.org/server/importExport). Una restauración antigua puede resucitar autoridad; diseñar invalidación de sesiones/concesiones restauradas y nueva autorización donde corresponda.

Passkeys/WebAuthn y MFA reducen robo de credenciales por phishing; no garantizan protección frente al control de un móvil ya autenticado. Separar cuenta y dispositivo administrativos de uso diario, con recuperación fuera de ese móvil. Un compromiso del IdP puede comprometer la confianza en identidades de todas sus aplicaciones; una aplicación comprometida no debe tener permisos administrativos sobre él.

## Decisiones aún pendientes

1. Política familiar: VPN obligatoria fuera de casa, acceso también desde LAN controlada y excepciones públicas que realmente se necesitan.
2. Canal de gestión independiente del VPS público y ubicación/aislamiento del IdP, según inventario efectivo.
3. Preservación de datos/cuentas existentes frente a la exclusión de migración de #281; situación de menores sin email individual.
4. Retención temporal del emisor MCP o extracción completa, condicionada al spike de versión/protocolo/revocación.
5. Latencia máxima de baja global y disponibilidad durante una caída del IdP; RPO/RTO y recuperación.

Estas decisiones no impiden preparar contratos, inventario ni pruebas sintéticas. Impiden dar por aprobado un cambio de alcance o activar un diseño. El [metaplan](../plans/2026-12-15-centralized-identity-and-isolation.md) las convierte en gates concretos.

## Comprobaciones de los entregables

Se añadieron únicamente estos tres documentos, en un worktree aislado basado en la revisión DomusMind indicada. Resultados observados:

| Comprobación | Resultado |
| --- | --- |
| `npx -y @prodshape/cli@0.22.0 validate` | 0 errores, 56 advertencias de procedencia en borradores existentes, 695 artefactos |
| `npm exec --yes --package=@prodshape/cli@0.22.0 --package=@fission-ai/openspec@1.16.0 -- prodshape citations verify --provider openspec` | 40 documentos; 917 citas vigentes, 0 obsoletas/manipuladas/sin resolver; exit 0 |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | 118 citas vigentes, 0 obsoletas/manipuladas/sin resolver; exit 0 |
| `npm exec --yes --package=@arcshape/cli@0.4.0 -- arcshape validate --links` | 12 secciones válidas; comprobación de citas realizada por separado con ProductShape |
| `markdownlint-cli2@0.23.3` sobre los tres documentos | Sin incidencias |
| Enlaces relativos de los tres documentos | 36 destinos locales existentes; sin errores |
| Espacios y alcance del cambio | Comprobados en el diff de los tres documentos; sin cambios de código o configuración |

Se usó ProductShape 0.22.0 para los checks pedidos por las instrucciones de sesión; el main inspeccionado declara 0.26.0. OpenSpec se suministró al verificador en un entorno npm temporal después de que el primer intento denunciara su ausencia. ArcShape con `--citations` no pudo resolver ProductShape dentro del worktree sin dependencias instaladas; se comprobaron estructura/enlaces con ArcShape y citas directamente con ProductShape, sin alterar paquetes ni locks. No se ejecutaron builds/tests de backend/web porque no cambiaron, ni pruebas de seguridad o aceptación sobre los sistemas reales.
