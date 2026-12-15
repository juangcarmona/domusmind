# Revisión adversarial: identidad central y alcance de una intrusión

Fecha: 2026-12-15. Revisión propia de documentos y código, sin explotación, pruebas sobre servicios reales ni revisión independiente.

Contexto y evidencia: [análisis principal](2026-12-15-keycloak-security-impact.md). Ejecución y propietarios: [metaplan](../plans/2026-12-15-centralized-identity-and-isolation.md).

## Qué se intenta proteger

Datos familiares y de menores; capacidad de leer o modificar recursos; identidades y sesiones; concesiones a agentes; claves VPN; hosts, almacenamiento, backups, inferencia y controles de administración. La confidencialidad importa también para una integración de solo lectura: una agenda puede revelar ubicación y horarios.

Se asume que puede caer un móvil, una aplicación publicada, el VPS o un agente. También se evalúan el compromiso del gateway y del IdP, que pertenecen a la base de confianza y tienen consecuencias mayores. No se asignan probabilidades numéricas ni se presentan escenarios como vulnerabilidades reproducidas.

Prioridad «bloqueante»: el diseño no debe activarse sin control y evidencia. «Alta»: debe resolverse o aceptarse explícitamente antes de uso familiar. Los riesgos residuales no se vuelven aceptados por aparecer aquí.

## Primera pasada: atacar la propuesta inicial

| ID / prioridad | Escenario y supuesto que falla | Control requerido y prueba falsable | Riesgo residual |
| --- | --- | --- | --- |
| T01 bloqueante | Se roba la clave VPN del móvil; «estar en WireGuard significa ser de confianza» | Peer propio, permisos mínimos por destino/puerto y revocación individual. Desde ese peer comprobar que funcionan HTTPS familiar/DNS y fallan SSH, BD, gestión, inferencia y otros peers | El atacante conserva acceso de red a servicios familiares hasta revocar el peer |
| T02 bloqueante | Malware usa el móvil con VPN y sesión ya abiertas; «MFA resuelve dispositivo comprometido» | Denegación local inmediata, sesiones de servidor revocables, reautenticación para operaciones sensibles y administración desde otro dispositivo. Reutilizar sesión capturada antes/después de la baja | Puede leer y actuar dentro de permisos válidos mientras el dispositivo siga comprometido; MFA no certifica el endpoint |
| T03 bloqueante | Root en edge-hub utiliza la ruta privada; «WireGuard protege del VPS» | Allowlist de servicios publicada, rechazo en destino y gestión por camino separado. Probar desde el VPS que no llega a IdP/gestión/aplicación privada/BD | El VPS puede atacar los servicios que se le permita alcanzar y ver tráfico que termine en él |
| T04 bloqueante | El hub comprometido falsifica el origen de otro peer; «una IP VPN administrativa basta» | Separar gestión de ese hub, autenticar servicio/administrador además de IP y negar rutas hacia gestión. Probar con un origen equivalente en laboratorio | Compartir host root o terminación del canal sigue uniendo los dominios de confianza |
| T05 bloqueante | App pública con ejecución remota pivota a BD, IdP o fábrica de agentes | UID/BD/secretos propios, sin Docker socket, sin capacidades privilegiadas, egress limitado y aislamiento de host/VM según alcance. Probar la matriz desde el contenedor publicado | Su propia BD/secretos y permisos permitidos quedan expuestos; contenedores comparten kernel |
| T06 bloqueante | El backend responde por IP:puerto o IPv6 saltándose proxy | Bind privado/loopback según topología y reglas efectivas Docker/host/router. Probar público, LAN, WG y Docker, IPv4/IPv6, tras reinicio | Un origen permitido todavía puede atacar rutas HTTP accesibles |
| T07 alta | Cabeceras de proxy falsificadas alteran IP, scheme, issuer o controles | Proxies y saltos explícitos, sobrescritura de cabeceras en el borde y host permitido. Probar `Forwarded`, `X-Forwarded-*`, Host alternativo y acceso directo | Un proxy realmente comprometido forma parte del camino de confianza |
| T08 bloqueante | Cuenta de Keycloak crea acceso familiar automáticamente o email reciclado reasigna persona | Invitación válida/email verificado solo para vinculación inicial; unicidad de `(iss, sub)`; validación posterior por vínculo. Probar email cambiado/duplicado, invitación revocada y carreras | Una cuenta ya vinculada robada conserva sus permisos hasta bloqueo |
| T09 bloqueante | Un cliente Herd usa `manager`/`admin` global para ampliar permisos | Roles por cliente mínimos, reglas de familia en handlers y denegación de tokens de otra audiencia/cliente. Probar rol «manager» sin relación familiar | Comprometer IdP o administrador autorizado tiene mayor alcance que comprometer un cliente |
| T10 bloqueante | Un JWT firmado y no expirado sigue funcionando después de revocar | Estado local de sesión/concesión por petición, comprobación online cuando aplique y contrato medido de baja global. Probar el mismo token antes y después del commit de revocación | Petición ya autorizada/en vuelo y contenido ya entregado no se recuperan por revocación |
| T11 bloqueante | Un refresh antiguo renueva tras revocar, rotar o perder autoridad | Rotación, detección de reutilización y validación de concesión/adulto/menores actuales en renovación y lectura. Probar concurrencia, token viejo y cambio de familia/rol | Compromiso del almacenamiento activo permite intentar usar la credencial vigente |
| T12 bloqueante | Prompt injection en evento/documento ordena leer otra familia, ejecutar shell o enviar agenda | Gateway determinista, identidad por kernel, herramientas tipadas, concesión exacta y enforcement independiente en DomusMind. Prueba sintética con instrucciones maliciosas, sin datos reales | Contenido autorizado puede influir en respuestas; los filtros de prompts no garantizan la frontera |
| T13 bloqueante | Datos autorizados salen a un proveedor LLM, memoria compartida, logs o Telegram | Separar capacidades de lectura privada/publicación, limitar contexto y retención, política explícita de proveedor/egress, destinatarios autorizados y no renderizar URLs externas arbitrarias. Probar registros, memoria, errores, enlaces y canal de salida | Lectura autorizada es divulgación al proceso receptor; revocar después no borra lo recibido |
| T14 alta | Un agente afirma llamarse Shepherd o roba concesión de otro | UID único autenticado por kernel, credenciales fuera del contenedor/contexto, vínculo de instancia y concesión, prueba de uso cruzado | El gateway sigue siendo confiable; root del host puede superar este aislamiento |
| T15 bloqueante | Gateway comprometido accede con todas sus credenciales | Mínimo agregado de permisos, sin gestión/secretos ajenos, aislamiento del IdP y gateway, revocación independiente por conexión. Probar desde cuenta equivalente del gateway | Todas las concesiones custodiadas por ese proceso pueden quedar comprometidas; futura separación de adapters requiere diseño propio |
| T16 bloqueante | Realm/administración IdP comprometidos emiten identidades válidas | Cuenta administrativa separada, MFA resistente al phishing, gestión aislada, parches, auditoría y restauración probada. Ninguna app obtiene administración de usuarios/realm | El IdP es raíz de confianza: segmentación y recuperación limitan daño, no garantizan integridad de identidades emitidas |
| T17 alta | SSO permite que un navegador compartido use la cuenta anterior | Sesiones locales separadas por host, logout definido y pruebas de cambio de cuenta. Verificar identidad visible y que una invitación nunca vincula silenciosamente otra persona | Uso indebido de un dispositivo desbloqueado sigue siendo posible |
| T18 bloqueante | Caída o actualización del IdP induce a habilitar contraseñas/fallback abierto | Modo de fallo definido, recuperación de host fuera de SSO, backup probado y prohibición de fail-open. Simular pérdida de DNS/TLS/IdP/BD | La autenticación central introduce interrupciones compartidas |
| T19 bloqueante | Backup antiguo restaura sesiones, concesiones o invitaciones revocadas | Restaurar en aislamiento; invalidar autoridad antigua, preservar registro de revocación necesario o exigir nuevo consentimiento. Probar credenciales anteriores al backup | Se pierden cambios dentro del RPO; restaurar datos no prueba vigencia del consentimiento |
| T20 alta | Inscripción inicial, recuperación o invitación permiten secuestro de cuenta | Setup solo por operador, invitación de un uso con consumo atómico, recuperación en IdP y procedimiento separado para menores. Probar usuario no designado y aceptación concurrente | Email/recuperación son parte de la confianza y requieren protección propia |

Los escenarios T01–T07 aplican a los servicios existentes aunque no se despliegue Keycloak. T08–T11 y T17–T20 son centrales para #281 y la migración. T12–T15 afectan a #387 y Herd. T16 aumenta de alcance cuando varias aplicaciones comparten IdP.

## Segunda pasada: atacar los propios controles

| Control inicialmente considerado suficiente | Contraejemplo | Cambio incorporado a la recomendación |
| --- | --- | --- |
| «IdP solo VPN» | API pública o backend directo siguen expuestos y admiten sesiones ya emitidas | Evaluar privacidad conjunta de aplicación/IdP y cada vía alternativa |
| «MFA/passkeys» | Malware controla una sesión después del login | Aislamiento, mínimos permisos, revocación y dispositivo de gestión aparte |
| «AllowedIPs en móviles» | El usuario/atacante cambia las rutas de su propio cliente | Filtrar en gateway y destino, incluso tráfico dirigido al propio host |
| «IP administrativa distinta» | Root en el hub fabrica tráfico de origen confiable | Camino de administración fuera del hub público; autenticación adicional |
| «UFW activo» | DNAT/forwarding Docker no atraviesa el control esperado | Prueba del flujo real con backend iptables/nftables y reglas persistentes |
| «hostname-admin separado» | Admin REST sigue atendiendo por hostname de login | Bloqueo real en proxy/red y pruebas por ambos nombres/IP |
| «JWT de 5 minutos» | La baja deja hasta 5 minutos de acceso, incumpliendo «siguiente petición» | Concesión/sesión local vigente por petición; medir revocación externa aparte |
| «Cache para no consultar permisos» | Caché positiva conserva autoridad revocada o replay devuelve una agenda vieja | Invalidación consistente o consulta actual para el contrato inmediato; denegar replay de datos tras revocar |
| «Token exchange» | Revocar token original no revoca necesariamente tokens derivados | No usarlo como prueba de propagación; validar estado de concesión en el recurso |
| «Service account» | Identidad técnica válida sin consentimiento de adulto | Separar autenticación técnica y autorización sobre menores; no sustituir #387 silenciosamente |
| «Solo lectura» | Se exfiltran horarios de menores a un destinatario/proveedor no autorizado | Control de canal, destinatario, proveedor y presupuesto de datos, además de scope read |
| «El agente no tiene red» | El gateway sí puede enviar datos al modelo o ejecutar herramientas | Revisar privilegios agregados y salidas del gateway y proveedor |
| «Cada aplicación tiene cliente OIDC» | Una cuenta global/cliente administrativo aún puede comprometer todas | Audiencias/roles mínimos, sin administración IdP y con dominios de confianza explícitos |
| «Export de realm como backup» | Faltan sesiones/revocaciones y configuración necesaria | Backup de BD y material operativo; restauración con invalidación de autoridad |

Estos cambios están reflejados en el análisis y las dependencias del metaplan. La revisión propia reduce errores de diseño, pero no sustituye otra revisión humana/técnica antes de activar controles.

## Tercera pasada: comprobar que la migración no empeora el sistema

Los invariantes de aceptación propuestos son:

1. Una cuenta válida de Keycloak sin invitación/vinculación no recibe datos familiares.
2. Deshabilitar acceso DomusMind deniega la primera petición iniciada tras confirmarse la baja, también con cookie antigua; no cambia el acceso a otras aplicaciones.
3. Revocar una concesión Herd deniega la primera petición posterior con el bearer antiguo, la renovación y la reproducción de resultados guardados. La revocación no recupera datos ya entregados ni promete cancelar retroactivamente una operación en vuelo.
4. Pérdida de autoridad del adulto, cambio de pertenencia de un menor y caducidad invalidan el acceso derivado según el contrato de #387. Esa autoridad se comprueba en DomusMind, no en texto del modelo.
5. Un cliente/agente no reutiliza token de otra audiencia, familia, instancia o concesión. Cambiar IDs o mezclar scopes en argumentos no amplía permiso.
6. La sesión del navegador y la credencial delegada del agente son distintas. Su relación de ciclo de vida se declara: logout humano, bloqueo global, pérdida de acceso local y revocación de una concesión tienen efectos propios y probados.
7. El endpoint de autorización MCP ya no solicita una contraseña local tras activar OIDC para humanos. Cerrar solo `/api/auth/login` dejaría un recorrido alternativo incompatible con el producto.
8. Personas, GUID y datos históricos no se reasignan por correo o por eliminar/recrear una cuenta del IdP. Un nuevo `sub` exige vinculación supervisada.
9. No se amplía `mcp.agenda.read` a lecturas generales ni a escrituras. La transición de emisor no autoriza nuevas capacidades.
10. Un móvil o VPS comprometido no llega a gestión o almacenamiento por una ruta de red alternativa. Una app publicada no se convierte en puente a toda la casa.
11. Una restauración no reactiva credenciales ni consentimiento antiguo. Los fallos de IdP, DNS y certificados no producen acceso anónimo o fallback de contraseña.
12. La política de seguridad no depende de que el modelo obedezca un prompt, ni de que el tráfico venga de una IP privada.

## Matriz de pruebas que debe ejecutar la implementación

| Grupo | Entorno y evidencia | Casos mínimos |
| --- | --- | --- |
| Red | Laboratorio y después orígenes reales acordados, con recibo privado de ruta/destino/puerto/resultado | Internet sin VPN, peer móvil, IoT, VPS, gateway, contenedor de app pública y gestión; IPv4/IPv6, destino directo y proxy; persistencia tras reinicio |
| OIDC/BFF | Keycloak de versión exacta con identidades sintéticas y navegador real | PKCE/state/nonce, issuer/audience equivocados, callback/return URL, cookie, CSRF, XSS residual, logout, expiración, cambio de cuenta y corte del IdP |
| Vinculación | PostgreSQL real y datos sintéticos | Cuenta desconocida, email no verificado, invitación consumida/revocada/reemplazada, doble aceptación, correo cambiado/reciclado y `sub` nuevo |
| Permisos | API y handlers con varias familias/roles y varios recursos | Cuenta disabled, manager en familia ajena, menor fuera de selección, recurso sin familia correcta, roles/scope mezclados y rutas nuevas sin protección |
| Delegación | DomusMind + Herd reales contra datos sintéticos antes de consentimiento familiar | Enrollment, discovery, bearer, refresh y replay; revocación de grant concreto, pérdida de autoridad y separación de instancias; escrituras y broad reads denegados |
| Contención | UID/contenedores/gateway con configuración de prueba | Acceso cruzado a tokens, fs, socket Docker, red directa, manipulación de policy/manifests, instrucciones maliciosas en respuestas y salida externa |
| Recuperación | Restore aislado con copias controladas y secretos sintéticos | Reinicio, restore, rotación de claves, certificados expirados, indisponibilidad de BD/DNS/IdP y autoridad antigua rechazada |
| Familia | Dispositivo de adulto y móvil, después de gates técnicos | Login usable por VPN, identidad correcta, invitación/disabled, una consulta autorizada y siguiente consulta tras revocación; datos/resultados privados |

Cada prueba debe vincularse a commits, imagen/configuración y resultado observado. Un test unitario, un contenedor saludable o una captura del panel Keycloak no prueba la aceptación conjunta. Registrar por separado CI, revisión, despliegue, consentimiento y uso real.

## Contención de un incidente

Procedimiento propuesto, a concretar con los hosts y canales reales:

1. Desde un equipo administrativo confiable, retirar el peer del dispositivo afectado y bloquear su acceso en gateway/destino. La retirada debe alcanzar la configuración activa y persistente.
2. Revocar sesiones del IdP y de aplicaciones afectadas; suspender conexiones/concesiones Herd. Si se desconoce el alcance, pausar la lectura y publicación familiar hasta verificarlo.
3. Revisar metadatos de accesos/operaciones y preservar evidencias sin copiar tokens, payloads o claves a issues/chat. No tomar ausencia de logs como ausencia de intrusión.
4. Rotar credenciales alcanzables desde el componente comprometido, empezando por límites privilegiados; no asumir que rotar la clave VPN invalida sesiones web o tokens delegados.
5. Recuperar/reinstalar el endpoint o host según el alcance, verificar reglas y restauración, y emitir acceso nuevo de forma deliberada. Consentimiento revocado no se restaura automáticamente.

El propietario debe poder ejecutar los primeros pasos aunque Keycloak esté caído. Una cuenta de emergencia de administración del IdP no sustituye el acceso independiente al host y a la red.

## Fuentes técnicas que sustentan los controles

- [NIST SP 800-207](https://csrc.nist.gov/pubs/sp/800/207/final): no otorgar confianza por ubicación de red.
- [WireGuard](https://www.wireguard.com/): identidad de peers y asociación de direcciones, separadas de autorización de aplicación.
- [Docker y firewalls](https://docs.docker.com/engine/network/packet-filtering-firewalls/): comprobar publicación y forwarding efectivos.
- [Keycloak hostname](https://www.keycloak.org/server/hostname) y [proxy](https://www.keycloak.org/server/reverseproxy): hostname administrativo no es un filtro de acceso.
- [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700.html): PKCE, restricciones de audiencia, protección de refresh y ataques a flujos OAuth.
- [Keycloak introspection/revocation](https://www.keycloak.org/securing-apps/oidc-layers): funciones disponibles; su invocación/propagación en la aplicación debe demostrarse.
- [OWASP Prompt Injection](https://genai.owasp.org/llm2026/llm012026-prompt-injection/) y [Excessive Agency](https://genai.owasp.org/llmrisk/llm062025-excessive-agency/): restringir herramientas, privilegios y autonomía fuera del modelo.
- [Keycloak export/import](https://www.keycloak.org/server/importExport): límites del export como recuperación de estado de seguridad.

## Lo que sigue sin estar demostrado

Reglas reales de hosts/router/VPS, IPv6 público, peers y segmentación actuales; versión y ubicación de un futuro Keycloak; material TLS y recuperación; estado de despliegue/consentimiento de #387; latencia de baja global; comportamiento de integraciones cloud sin VPN; decisión sobre datos existentes y menores sin email individual. No se afirma que haya una intrusión ni una vulnerabilidad explotable en un servicio concreto.
