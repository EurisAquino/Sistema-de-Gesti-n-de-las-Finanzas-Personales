# Finora en iOS (y Android más adelante)

La app móvil es la misma aplicación React de `frontend/`, empaquetada con **Capacitor 9**. En iOS se presenta en un WKWebView y habla con la API por HTTPS. La API, la base de datos y la versión web no cambian. El plan completo y sus razones están en [Finora-Plan-iOS-y-Android.md](../Finora-Plan-iOS-y-Android.md). Esta guía explica cómo está montado y cómo continuar.

## Estado

| Entrega | Estado |
|---|---|
| Adaptación de la interfaz a pantallas pequeñas (FIO-00 y la parte visual de FIO-04) | Hecho |
| Capacitor configurado y proyecto iOS versionado en `frontend/ios/` | Hecho |
| FIO-02A · Compilación sin firma en Codemagic | Listo para ejecutar con `codemagic.yaml` |
| FIO-01 · API de pruebas accesible por HTTPS | Pendiente (backend) |
| FIO-02B · Instalación en el iPhone con TestFlight | Pendiente: requiere la membresía de Apple Developer |
| FIO-03 · Prueba de sesión y primera transacción en el iPhone | Pendiente: depende de FIO-01 y FIO-02B |
| FIO-07 · Android | Más adelante |

## La web sigue igual

| Comando (en `frontend/`) | Resultado |
|---|---|
| `npm run dev`, `npm run build` | La web, como siempre. |
| `npm run build:movil` | Los archivos de la app instalada (`vite build --mode mobile`). |
| `npm run movil:ios` | `build:movil` y además `npx cap sync ios`. Requiere macOS o el modo de desarrollador de Windows (ver más abajo). |

- **El código nativo no entra en la web.** `main.tsx` solo carga `src/app/movil/` cuando `import.meta.env.MODE === 'mobile'`; en la compilación web esa rama se elimina. La web sigue usando `fetch` con `credentials: 'include'` y el proxy de Vite.
- **Solo la compilación móvil** añade `viewport-fit=cover` a `index.html`, quita la carga de Google Fonts (la app usa la fuente del sistema) y exige una `VITE_API_URL` válida.
- **Interfaz.** Los cambios visuales solo se activan por debajo de 1024 px de ancho (`max-lg:`, `lg:hidden`). En pantallas de 1024 px o más, la web se ve exactamente como antes. En un teléfono, el navegador muestra el mismo diseño compacto que la app: así se revisa el diseño desde Safari del iPhone sin compilar nada (FIO-00).

## Compilar la app desde Windows

1. Copiar `frontend/.env.mobile.example` como `frontend/.env.mobile.local` (no se versiona) y poner la URL HTTPS de la API de pruebas, terminada en `/api`.
2. Ejecutar `npm run build:movil`.

La compilación se detiene si la URL no es HTTPS, no termina exactamente en `/api`, apunta a `localhost`, sigue siendo un dominio de ejemplo o incluye usuario, contraseña, `?` o `#`. Con un dominio `.invalid` compila, pero avisa de que la app no podrá conectarse.

> Las variables `VITE_*` quedan dentro de la app y cualquiera puede leerlas. Nunca ponga en ellas contraseñas, cadenas de conexión ni otros secretos del servidor.

## Proyecto iOS (`frontend/ios/`)

Lo generó `npx cap add ios` con Swift Package Manager (no usa CocoaPods) y se versiona con estos ajustes:

| Ajuste | Valor | Dónde |
|---|---|---|
| Bundle ID | `io.github.eurisaquino.finora` (provisional) | `capacitor.config.ts` y `PRODUCT_BUNDLE_IDENTIFIER` en `ios/App/App.xcodeproj/project.pbxproj` |
| Nombre visible | Finora | `appName` y `CFBundleDisplayName` en `Info.plist` |
| Dispositivos | Solo iPhone, en vertical | `TARGETED_DEVICE_FAMILY = 1` y `UISupportedInterfaceOrientations` |
| iOS mínimo | 16.4, el mínimo de Safari que admite Tailwind CSS 4 | `IPHONEOS_DEPLOYMENT_TARGET` |
| Idioma de desarrollo | Español | `CFBundleDevelopmentRegion` |
| Ícono y pantalla de inicio | Logotipo de Finora; la pantalla de inicio tiene variante clara y oscura | `ios/App/App/Assets.xcassets` |

**Cambiar el Bundle ID.** Debe hacerse antes de registrarlo en Apple (FIO-02B). Hay que cambiarlo en `capacitor.config.ts` y en las dos líneas `PRODUCT_BUNDLE_IDENTIFIER` del `project.pbxproj`: `cap sync` no lo actualiza en un proyecto ya creado.

**Archivos que regenera `npx cap sync ios`** en cada compilación y que no se editan a mano: `ios/App/App/public/` (copia de `dist/`), `ios/App/App/capacitor.config.json` y `ios/App/CapApp-SPM/Package.swift`. El `Package.swift` versionado es el de la plantilla; la sincronización lo reescribe con los tres plugins (`@capacitor/app`, `@capacitor/keyboard` y `@capacitor/privacy-screen`) y crea el enlace `CapApp-SPM/symlinks/capacitor-ios`.

**En Windows**, `npx cap sync ios` falla con `EPERM ... symlink` porque Windows solo permite crear enlaces simbólicos con el modo de desarrollador activado (Configuración → Sistema → Para programadores). No hace falta activarlo: Codemagic sincroniza el proyecto en cada compilación. Tampoco se necesita Xcode en Windows.

## Compilar en la nube con Codemagic (FIO-02A)

`codemagic.yaml`, en la raíz del repositorio, define el workflow **Finora iOS - verificación sin firma** (`finora-ios-check`). Es manual: solo corre cuando alguien lo inicia. No usa firma, certificados, secretos ni la membresía de Apple. Ejecuta:

1. `npm ci`, `npm test` y `npm run build:movil` en `frontend/`.
2. `npx cap sync ios` y comprueba que se registraron los tres plugins.
3. `xcodebuild` para el simulador con `CODE_SIGNING_ALLOWED=NO`.
4. Guarda la app como artefacto `Finora-simulador.zip`.

La compilación usa la URL de relleno `https://api.finora.invalid/api`: la app compila, pero no se conecta a ninguna API. Para esta comprobación es suficiente.

### Primera ejecución

1. Crear una cuenta en [codemagic.io](https://codemagic.io) e iniciar sesión con GitHub. Según el plan, la cuota gratuita incluye 500 minutos al mes en Mac mini M2. Revise las condiciones vigentes.
2. **Add application** → GitHub → autorizar el acceso **solo** a este repositorio → elegir el repositorio. Cuando pregunte por la configuración, elegir `codemagic.yaml`.
3. **Start new build** → elegir la rama que contiene `codemagic.yaml` (`feature/fio-movil-capacitor` hasta que se integre en `main`) y el workflow **Finora iOS - verificación sin firma**.
4. El build termina en verde y deja el artefacto `Finora-simulador.zip`. En el paso *Sincronizar el proyecto iOS*, el registro muestra el `Package.swift` generado y lo que la sincronización cambió respecto al repositorio.
5. Si falla, descargue el registro completo del paso en rojo y compártalo para corregirlo.

Después del primer build correcto, fije en `codemagic.yaml` la versión de Xcode que se usó (el registro la muestra en *Versiones de las herramientas*) en lugar de `latest`.

**Qué demuestra.** Que el proyecto iOS, los plugins y el código web compilan con Xcode. La app de simulador no se puede instalar en un iPhone: para eso está FIO-02B.

## Cómo funciona la app instalada

### Conexión con la API

En la app, todas las llamadas (incluido el token CSRF) pasan por `src/shared/api/transporteNativo.ts`, que usa `CapacitorHttp` con el almacén de cookies nativo de iOS. La web sigue con `fetch`. El cliente (`httpClient.ts`) elige el transporte al arrancar y mantiene el mismo contrato, los mismos errores y el mismo manejo de CSRF.

- Solo acepta direcciones del origen de `VITE_API_URL`. Bloquea las redirecciones y corta tras 30 segundos.
- Las cookies `finanzas.auth` y `finanzas.csrf` las gestiona iOS. React no las ve, no las guarda y no las registra (`loggingBehavior: 'none'`).
- Al cerrar sesión se borran las cookies del dispositivo, aunque el servidor no responda.
- Si una operación se envía y la red falla, la app no puede saber si se guardó. Lo dice («Revise el historial antes de repetirla») y vuelve a consultar los datos.
- Las llamadas nativas no pasan por CORS, así que la API no necesita autorizar ningún origen nuevo para la app. Sí necesita HTTPS con un certificado válido (FIO-01).

**Pendiente de verificar en FIO-03.** El puente de `CapacitorHttp` entrega a JavaScript los encabezados de la respuesta, incluido `Set-Cookie`. El adaptador los descarta, pero un script inyectado podría leerlos. La app solo carga sus propios archivos, lo que reduce ese riesgo, pero el plan exige que la cookie de sesión no se pueda recuperar desde JavaScript. Si la prueba lo confirma, el plan prevé un puente iOS propio con `URLSession` que devuelva solo estado y cuerpo.

### Ciclo de vida y privacidad

- `@capacitor/privacy-screen` oculta el contenido en el selector de apps.
- Al pasar a segundo plano, la app tapa la pantalla. Al volver, comprueba la sesión antes de mostrar datos. Si la sesión expiró, va al login; si cambió el usuario, reinicia la app; si no hay red, ofrece reintentar.
- La barra de estado sigue el tema claro u oscuro, y el teclado decimal muestra la barra con el botón para cerrarlo.

### Interfaz en pantallas pequeñas

- **Navegación:** barra inferior con Resumen, Movimientos (o Transacciones para Admin), Cortes y **Más**, que abre el menú completo con la cuenta, cambiar de usuario y cerrar sesión. Por debajo de 1024 px sustituye al botón de menú.
- **Registrar:** en Mi resumen y Movimientos, un botón flotante sobre la barra inferior. Los formularios de movimientos y el detalle ocupan toda la pantalla en el teléfono.
- **Movimientos:** por debajo de 768 px, una lista táctil reemplaza la tabla. Al tocar un movimiento se abre el detalle, con **Editar** y **Anular** cuando la operación lo permite.
- **Bordes seguros:** las utilidades `pt-safe` y `pb-safe` y `env(safe-area-inset-*)` respetan la isla dinámica y la barra de inicio. En la web valen 0.
- **Tamaño táctil:** en pantallas pequeñas, las opciones del menú, la paginación y el botón para cerrar los formularios miden al menos 44 px.

## Siguiente paso: instalar en el iPhone (FIO-02B)

Antes de pagar la membresía conviene tener lista la API de pruebas por HTTPS (FIO-01), porque es lo primero que la app necesita al abrirse. Cuando haya membresía:

1. **Decidir el Bundle ID definitivo** (ver arriba) y registrarlo en Apple Developer. Crear la ficha de la app en App Store Connect desde el navegador.
2. **Declaración de cifrado.** Finora solo usa HTTPS, que suele estar exento. Si el equipo lo confirma, añadir `ITSAppUsesNonExemptEncryption = NO` al `Info.plist` para que App Store Connect no lo pregunte en cada subida.
3. **En Codemagic:** crear la integración de App Store Connect (clave de API), dejar que Codemagic gestione el certificado y el perfil, y crear el grupo de variables `finora_staging` con la `VITE_API_URL` real. No versionar claves `.p8`, archivos `.p12` ni contraseñas.
4. **Añadir un segundo workflow manual**, firmado, que reutilice los pasos de instalación, compilación y sincronización. Debe usar `groups: [finora_staging]` sin la URL de relleno, `ios_signing` con `distribution_type: app_store`, incrementar el número de compilación y publicar en App Store Connect (sección C del plan). El workflow sin firma sigue igual.
5. Añadir el build a un grupo de testers internos de TestFlight, instalarlo en el iPhone y ejecutar la prueba de FIO-03.

## Android (FIO-07)

Se hace desde Windows con Android Studio y no requiere ninguna cuenta para probar: `npm i @capacitor/android@9`, `npx cap add android`, `npx cap sync android` y una APK de depuración instalada por cable. El código nativo no es exclusivo de iOS, pero no se ha probado en Android: allí hay que repetir la prueba de cookies y seguridad de FIO-03. Publicar en Google Play requiere una cuenta de desarrollador de pago único.

## Comprobaciones pendientes en un iPhone real

- [ ] La app abre el login con la API de pruebas y Vite apagado.
- [ ] Iniciar sesión, elegir el usuario A, registrar RD$125.50 y verlo una sola vez en la web.
- [ ] Cambiar al usuario B sin ver datos de A. Cerrar sesión y no ver información privada.
- [ ] La sesión se conserva al volver del segundo plano y se renueva. Comprobar qué pasa tras cerrar la app por completo.
- [ ] La cookie de sesión no se puede obtener desde JavaScript (ver *Pendiente de verificar en FIO-03*).
- [ ] El selector de apps no muestra datos. La barra de estado se lee en tema claro y oscuro.
- [ ] El teclado decimal acepta el separador de la región del teléfono y se cierra con el botón de la barra.
- [ ] Sin red: los mensajes son claros y el botón Reintentar recupera la sesión.
