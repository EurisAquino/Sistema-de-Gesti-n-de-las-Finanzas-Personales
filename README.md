# Finora

Sistema de gestión de las finanzas personales.

Aplicación web para registrar ingresos y egresos, controlar el límite mensual de gastos por usuario y ejecutar el corte contable mensual.

| Capa | Tecnología |
|---|---|
| Backend | .NET 10 · ASP.NET Core Minimal APIs (REST) · FluentValidation · ASP.NET Core Identity (cookies) |
| Persistencia | EF Core 10 · MySQL 8.4 (`MySql.EntityFrameworkCore`) |
| Frontend | React 19 · TypeScript · Vite · Tailwind CSS 4 · TanStack Query · React Hook Form + Zod · Recharts |
| Móvil | Capacitor 9 (iOS; Android más adelante), sobre el mismo frontend · ver [docs/movil.md](docs/movil.md) |
| Tests | xUnit v3 (unitarios + integración con `WebApplicationFactory` y MySQL real) · Vitest |

## Arquitectura

**Monolito modular** con **Clean Architecture ligera** dentro de cada módulo y organización por **vertical slices**.

```
src/
├── Finanzas.Api/                      Host: composición de módulos, OpenAPI, errores, migraciones
├── BuildingBlocks/Finanzas.SharedKernel/  Result/Error, PeriodoCorte, filtros de validación, utilidades EF
└── Modules/
    ├── Finanzas.Modules.Identidad/    Autenticación, roles, perfil propio, cuentas de acceso y auditoría
    ├── Finanzas.Modules.Catalogos/    Tipos de egreso/ingreso, renglones, tipos de pago, egresos, ingresos
    ├── Finanzas.Modules.Usuarios/     Usuarios (límite de egresos, día de corte)
    ├── Finanzas.Modules.Transacciones/ Registro, edición, anulación, consulta por criterios, resumen, límite
    └── Finanzas.Modules.Cortes/       Proceso de corte mensual, simulación, lote, reporte
tests/
├── Finanzas.UnitTests/                Dominio, validadores, reglas y límites entre módulos
└── Finanzas.IntegrationTests/         API completa contra una base MySQL temporal
frontend/src/
├── app/        Router, layout
├── shared/     Cliente HTTP, UI reutilizable, formato, gráficos
└── features/   auth · profile · admin/users · catalogos · egresos · ingresos · usuarios · transacciones · cortes · dashboard
```

Cada módulo contiene:

- `Domain/`: entidades con invariantes (constructores privados, métodos de fábrica).
- `Features/`: un archivo por caso de uso con request, validador, handler y endpoint.
- `Infrastructure/`: `DbContext`, configuraciones EF, migraciones propias e implementación de su API pública.
- `Contracts/`: la **única** superficie pública (interfaces y DTOs) que pueden usar otros módulos. Todo lo demás es `internal`.

Reglas de dependencia (verificadas por `DependenciasEntreModulosTests`):

```
Catalogos     ← Transacciones ← Cortes
Usuarios      ←───────┴──────────┘
   ↑
Identidad  (Catalogos, Usuarios y Cortes usan solo su contrato ICuentasApi: propietarios, vínculo, sesión y "procesado por")
```

Catalogos también usa el contrato `IUsuariosApi` para conocer el usuario financiero de la sesión, dueño de los catálogos personales.

Transacciones necesita saber si un período está cerrado, pero no puede depender de Cortes. Por eso define el puerto `ICierrePeriodoConsulta` y Cortes lo implementa (inversión de dependencias).

Identidad no depende de ningún módulo; expone `ICurrentUser`, `Roles` y `Policies` a través de `SharedKernel/Security`.

Todos los módulos comparten la base de datos, con tablas prefijadas (`idn_`, `cat_`, `usr_`, `trx_`, `cor_`; Identity conserva sus tablas `AspNet*`), sin claves foráneas entre módulos y con una tabla de historial de migraciones por módulo.

## Puesta en marcha

### Requisitos

- .NET SDK 10 · Node.js 20+ · MySQL 8.x
- Herramienta EF: `dotnet tool install --global dotnet-ef --version 10.0.12`

### 1. Base de datos

```powershell
# Inicia un MySQL local sin permisos de administrador (datos en %LOCALAPPDATA%\FinanzasMySQL)
.\scripts\mysql\iniciar-mysql.ps1

# Crea el usuario de la aplicación (solo la primera vez)
Get-Content .\scripts\mysql\crear-usuario-app.sql -Raw | & "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe" -u root

# Opcional (como Administrador): registrar MySQL como servicio de Windows
.\scripts\mysql\instalar-servicio.ps1
```

La cadena de conexión de desarrollo está en `src/Finanzas.Api/appsettings.Development.json`. Esas credenciales son solo para desarrollo local. En otros entornos use la variable `ConnectionStrings__Finanzas`.

### 2. Administrador inicial

Al arrancar, la API crea los roles `Admin` y `User` y, si no existe ningún administrador, crea uno con las credenciales configuradas. Nunca se guardan en el repositorio: en desarrollo use User Secrets y en otros entornos variables de entorno o un gestor de secretos.

```powershell
dotnet user-secrets --project src/Finanzas.Api set ADMIN_EMAIL "admin@su-dominio.com"
dotnet user-secrets --project src/Finanzas.Api set ADMIN_USERNAME "admin"
dotnet user-secrets --project src/Finanzas.Api set ADMIN_PASSWORD "<contraseña robusta>"
# Opcionales: ADMIN_FIRSTNAME, ADMIN_LASTNAME
```

El proceso es idempotente: si ya hay un administrador no modifica nada, así que las variables pueden retirarse después del primer arranque. La contraseña debe tener al menos 8 caracteres con mayúscula, minúscula, número y símbolo.

### 3. API

```powershell
dotnet run --project src/Finanzas.Api
```

- API: http://localhost:5080
- Documentación interactiva (Scalar): http://localhost:5080/scalar
- En desarrollo, las migraciones se aplican al iniciar (`Database:MigrateOnStartup`) y cargan datos de ejemplo en los catálogos.

### 4. Frontend

```powershell
cd frontend
npm install
npm run dev        # http://localhost:5173 (redirige /api a la API)
```

### 5. App móvil (opcional)

La app de iOS empaqueta este mismo frontend con Capacitor y no cambia la web. La compilación, el proyecto `frontend/ios/` y el workflow de Codemagic (`codemagic.yaml`) están explicados en [docs/movil.md](docs/movil.md).

### Tests

```powershell
dotnet test --solution Finanzas.slnx   # unitarios + integración (requiere MySQL en ejecución)
cd frontend; npm test                   # Vitest
```

Los tests de integración crean una base `finanzas_test_<guid>` y la eliminan al terminar; generan credenciales de administrador aleatorias en cada ejecución. Si MySQL no está disponible, se omiten. El servidor se configura en `tests/Finanzas.IntegrationTests/testsettings.json` o con `FINANZAS_TESTS_ConnectionStrings__MySqlServer`.

### Migraciones

```powershell
dotnet ef migrations add <Nombre> -c TransaccionesDbContext -p src/Modules/Finanzas.Modules.Transacciones -s src/Finanzas.Api -o Infrastructure/Migrations
```

## Endpoints principales

| Recurso | Operaciones | Acceso |
|---|---|---|
| `/api/auth` | `GET /csrf` (token anti-CSRF) · `POST /login` · `POST /logout` · `GET /me` (sesión) | Público, salvo `/me` |
| `/api/me/profile` | `GET` perfil propio (el id sale de la sesión, nunca del cliente) | Autenticado |
| `/api/me/usuarios-financieros` | `GET` usuarios vinculados a la cuenta, usuario activo de la sesión y si falta elegir uno | Autenticado |
| `/api/me/usuario-financiero` | `GET` usuario financiero con el que opera la sesión · `POST` (`usuarioId`) elegirlo entre los vinculados a la cuenta | Autenticado |
| `/api/me/transacciones` | `GET` (mismos filtros, paginada y con totales) · `GET /{id}` · `POST` (registrar, sin `usuarioId`) · `PUT /{id}` (editar, sin `usuarioId`) · `PATCH /{id}/anular` · `GET /resumen` · `GET /limite-egresos`, solo datos propios | Autenticado |
| `/api/me/cortes` | `GET` (reporte: desde, hasta) · `GET /{id}` · `GET /proximo` · `GET /simulacion` · `POST` (procesar, sin `usuarioId`) · `DELETE /{id}` (revertir el último), solo cortes propios | Autenticado |
| `/api/catalogos/{tipos-egreso \| tipos-ingreso \| renglones-egreso \| tipos-pago \| egresos \| ingresos}` | `GET` (buscar, activo, `alcance`=Globales\|Personales, `propietarioCuentaId` y `propietarioUsuarioId` solo Admin) · `GET /{id}` · `POST` · `PUT /{id}` · `PATCH /{id}/estado` | Autenticado, según la propiedad del registro |
| `/api/admin/users` | `GET` (search, isActive, role) · `GET /{id}` · `POST` · `PUT /{id}` (perfil) · `PATCH /{id}/credentials` · `POST /{id}/reset-password` · `PATCH /{id}/role` · `PATCH /{id}/activate` · `PATCH /{id}/deactivate` · `DELETE /{id}` | Admin |

Los recursos financieros siguientes (gestión de todos los usuarios) requieren el rol **Admin**:

| Recurso | Operaciones |
|---|---|
| `/api/usuarios` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `PATCH /{id}/estado` · `PATCH /{id}/cuenta` (vincular o desvincular la cuenta de acceso titular; una cuenta puede tener varios usuarios) |
| `/api/transacciones` | `GET` (consulta por criterios, paginada y con totales) · `GET /{id}` · `POST` · `PUT /{id}` (editar) · `PATCH /{id}/anular` |
| `/api/transacciones/resumen` | Totales, evolución mensual, egresos por renglón e ingresos por tipo |
| `/api/transacciones/limite-egresos` | Consumo del límite en el período de una fecha |
| `/api/cortes` | `GET` (reporte entre fechas / usuario) · `GET /{id}` · `POST` (procesar) · `DELETE /{id}` (revertir el último) |
| `/api/cortes/simulacion`, `/api/cortes/proximo`, `/api/cortes/lote` | Simular sin guardar · siguiente período sugerido · proceso para todos los usuarios activos |

Los errores siguen RFC 7807 (`ProblemDetails`) con un `code` estable: `400` validación, `401` sin sesión o credenciales inválidas, `403` sin permiso, `404` no encontrado, `409` conflicto, `422` regla de negocio y `429` demasiados intentos de login.

## Autenticación y autorización

- **Identity + cookie**: el login usa `SignInManager` (hash, lockout y security stamp de ASP.NET Core Identity). La sesión es una cookie `HttpOnly`, `SameSite=Strict` y `Secure` fuera de desarrollo. El frontend nunca guarda tokens: envía la cookie con `credentials: 'include'`.
- **Roles y políticas**: `Admin` y `User`, con las políticas `AdminOnly` y `CanManageUsers` centralizadas en `SharedKernel/Security`. Por defecto todo endpoint exige sesión (fallback policy) y los públicos se marcan explícitamente. `ProtectedRoute` y `AdminRoute` en React solo mejoran la experiencia: la API responde `401`/`403` aunque se fuerce la URL.
- **User** inicia y cierra sesión, consulta su sesión, su perfil y **su resumen**, **registra, edita y anula sus transacciones**, **procesa, revierte y consulta sus cortes** y **gestiona sus catálogos personales**. **Admin** además gestiona las cuentas, los usuarios financieros, todos los catálogos y los cortes de cualquier usuario (individual o por lote), con reportes generales o por usuario.
- **Catálogos globales y personales**: cada registro guarda `PropietarioCuentaId` (null = global), `PropietarioUsuarioId` (usuario financiero dueño) y `CreadoPorCuentaId`.
  - Los globales (sembrados o creados por un administrador) los ven todos y solo los modifica un administrador; un usuario recibe `403 catalogos.solo_lectura`.
  - Los personales pertenecen al **usuario financiero** con el que se creó la sesión, no a la cuenta: solo los ve ese usuario, y para los demás (aunque compartan la cuenta) responden `404`. El administrador los ve y edita todos, filtra por usuario o cuenta propietaria y ve quién creó cada uno.
  - La descripción es única dentro de lo que ve cada usuario (sus catálogos más los globales).
  - Un egreso o ingreso solo referencia catálogos visibles para su usuario propietario, y una transacción solo usa conceptos y tipos de pago globales o del mismo usuario financiero.
- **Cortes individuales**: procesar o revertir el corte de un usuario solo cierra o reabre su propio período. Cada corte registra quién lo procesó (`ProcesadoPor`), visible en el reporte del administrador. Las operaciones propias delegan en los mismos casos de uso administrativos, así que aplican las mismas reglas: período cerrado, conceptos y tipos de pago activos, tarjeta enmascarada y aviso de límite.
- **Vínculo cuenta ↔ usuarios financieros**: un administrador asigna la cuenta titular de cada usuario financiero (`usr_usuarios.CuentaId`). Una cuenta puede ser titular de **varios** usuarios financieros (relación 1:N). La acción se audita como `USER_FINANCE_LINK_CHANGED`.
- **Usuario de la sesión**: si la cuenta tiene un único usuario vinculado, la sesión opera con él. Si tiene varios, tras iniciar sesión el frontend muestra la pantalla de selección y la elección (`POST /api/me/usuario-financiero`) se guarda como claim en la cookie de sesión; se conserva al revalidar el security stamp y se pierde al cerrar sesión. La API vuelve a comprobar en cada solicitud que ese usuario siga vinculado a la cuenta; mientras no haya uno elegido, los datos propios responden `409` con el código `usuarios.seleccion_requerida`. El usuario puede cambiar de usuario sin cerrar sesión desde la cabecera.
- **Datos propios**: los endpoints `/api/me/...` resuelven el usuario financiero desde la sesión: ignoran cualquier `usuarioId` en la consulta y lo rechazan (`400`) en el cuerpo del registro. Consultar, editar o anular una transacción o un corte de otro usuario (aunque comparta la cuenta) responde `404`, igual que uno inexistente. Sin vínculo, responden `404` con el código `usuarios.cuenta_sin_vincular`.
- **Identidad separada del perfil**: `AspNetUsers` (credenciales, lockout, `IsActive`) y `idn_user_profiles` (nombre, teléfono, fechas) en relación 1:1.
- **CSRF**: toda solicitud que modifica estado debe traer la cabecera `X-XSRF-TOKEN` obtenida de `GET /api/auth/csrf`. El token se renueva al iniciar o cerrar sesión.
- **Protección de credenciales**: respuesta genérica en login fallido (no revela si la cuenta existe, está bloqueada o desactivada), bloqueo tras 5 intentos, rate limiting por IP en `/login` y DTO específicos por operación que rechazan campos desconocidos (overposting).
- **Revocación de sesiones**: desactivar, cambiar el rol, las credenciales o la contraseña renueva el security stamp. Las cookies anteriores dejan de ser válidas en la siguiente revalidación (`Auth:SecurityStampValidationInterval`, 1 minuto por defecto).
- **Último administrador**: no se puede quitar el rol, desactivar ni eliminar al último administrador activo, y un administrador no puede desactivarse ni eliminarse a sí mismo. Estas operaciones corren en transacciones serializables.
- **Auditoría** (`idn_audit_logs`, UTC): `USER_CREATED`, `USER_UPDATED`, `USER_CREDENTIALS_UPDATED`, `USER_ROLE_CHANGED`, `USER_PASSWORD_RESET`, `USER_ACTIVATED`, `USER_DEACTIVATED` y `USER_DELETED`, con actor, cuenta afectada y valores anteriores y nuevos. La entidad rechaza claves con contraseñas, hashes, tokens, cookies o secretos.
- **Restablecer contraseña**: el administrador define una contraseña temporal (o la genera en el navegador). La API la aplica con `GeneratePasswordResetTokenAsync` y `ResetPasswordAsync`, desbloquea la cuenta y cierra sus sesiones. La contraseña no se devuelve, no se registra ni se audita.
- **Despliegue en dominios distintos**: configure `Cors:Origins` con el origen exacto del frontend, `Auth:CookieSameSite=None` y `Auth:CookieSecurePolicy=Always` (requiere HTTPS).

## Reglas de negocio y decisiones de diseño

- **Estado**: los registros no se eliminan, se activan o desactivan. Los selects solo ofrecen elementos activos, pero conservan el valor inactivo que ya tenía un registro al editarlo.
- **Documento del usuario**: una persona física usa cédula (11 dígitos) y una jurídica usa RNC (9 dígitos). Se aceptan guiones y se guarda solo con dígitos.
- **Fecha de corte del usuario**: es el día del mes (1-31) en que cierra su período. Si el mes es más corto, se usa su último día. El período de un mes va desde el día siguiente al corte anterior hasta el corte de ese mes (`PeriodoCorte`).
- **Límite de egresos**: se evalúa sobre el período de corte que contiene la fecha de la transacción. Al registrar un egreso, la API devuelve el estado del límite: `Normal`, `Alerta` (≥ 80 %) o `Excedido`. El formulario también anticipa la advertencia antes de guardar. Un límite de `0` significa sin límite.
- **Transacciones**: no se eliminan, se **anulan** para conservar la trazabilidad. Las anuladas no cuentan en totales, límites ni cortes. No se permiten fechas futuras.
- **Edición de transacciones** (`PUT`): solo las **activas**, con las mismas validaciones del registro. Se puede cambiar tipo, concepto, tipo de pago, fecha, monto, tarjeta y comentario; el usuario, el número y la fecha de registro no cambian, y se guarda la fecha de la última modificación (`FechaModificacion`). Tanto la fecha original como la nueva deben estar en un período abierto. Se conserva un concepto o tipo de pago que se desactivó después del registro, pero uno nuevo debe estar activo. Para la tarjeta se envía el número completo (se enmascara), el enmascarado actual (se conserva) o nada (se quita). Totales, balance, resumen, límite y consultas por período se calculan sobre las transacciones, así que reflejan el cambio de inmediato.
- **No. de tarjeta**: se valida (longitud y dígito de Luhn), pero solo se guarda **enmascarado** (`**** **** **** 1234`), siguiendo PCI DSS.
- **Corte mensual**:
  - El período debe haber llegado a su fecha de corte.
  - Los cortes se procesan en orden y sin duplicados.
  - El balance inicial es el balance del corte anterior o, en el primer corte, el neto de todo el historial previo.
  - Balance al corte = balance inicial + ingresos − egresos.
  - Tras el corte, no se pueden registrar, editar ni anular transacciones con fecha igual o anterior. Para corregir, se revierte el último corte.
- **Gráficos**: ingresos y egresos usan verde azulado y naranja (validados para daltonismo) en lugar de verde y rojo. Los tooltips y leyendas usan texto, y el tipo de transacción siempre lleva ícono y etiqueta.

## Nota sobre Windows Smart App Control

Si Smart App Control está activo, Windows bloquea las DLL sin firmar que genera `dotnet build` y la API o los tests fallan con *"An Application Control policy has blocked this file"*. En ese caso, desactívelo en **Seguridad de Windows → Control de aplicaciones y navegadores → Smart App Control**.
