# Finora · Plan de implementación móvil

**Desde Windows · iOS primero, Android después** · 14 de diciembre de 2026

El equipo programa en Windows. Para la primera prueba se usa Safari en un iPhone disponible. Para producir el binario se propone un agente macOS de Codemagic, con Xcode instalado. TestFlight entrega la versión firmada al iPhone. El plan no requiere disponer de una Mac propia.

| Objetivo | Entorno | Requisito de Apple |
|---|---|---|
| Revisar el diseño y los flujos web | Windows + Safari del iPhone, o vista móvil del navegador como aproximación | Sin membresía de pago |
| Comprobar que el proyecto iOS compila | Codemagic con macOS y Xcode, destino simulador | Sin firma de distribución. El resultado no se instala en el iPhone. |
| Instalar la beta de Capacitor en un iPhone | Codemagic, App Store Connect y TestFlight | Membresía activa del equipo en Apple Developer Program y permisos de firma |
| Desarrollar y compilar Android más adelante | Windows con Android Studio | Ninguno |

**Costos de referencia.** Al consultar el plan individual, Codemagic ofrece 500 minutos mensuales incluidos en Mac mini M2. El plan es para un usuario. Si el equipo comparte acceso, revisar las condiciones de su plan. Apple publica US$99 anuales por membresía, con posibles variaciones regionales. Si el equipo ya dispone de una membresía que permita firmar Finora, solicitar acceso al titular. El alojamiento de pruebas y el consumo adicional de compilación se presupuestan aparte.

**Primer resultado con la beta instalada.** Desde un iPhone físico, iniciar sesión con una cuenta de prueba, seleccionar el usuario A, registrar un egreso de RD$125.50 desde Mi resumen y verificarlo una sola vez en la web. Cambiar al usuario B sin ver datos de A. Volver a A, cerrar sesión y comprobar que la app ya no muestra información privada.

**Decisión propuesta.** Integrar Capacitor en `frontend/`. La app instala los archivos generados por Vite y los presenta mediante WKWebView en iOS. El frontend conserva React, TypeScript, Tailwind, React Router, TanStack Query, React Hook Form, Zod y Recharts. La API ASP.NET Core, Identity, los módulos de negocio, EF Core y MySQL siguen en el servidor. El binario móvil se conecta a la API por HTTPS. La previsualización web local se limita a datos ficticios en una red privada.

**Alcance inicial propuesto.** Aplicación instalada y conectada a internet, con las funciones personales del rol User. La administración completa continúa en web durante el piloto. Android, sincronización offline, biometría y publicación pública quedan para decisiones posteriores. El plan no elimina ningún módulo existente.

**Base de revisión.** README aportado y lectura del [código de Finora en la revisión 091644d](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/tree/091644d28894d5ba0332375a80ce9f889e94d0fa). El documento distingue el código revisado de los cambios propuestos. No se compiló la app, no se modificó el repositorio y no se conectaron servicios externos de compilación o distribución. La plantilla incluida es una propuesta para validar en el proveedor. Si se trabaja en otra rama, comparar los archivos enlazados antes de aplicar el plan.

## 1. Qué aprovechar y qué cambiar

| Evidencia en el repositorio | Decisión para iOS |
|---|---|
| [package.json](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/package.json) compila con `tsc -b && vite build`. [Vite](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/vite.config.ts#L12-L18) redirige `/api` a `localhost:5080` durante desarrollo. | Empaquetar `dist/` y proporcionar una URL absoluta de la API en la compilación móvil. Mantener intacto el proxy web. |
| [httpClient.ts](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/shared/api/httpClient.ts#L41-L125) ya usa `VITE_API_URL`. Hay un `fetch` para CSRF y otro para las peticiones de negocio. | Reutilizar la variable, incluidos los caracteres `/api` al final. Hacer que ambas llamadas pasen por el mismo transporte y almacén de cookies. |
| [Program.cs](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/src/Finanzas.Api/Program.cs#L15-L82) configura CORS con credenciales, el middleware antifalsificación y `/health` público. | Probar conectividad sin credenciales y luego la sesión. La comprobación básica de salud no acredita acceso a MySQL. |
| [IdentityConfiguration.cs](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/src/Modules/Finanzas.Modules.Identidad/Infrastructure/Identity/IdentityConfiguration.cs#L42-L103) configura `finanzas.auth` y `finanzas.csrf`. [Login.cs](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/src/Modules/Finanzas.Modules.Identidad/Features/Auth/Login.cs#L74) usa `isPersistent: false`. | Probar las dos cookies y separar reanudación de arranque en frío. Un ticket de ocho horas con renovación deslizante no garantiza que la sesión sobreviva al cierre del proceso. |
| [MiResumenPage](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/features/mis-finanzas/pages/MiResumenPage.tsx) ya consulta datos propios y permite registrar una transacción. [Router](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/app/router.tsx) reserva el tablero raíz a Admin. | Empezar por `/mi-resumen`. Esta pantalla permite comprobar lectura y escritura antes de adaptar los demás módulos. |
| [DataTable](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/shared/ui/DataTable.tsx#L36-L40) exige un mínimo de 640 px. [Modal](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/shared/ui/Modal.tsx) usa un diálogo con alto máximo de 85vh. | Añadir una lista compacta de movimientos y comprobar formularios con el teclado abierto. Mantener la tabla web en pantallas grandes. |

## 2. Orden de trabajo

| Entrega | Responsable sugerido | Depende de | Condición para avanzar |
|---|---|---|---|
| FIO-00 · Vista previa | Frontend en Windows | API y Vite locales | La página abre desde el iPhone y los controles se pueden usar en la pantalla pequeña. |
| FIO-01 · Entorno de pruebas | Backend | Base MySQL aislada | Login web operativo y `/health` accesible por HTTPS desde el iPhone. |
| FIO-02A · Compilación remota | Frontend | Capacitor y Codemagic | Se genera una app de simulador sin firma. |
| FIO-02B · Primera beta interna | Responsable de firma | 01, 02A y Apple Developer | TestFlight instala la app. Abre el login con Vite apagado. |
| FIO-03 · Sesión y primera transacción | Frontend + backend | 01 y 02B | Pasa la prueba de RD$125.50 con dos usuarios financieros y cierre de sesión. |
| FIO-04 · Interfaz y ciclo de vida | Frontend / iOS | 03 | Se puede completar la operación con una mano, reanudar sin filtrar datos y recuperarse de errores de red. |
| FIO-05 · Paridad personal | Equipo + QA | 04 | Pasan los escenarios de transacciones, catálogos, límites, perfil y cortes. |
| FIO-06 · Beta de iOS | Responsable de publicación | 05 | Instalación limpia y actualización verificadas por el equipo. La beta se amplía después de validar los datos. |
| FIO-07 · Android | Frontend / Android | 03 estable y piloto iOS validado | La misma matriz de pruebas pasa en un Android real. |

## 3. FIO-00 y FIO-01 · De Windows al iPhone

### Vista previa local desde PowerShell

Usar una red Wi-Fi privada de confianza, datos ficticios y una base de pruebas. La PC también puede estar conectada por cable a la misma red. Si no hay un iPhone disponible, iniciar el diseño con la vista móvil del navegador de Windows y dejar pendiente la prueba física en iOS.

1. Desde la raíz del repositorio, con los requisitos del README y los secretos locales ya configurados, iniciar la API en una terminal. Si MySQL ya está corriendo, omitir la primera línea.

```powershell
.\scripts\mysql\iniciar-mysql.ps1
dotnet run --project src/Finanzas.Api
```

2. Abrir otra ventana de PowerShell en la raíz. Elegir la IPv4 de la interfaz que comparte red con el iPhone y sustituir la IP de ejemplo antes de ejecutar Vite.

```powershell
ipconfig
Set-Location frontend
npm ci
npm run dev -- --host 192.168.1.25 --port 5173 --strictPort
```

3. En Safari, abrir `http://192.168.1.25:5173` con la IP real. En la web local dejar `VITE_API_URL` sin definir o en `/api`. El proxy de Vite reenvía las rutas `/api` a `http://localhost:5080` dentro de Windows. El teléfono solo necesita alcanzar el puerto 5173. No abrir los puertos de MySQL ni de la API al exterior.
4. Si la web no abre, revisar la IPv4, el aislamiento entre clientes Wi-Fi y la autorización de Node en el perfil privado del firewall de Windows. No desactivar el firewall. Para probar la comunicación con la API desde el mismo origen se puede consultar `/api/auth/me`. Una respuesta `401` sin sesión indica que la solicitud alcanzó la API. `/health` no está cubierto por el proxy `/api`.
5. Revisar tamaños, navegación y teclado. Para datos sensibles utilizar exclusivamente HTTPS de confianza. Al terminar, detener Vite con Ctrl+C. La vista de desarrollo depende de la PC encendida.

**Prueba web independiente de la PC.** Si hace falta demostrar Finora sin tener Vite abierto, publicar `frontend/dist` en un host HTTPS de pruebas. Configurar el mismo origen para `/api/*` mediante proxy inverso y devolver `index.html` en las rutas del cliente. Preservar cookies y cabeceras. En Safari se puede usar Compartir → Agregar a pantalla de inicio → Abrir como app web. Esto no comprueba el transporte HTTP nativo ni habilita el uso sin conexión.

### FIO-01 · Servidor HTTPS para la app instalada

1. Ejecutar desde la raíz `dotnet test --solution Finanzas.slnx`. Confirmar que las pruebas de integración con MySQL realmente corrieron. El README indica que se omiten si MySQL no está disponible. En `frontend/` ejecutar `npm ci`, `npm test` y `npm run build`. Guardar los resultados previos.
2. Usar un entorno de pruebas accesible desde el iPhone con certificado HTTPS de confianza. Para el primer ensayo puede ser un servidor interno accesible por una red de confianza. Exponer solo la API necesaria, mantener MySQL privado y evitar publicar el perfil Development con Scalar o datos reales. Conservar la configuración de producción.
3. Configurar en el servidor `ConnectionStrings__Finanzas`, migraciones de los cinco módulos y alta del administrador de pruebas mediante secretos. Verificar migraciones explícitamente, pues [appsettings.json](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/src/Finanzas.Api/appsettings.json) trae `MigrateOnStartup` desactivado. Preparar una cuenta sin vínculo, otra con un solo usuario y una con dos usuarios A/B. Crear conceptos y medios de pago activos, un período abierto y uno cerrado.
4. Comprobar desde Safari `GET https://<host-de-pruebas>/health`. Al llegar a FIO-02B, desde la app instalada, probar la misma URL y `GET /api/auth/csrf`. En el iPhone físico `localhost` es el teléfono. Evitar excepciones globales de App Transport Security.
5. Revisar el calendario. [El servidor calcula Hoy con la hora local](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/src/BuildingBlocks/Finanzas.SharedKernel/Time/TimeProviderExtensions.cs) y [el cliente utiliza la fecha del dispositivo](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/shared/lib/format.ts). Si el calendario contable acordado es el dominicano, probar `America/Santo_Domingo` con un host en UTC. A las 20:30 en RD ya es el día siguiente en UTC. Confirmar que el cierre y las restricciones de fecha concuerdan. Conservar los instantes de auditoría en UTC.

## 4. FIO-02 · Generar iOS desde Windows

### A. Preparación en Windows

Capacitor 9 requiere Node.js 24+ y Xcode 27+. Instalar Node.js 24 en Windows y seleccionar Xcode 27 o posterior en la máquina remota. Como objetivo inicial, probar iOS 16.4 o posterior por la compatibilidad de Tailwind CSS 4 y Vite. Confirmar el mínimo definitivo en el proyecto generado y con los dispositivos previstos.

Desde la raíz de una rama de trabajo, ejecutar una sola vez en PowerShell. Antes de iniciar, sustituir `com.example.finora.dev` por el identificador único acordado con el equipo. Debe coincidir con el registro de Apple cuando se firme.

```powershell
Set-Location frontend
node --version
npm ci
npm install --save-exact @capacitor/core@9 @capacitor/ios@9
npm install --save-dev --save-exact @capacitor/cli@9
npx cap init Finora com.example.finora.dev --web-dir dist
npm test
npm run build
```

Confirmar `webDir: 'dist'` en la configuración de Capacitor y la presencia de `dist/index.html`. Omitir `server.url` en binarios distribuidos. Revisar y versionar la configuración, `package.json` y `package-lock.json`. Crear el proyecto iOS desde el agente macOS en el primer build. No se necesita ejecutar Xcode en Windows.

### B. FIO-02A · Compilación sin firma en Codemagic

Conectar el repositorio en Codemagic solo cuando el equipo autorice el acceso. Preparar en el servicio un grupo de variables llamado `finora_staging` que contenga `VITE_API_URL` con la URL real de la API, por ejemplo `https://api-pruebas.example.com/api`. Reemplazar el dominio reservado. El cliente añade `/auth/...` y `/me/...` a esta base. Las variables `VITE_*` se incluyen en la app, de modo que solo deben contener valores públicos. Evitar que los secretos del servidor entren en la compilación móvil.

Colocar `codemagic.yaml` en la raíz del repositorio. Si ya existe, integrar el workflow. Esta plantilla se ejecuta manualmente y asume la estructura estándar de Capacitor 9 con Swift Package Manager.

```yaml
workflows:
  finora-ios-check:
    name: Finora iOS - verificación sin firma
    instance_type: mac_mini_m2
    max_build_duration: 45
    environment:
      node: 24
      xcode: latest
      groups:
        - finora_staging
    scripts:
      - name: Comprobar herramientas y URL
        script: |
          set -eu
          node --version
          xcodebuild -version
          node -e 'const u=new URL(process.env.VITE_API_URL); if(u.protocol!=="https:" || u.username || u.password || u.search || u.hash || u.pathname!=="/api" || /(^|\.)example\.com$/.test(u.hostname) || u.hostname==="localhost") throw Error("Revisar VITE_API_URL")'
      - name: Probar y compilar React
        script: |
          set -eu
          cd frontend
          npm ci
          npm test
          npm run build -- --mode mobile
          test -f dist/index.html
      - name: Crear o sincronizar el proyecto iOS
        script: |
          set -eu
          cd frontend
          if [ ! -d ios ]; then npx cap add ios; fi
          npx cap sync ios
          test -d ios/App/App.xcodeproj
          git ls-files --cached --others --exclude-standard -- ios > /tmp/finora-ios-files.txt
          test -s /tmp/finora-ios-files.txt
          tar -czf "$CM_BUILD_DIR/finora-ios-source.tar.gz" -T /tmp/finora-ios-files.txt
      - name: Compilar para simulador
        script: |
          set -eu
          cd frontend
          xcodebuild -project ios/App/App.xcodeproj -scheme App -configuration Debug -sdk iphonesimulator -destination 'generic/platform=iOS Simulator' -derivedDataPath "$CM_BUILD_DIR/build" CODE_SIGNING_ALLOWED=NO build
    artifacts:
      - finora-ios-source.tar.gz
      - build/Build/Products/Debug-iphonesimulator/*.app
```

**Cómo conservar el proyecto generado.** Tras el primer build, descargar el archivo de fuentes desde los artefactos privados de Codemagic, inspeccionar su contenido con `tar -tzf finora-ios-source.tar.gz` y extraerlo dentro de `frontend/` en Windows donde todavía no exista `ios/`. Revisar y versionar `frontend/ios/`, sin certificados ni datos locales. Retirar las líneas de empaquetado de fuentes y su artefacto en ejecuciones posteriores. Conservar `npx cap sync ios` en cada build. Esto permite mantener los cambios de iconos, ajustes de privacidad y código Swift. Si cambia la imagen de compilación, revisar Xcode y fijar la versión compatible validada.

**Qué demuestra el resultado.** El artefacto `.app` se construye para el simulador y no se instala en el iPhone. Esta tarea solo compila. Para hacer pruebas de ejecución sin Mac local se pueden añadir pruebas automatizadas sobre un simulador del agente. Si se necesita inspección interactiva con Xcode, habrá que disponer de una sesión macOS remota o prestada.

### C. FIO-02B · Primera instalación en el iPhone mediante TestFlight

1. Con una membresía de Apple Developer activa, registrar el Bundle ID explícito y crear la ficha de la app en App Store Connect desde el navegador de Windows. Si la membresía es del equipo, usar los permisos que le correspondan al responsable de firma.
2. Configurar en Codemagic la integración de App Store Connect. Gestionar allí la clave privada, el certificado de distribución y el perfil de aprovisionamiento App Store que corresponda al identificador. No versionar claves `.p8`, archivos `.p12` o contraseñas.
3. Crear un segundo workflow manual para una rama protegida. Reutilizar los pasos de instalación, build móvil y sincronización. Configurar `integrations.app_store_connect`, `environment.ios_signing.distribution_type: app_store` y `bundle_identifier`. Incrementar el número de compilación en cada subida. Ejecutar los siguientes comandos en el agente macOS desde la raíz del repositorio una vez preparada la firma.

```bash
set -eu
cd frontend
xcode-project use-profiles --project ios/App/App.xcodeproj
(cd ios/App && agvtool new-version -all "$BUILD_NUMBER")
xcode-project build-ipa --project ios/App/App.xcodeproj --scheme App
```

4. Usar `BUILD_NUMBER` solo si supera al último enviado para esa versión. Si hay subidas anteriores o varios flujos, consultar App Store Connect y asignar el siguiente número libre. Recoger `frontend/build/ios/ipa/*.ipa` y configurar `publishing.app_store_connect` con la integración. El workflow sin firma sigue separado del que sube builds. No exponer secretos a ramas o contribuciones sin revisar.
5. Cuando Apple procese el build, resolver la declaración de exportación si aparece y agregar el build a un grupo de testers internos habilitados. Aceptar la invitación en TestFlight en el iPhone. Para testers externos puede requerirse revisión beta.
6. Apagar Vite y verificar el arranque, la URL HTTPS de la API y la prueba FIO-03. Sin acceso a la membresía, dejar pendiente esta validación y avanzar con las tareas de interfaz web.

**Trabajo diario.** Validar los cambios de diseño con Vite en la red privada. Ejecutar el build remoto ante cambios de plugins, configuración iOS o hitos funcionales. Enviar a TestFlight solo las versiones que necesiten prueba en el dispositivo, evitando consumir minutos de compilación por cada cambio de estilo.

## 5. FIO-03 · Prueba decisiva de autenticación y datos

### Transporte propuesto

Con la configuración predeterminada, el frontend de iOS parte de `capacitor://localhost` y la API estará en un host HTTPS. Las solicitudes de `fetch` del WebView son entre sitios. La política `SameSite=Strict` de Finora y las restricciones de cookies de WebKit hacen que el flujo web requiera validación en dispositivo. Autorizar un origen en CORS no garantiza la entrega de cookies.

1. **Web.** Conservar `fetch` con `credentials: 'include'`, el proxy local y el contrato actual de `http.get/post/put/patch/delete`.
2. **iOS.** Probar `CapacitorHttp.request` en un adaptador elegido por plataforma dentro de `shared/api/`. Hacer pasar por él tanto `obtenerTokenCsrf()` como `request()`. Mantener un solo almacén de cookies en todo el flujo. Normalizar `status`, JSON, respuesta vacía `204`, errores de red y `ProblemDetails` al formato del cliente actual. La API nativa devuelve datos y estado, no un objeto `Response` de navegador. Evitar parchear todo `fetch` sin necesidad.
3. **Criterio de seguridad.** Verificar que la capa nativa conserve las cookies cuando se renuevan y que el puente instalado no permita recuperar la cookie de sesión desde JavaScript, incluidos encabezados `Set-Cookie` o APIs de cookies. No copiarla a React, localStorage, Preferences ni registros. Limitar destinos al host previsto y evitar cargar páginas remotas no confiables en el WebView. Revisar el manejo de redirecciones.
4. **Si falla la prueba.** Aislar si se pierde la cookie de sesión, la de antifalsificación o el token de la cabecera. Si el plugin no proporciona el aislamiento o el comportamiento necesarios, usar un puente iOS acotado con `URLSession` y almacén de sesión propio que exponga solo rutas permitidas, estado y datos de respuesta. Evitar acceso a ese almacén desde otros plugins. Si se evalúa un esquema móvil de tokens, tratarlo como proyecto aparte con revocación, selección de usuario y almacenamiento seguro. Mantener la autenticación web vigente.
5. **Si se prueba el transporte web por separado.** Verificar el origen observado, el preflight y `Cors:Origins` en pruebas. Considerar `SameSite=None; Secure` solo en un entorno aislado para diagnosticar el comportamiento entre sitios. El ajuste de Finora se aplica a ambas cookies. Mantener CSRF habilitado. Una llamada HTTP nativa no depende del CORS del navegador. Nunca usar un comodín con credenciales.

### Secuencia de aceptación en el iPhone

| Paso | Operación sobre la API | Resultado que debe observar QA |
|---|---|---|
| 1 | `GET /api/auth/csrf` | Respuesta con token de solicitud en memoria y cookie antifalsificación gestionada por el transporte. |
| 2 | `POST /api/auth/login` con `X-XSRF-TOKEN` | Sesión de la cuenta de prueba. Descartar el token previo al cambio de identidad. |
| 3 | `GET /api/auth/me` y `GET /api/me/usuarios-financieros` | Identidad correcta y elección requerida para la cuenta con A y B. |
| 4 | Renovar CSRF, `POST /api/me/usuario-financiero` con `{ usuarioId }` y leer `GET /api/me/usuario-financiero` | A queda activo en la sesión. Se conserva la cookie reemitida. |
| 5 | `GET /api/me/transacciones/resumen` y `GET /api/me/transacciones/limite-egresos` | Cifras iniciales de A iguales a las de la web para el mismo período. |
| 6 | `POST /api/me/transacciones` con cabecera CSRF y sin `usuarioId` | Registrar un egreso de RD$125.50 con un concepto activo de A. Verificar en la web, tras actualizar, un único movimiento y una reducción del balance de RD$125.50. |
| 7 | Cambiar a B, después volver a A | B conserva su saldo original y sus propios catálogos. El egreso solo se ve en A. No mostrar datos de A durante la carga de B. |
| 8 | `POST /api/auth/logout` con CSRF y después `GET /api/auth/me` | La API responde `401` a la consulta posterior. Volver atrás o reabrir no muestra saldos. |

**Regla de avance.** Probar el flujo anterior con el binario instalado. No dar la sesión por validada por un login exitoso aislado o por una prueba en Safari. Registrar solo el resultado de cada paso, estado HTTP, versión y entorno, sin guardar credenciales, cookies, números de tarjeta ni cuerpos financieros.

## 6. FIO-04 · Interfaz, privacidad y reanudación

### Pantallas y navegación

- **Entrar y elegir usuario.** Conservar `/login` y `/seleccionar-usuario`. En [AppLayout.tsx](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/app/layout/AppLayout.tsx) la identificación textual de la sesión se oculta en pantallas pequeñas con `hidden ... sm:block`. Mostrar siempre el usuario financiero activo en el encabezado móvil, el formulario de movimiento y las confirmaciones de corte. Separar la selección personal de la preferencia de administrador de [UsuarioActivoContext](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/features/usuarios/UsuarioActivoContext.tsx).
- **Navegación propuesta.** Usar Resumen, Movimientos, Cortes y Más. Desde Más abrir perfil, catálogos, cambio de usuario y salida. Hacer visible la acción Registrar en Resumen y Movimientos. Mantener las rutas y permisos. Probar arranque, rutas cargadas de forma diferida, retorno desde formularios y enlaces internos antes de cambiar el router.
- **Movimientos.** En [MisFinanzasPage](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/features/mis-finanzas/pages/MisFinanzasPage.tsx#L239-L251) renderizar en móvil una lista con concepto, fecha, monto, tipo y estado. Tocar una fila abre los detalles y las acciones permitidas. Conservar filtros, paginación, totales, confirmación de anulación y el componente de tabla para escritorio.
- **Formulario.** Reutilizar [TransaccionForm](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/features/transacciones/TransaccionForm.tsx#L320-L350). Probar teclado decimal, separadores regionales, centavos, fecha, desplazamiento y botón Guardar. Si una entrada resulta ambigua, pedir corrección. Evitar que RD$125.50 se interprete como RD$12,550. Priorizar un formulario de pantalla completa en iPhone. Conservar la proyección del límite y las reglas del backend.
- **Dispositivo.** Revisar `frontend/index.html`, `src/index.css` y el layout. Usar `viewport-fit=cover` si se implementa una interfaz de borde a borde, con márgenes seguros mediante `env(safe-area-inset-*)` sin duplicar espacio. Comprobar teclado, zonas táctiles de 44 × 44 pt, VoiceOver, texto ampliado y tema oscuro. Mantener etiquetas e iconos en los gráficos. Evaluar empaquetar Inter localmente o usar la fuente del sistema para evitar depender de Google Fonts al arrancar.

### Estado de la aplicación

1. [main.tsx](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/main.tsx#L12-L19) desactiva `refetchOnWindowFocus`. [AuthProvider](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/features/auth/components/AuthProvider.tsx#L10-L36) y [misFinanzas.api.ts](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/features/mis-finanzas/api/misFinanzas.api.ts#L52-L84) permiten cinco minutos de caché para la sesión y la lista de usuarios. Al reanudar, escuchar `appStateChange` con `@capacitor/app` y forzar una comprobación de sesión y usuario activo antes de volver a mostrar datos protegidos. Evitar listeners duplicados y solicitudes simultáneas de revalidación.
2. Al cambiar de cuenta o usuario, conservar la limpieza de caché actual. Cancelar lecturas pendientes cuando sea posible, descartar respuestas del contexto anterior y reiniciar formularios y detalles. Bloquear el cambio durante una escritura. Si se usa `keepPreviousData`, limitarlo a páginas del mismo usuario. Probar una consulta lenta de A que termina después de entrar a B.
3. Al pasar a segundo plano, cubrir las vistas financieras en el selector de apps. Evaluar `@capacitor/privacy-screen`. Al cerrar el proceso, consultar `/auth/me` al reiniciar y aceptar que se solicite login. Si el cierre de sesión falla por red, cerrar el acceso local, retirar la sesión del transporte y comunicar que el cierre remoto no se pudo confirmar. Evitar que la sesión reaparezca al reconectar.
4. Conservar el único reintento tras `400 auth.csrf_invalido`, que el [middleware](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/src/Finanzas.Api/Infrastructure/AntiforgeryValidationMiddleware.cs) rechaza antes de ejecutar la operación. Si se pierde la respuesta tras un envío, mostrar **Resultado pendiente de confirmar**, actualizar el historial y verificar antes de repetir. Desactivar doble toque. Para reintentos automáticos futuros, diseñar idempotencia en servidor por cuenta, usuario financiero y operación.
5. Evitar persistir el caché financiero, cuerpos de mutaciones o datos completos de tarjetas. Verificar que logs de Xcode, herramientas de análisis y reportes de fallos no los capturen. Revisar si el número completo de tarjeta es necesario para el producto antes de una salida pública. Para el piloto usar solo datos sintéticos. El enmascarado por sí solo no demuestra cumplimiento normativo.

## 7. FIO-05 · Matriz de pruebas para aprobar el piloto

Ejecutar sobre una base de pruebas. Usar una web actualizada para la comparación y al menos un iPhone físico. Registrar versión, dispositivo, resultado y evidencia anonimizada. Probar también un formato compacto en el navegador. Para evaluar iOS en ese tamaño, usar un dispositivo adicional o un simulador remoto.

| Caso | Resultado esperado |
|---|---|
| Cuenta sin vínculo, con uno y con varios | Sin vínculo se muestra el aviso correspondiente. Con uno se entra directamente. Con varios se solicita selección. `409 usuarios.seleccion_requerida` conduce al selector. |
| Datos propios y permisos | No enviar `usuarioId` en escrituras de movimientos propios. Otro usuario no puede ver un movimiento de A. `404` para recurso ajeno, `403` para administración sin permiso. Probar restricciones en API además de UI. |
| Sesión revocada | Tras el intervalo configurado de revalidación, un cambio de credenciales o desactivación impide recuperar datos. El cliente limpia la vista con `401`. Un fallo de red no se interpreta como contraseña inválida. |
| Datos y coherencia | Registrar un ingreso y un egreso, editar y anular. Comparar el balance, el límite y el historial con la web para el mismo usuario y período. Las anuladas se conservan sin sumar. |
| Tope de gasto | Con límite RD$1,000 y gasto de RD$790, sumar RD$10 activa `Alerta`. Superar RD$1,000 activa `Excedido`. Con límite 0 se respeta el modo sin límite. |
| Catálogos | Conceptos globales de solo lectura para User. Personales aislados por usuario. Al editar, preservar el concepto inactivo ya seleccionado cuando la regla lo permite. |
| Corte | Simular sin guardar, procesar un período vencido, impedir duplicados y cambios en fechas cerradas, revertir únicamente el último corte. Verificar que B sigue igual. |
| Calendario | Probar fin de mes, febrero con día de corte 31, fecha futura y cambio de día entre UTC y RD. |
| Interrupciones | Doble toque, pérdida de red después de guardar, cambio de Wi-Fi a datos y reanudación. Sin duplicados ni confirmaciones engañosas. |
| Privacidad | Pantalla de aplicaciones recientes sin saldos, sin datos visibles después de logout, sin tarjeta completa en historial ni registros. |
| Interfaz | Dispositivo pequeño y grande, teclado y texto aumentado. Registro completo sin desplazamiento lateral de la página ni botones tapados. |
| Regresión web | `npm test`, `npm run build` y `dotnet test --solution Finanzas.slnx` con MySQL activo. Verificar también selección, administración y reportes en navegador. |

**Automatización sugerida.** Cubrir con Vitest el transporte, `204`, errores tipados, cambio de sesión y reintento CSRF. Con xUnit y MySQL verificar autorización, aislamiento, límite y cortes. Las pruebas de escritorio no sustituyen la validación de cookies y teclado en iOS.

## 8. FIO-06 y FIO-07 · Distribución y Android

**Prueba personal.** Se puede dar por cumplido el objetivo inicial cuando la app instalada desde TestFlight supera la prueba FIO-03 en un iPhone, aunque todavía falte adaptar otras vistas.

**Ampliación de la beta.** Antes de invitar al resto del equipo, completar FIO-04 y FIO-05. Revisar firma, ícono, versión, número de compilación, destino HTTPS, permisos y privacidad de los SDK. Repetir el workflow firmado de Codemagic para subir una versión nueva a App Store Connect. Asignar testers internos habilitados o seguir el proceso de beta externa. Probar instalación limpia y actualización. Conservar la versión web como alternativa de acceso.

**App Store, si se decide publicar.** Preparar política y declaraciones de privacidad, cuenta de demostración con datos ficticios y servidor accesible. Validar la utilidad móvil según 4.2, si corresponde una entidad jurídica según 5.1.1(ix) por los datos tratados y si aplica eliminación de cuenta según 5.1.1(v). El alta administrativa actual requiere revisar el flujo concreto antes de concluir qué exige Apple. Evitar comprometer una fecha de aprobación.

**Administración y reportes.** Si se exige paridad total, abrir tareas explícitas para usuarios, roles, credenciales, catálogos globales, lotes, reportes y exportación. [excel.ts](https://github.com/EurisAquino/Sistema-de-Gesti-n-de-las-Finanzas-Personales/blob/091644d28894d5ba0332375a80ce9f889e94d0fa/frontend/src/shared/lib/excel.ts) descarga mediante un enlace y Blob. La impresión del reporte usa `window.print()`. Probar ambos mecanismos antes de habilitarlos. Para móvil, valorar guardar temporalmente el archivo en el espacio privado de la app, compartirlo mediante la hoja del sistema y eliminar el temporal.

**Android.** Desde Windows con Android Studio y el SDK compatible, usar el mismo frontend. Configurar la misma URL HTTPS de pruebas en `frontend/.env.mobile.local` para la compilación local. Ejecutar en `frontend/` una sola vez la instalación y `cap add android`.

```bash
npm install --save-exact @capacitor/android@9
npm run build -- --mode mobile
npx cap add android
npx cap sync android
npx cap open android
```

Repetir FIO-03 con las cookies del transporte Android. El origen web predeterminado es `https://localhost`. Comprobar el botón Atrás, teclado, barras del sistema, cambios de actividad y reanudación. Si iOS requirió un puente Swift específico, Android necesitará su propio adaptador bajo el mismo contrato. Mantener los módulos de negocio en .NET.

## 9. Referencias técnicas

- Capacitor · [Instalación](https://capacitorjs.com/docs/getting-started), [requisitos de la versión 9](https://capacitorjs.com/docs/updating/9-0), [iOS](https://capacitorjs.com/docs/ios), [Android](https://capacitorjs.com/docs/android) y [configuración](https://capacitorjs.com/docs/config).
- Vite · [Variables por entorno](https://vite.dev/guide/env-and-mode) y [compilación](https://vite.dev/guide/build). Tailwind · [Compatibilidad de navegadores](https://tailwindcss.com/docs/compatibility).
- WebKit · [Prevención de rastreo en WKWebView](https://webkit.org/blog/10882/app-bound-domains/). Microsoft · [Antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) y [CORS](https://learn.microsoft.com/en-us/aspnet/core/security/cors?view=aspnetcore-10.0).
- Capacitor · [HTTP](https://capacitorjs.com/docs/apis/http), [cookies](https://capacitorjs.com/docs/apis/cookies), [ciclo de vida](https://capacitorjs.com/docs/apis/app), [privacidad en segundo plano](https://capacitorjs.com/docs/apis/privacy-screen) y [compartir](https://capacitorjs.com/docs/apis/share).
- Apple · [Pruebas con cuenta personal](https://developer.apple.com/help/account/basics/about-your-developer-account), [TestFlight](https://developer.apple.com/testflight/), [botones](https://developer.apple.com/design/human-interface-guidelines/buttons) y [revisión de aplicaciones](https://developer.apple.com/app-store/review/guidelines/).


- Windows y Safari · [Escucha en la red local con Vite](https://vite.dev/config/server-options) y [acceso desde la pantalla de inicio](https://support.apple.com/es-mx/guide/iphone/iphea86e5236/ios).
- Codemagic · [Proyectos Capacitor](https://docs.codemagic.io/yaml-quick-start/building-an-ionic-app/), [build de simulador](https://docs.codemagic.io/yaml-code-signing/ios-simulator-builds/), [firma de iOS](https://docs.codemagic.io/yaml-code-signing/signing-ios/) y [publicación en App Store Connect](https://docs.codemagic.io/yaml-publishing/app-store-connect/).
- Costos · [Planes de Codemagic](https://codemagic.io/pricing/) y [membresía Apple Developer](https://developer.apple.com/programs/enroll/).
