# Seguridad distribuida · AA01
**Fernando Montalvo | Desarrollo de Software | Cuarto nivel, paralelo A | Bimestre 1**

Repositorio: `DIST-4A-B1-AA01-SeguridadDistribuida-MontalvoFernando`

## Estado de entrega
Código fuente y migraciones preparados para .NET 8 / Visual Studio 2022 (17.8 o posterior). No se ha compilado ni ejecutado en el entorno de generación, que no dispone de .NET ni SQL Server. Las pruebas de Google y SMTP necesitan credenciales del estudiante y un buzón real; las 16 pruebas son casos preparados, no evidencias ejecutadas. No se ha publicado en GitHub.

## Arquitectura
```mermaid
flowchart LR
  B[Navegador / Postman] --> A[Auth.Api :7101]
  B --> U[Usuarios.Api :7102]
  A -->|HTTP JSON / clave interna| U
  A -->|HTTP JSON / clave interna| N[Notificaciones.Api :7103]
  U -->|Validación de sesión HTTP| A
  A --> AD[(AuthDB)]
  U --> UD[(UsuariosDB)]
  N --> ND[(NotificacionesDB)]
  A <-->|OIDC + PKCE| G[Google]
  N -->|SMTP STARTTLS| M[Buzón real]
```
Cada API posee su DbContext, tablas y conexión. No existen claves foráneas entre bases ni se recrean Catálogo, Inventario o Pedidos. La clave de servicio se utiliza exclusivamente para HTTP interno; el JWT local permite acceso a recursos protegidos. El rol y la habilitación se validan con un sello de seguridad; los JWT emitidos antes de una modificación quedan invalidados. Para una topología de producción convendría una clave por par de servicios y firma asimétrica; en el laboratorio se comparte una clave JWT y una credencial interna entre servicios confiables.

## 1. Requisitos
- Visual Studio 2022 con ASP.NET y desarrollo web; SDK .NET 8; SQL Server LocalDB o SQL Server Express; Postman.
- Conexión de internet para NuGet, Google y SMTP. No se usa Docker, RabbitMQ, Gateway ni Azure.
- Desde PowerShell en la raíz: `dotnet --info`, `dotnet dev-certs https --trust`, `dotnet restore`, `dotnet build`.
- SQL Server LocalDB: `sqllocaldb start MSSQLLocalDB`. La configuración de ejemplo usa autenticación integrada. Para SQL Express, reemplazar ConnectionStrings:Default en User Secrets de cada proyecto por `Server=.\SQLEXPRESS;Database=AuthDB;Trusted_Connection=True;TrustServerCertificate=True` (adaptar el nombre de base en cada API). La opción TrustServerCertificate es exclusiva del laboratorio local.
- El primer inicio aplica las migraciones incluidas; requiere permisos de creación de bases. Los scripts de `sql/` son referencias del esquema, no se ejecutan además de las migraciones. No apuntar a bases existentes con tablas creadas sin historial EF. Para cambios futuros generar una instantánea/migración EF revisada; estas migraciones iniciales se escribieron manualmente con SQL.

## 2. Secretos locales
Ejecuta `powershell -ExecutionPolicy Bypass -File .\scripts\Configurar-Secrets.ps1` en la raíz. El script genera claves aleatorias y guarda valores en User Secrets, fuera del repositorio. Solicita correo/contraseña de administrador, Google y SMTP. No copies los secretos en archivos versionados. El administrador inicial debe tener correo distinto de cualquier cliente. Si no se configura Google/SMTP, las funciones respectivas no podrán demostrarse.

## 3. Google OAuth real
1. En Google Cloud Console crea un proyecto de prueba y configura Google Auth Platform (pantalla de consentimiento, audiencia y usuarios de prueba si está en modo Testing).
2. Crea OAuth client ID de tipo aplicación web. Agrega exactamente `https://localhost:7101/signin-google` como URI de redirección autorizada. No confundir con Gmail API.
3. Guarda Client ID y Client Secret en Auth.Api mediante el script o `dotnet user-secrets set "Google:ClientId" "<valor>" --project Auth.Api` y lo mismo para `Google:ClientSecret`.
4. Abre `https://localhost:7101/`, pulsa Ingresar con Google, autentícate con cuenta de prueba. El middleware verifica código, state, nonce, firma, emisor, audiencia y vigencia; el controlador verifica email_verified y sub. El resultado es un JWT local. Copia solo temporalmente el JWT en Postman. No publiques capturas con tokens.
5. Una cuenta local con el mismo correo se rechaza para evitar apropiación por coincidencia de correo. El rol inicial externo siempre es Cliente.

## 4. SMTP real
Para Gmail, habilita la verificación en dos pasos y genera una contraseña de aplicación (si la cuenta y su política lo permiten). Usa `smtp.gmail.com`, puerto 587, STARTTLS, correo real como usuario y remitente. Introduce contraseña de aplicación mediante el script; no uses la contraseña habitual. Alternativamente cambia Smtp:Host y Smtp:Port para un proveedor SMTP compatible con STARTTLS. El envío es real; se guarda destinatario, estado y fecha, nunca cuerpo, enlace ni token. El enlace local funciona en la máquina donde está Auth.Api (no desde otro dispositivo sin acceso a localhost).

## 5. Ejecución
Abre `SeguridadDistribuida.sln` en Visual Studio. Inicia primero Usuarios.Api y Notificaciones.Api, después Auth.Api (el administrador inicial requiere crear su perfil). Puedes ejecutar tres terminales:
```
dotnet run --project Usuarios.Api
dotnet run --project Notificaciones.Api
dotnet run --project Auth.Api
```
O inicia proyectos individualmente en Visual Studio. Puertos HTTPS 7101/7102/7103. Swagger en `/swagger`; estado en `/health`. En Visual Studio se pueden configurar varios proyectos de inicio, pero si falla el seeding del administrador reinicia Auth.Api cuando Usuarios.Api esté listo. El script no modifica credenciales del administrador ya creado. Si falta el perfil de una cuenta, quedará deshabilitada; un administrador puede reparar perfil y después habilitarla.

## 6. Pruebas y sustentación
Importa `postman/AA01.postman_collection.json` y `postman/Local.postman_environment.json`. Completa las variables localmente (no exportar valores de secretos). Ejecuta manualmente en orden conforme `docs/PRUEBAS.md`. Para Google usa navegador; para recuperación abre el mensaje real, copia temporalmente el fragmento `token` decodificado por URLSearchParams o abre el enlace y usa la página. Las pruebas destructivas de fallos deben hacerse en bases de laboratorio. No exportes tokens o contraseñas. Los valores ficticios de ejemplo no reciben correo.

## 7. Entrega GitHub
Crea un repositorio NUEVO en tu cuenta, con el nombre exacto de arriba, sin inicializar README si ya tienes archivos locales. Desde la raíz:
```
git init
git add .
git commit -m "AA01: seguridad distribuida"
git branch -M main
git remote add origin https://github.com/TU_USUARIO/DIST-4A-B1-AA01-SeguridadDistribuida-MontalvoFernando.git
git push -u origin main
```
Comprueba permisos y que no se incluyan secretos. Entrega URL del repositorio y PDF mediante el formulario del docente. No se incluye evidencia fabricada; agrega capturas reales con datos sensibles ocultos.

## 8. Consideraciones de seguridad
- Identity PBKDF2, política de 10 caracteres, bloqueo tras 5 intentos (10 minutos), JWT HS256 de 15 minutos y validación sin tolerancia temporal; revocación por sello.
- Tokens de recuperación Identity protegidos por Data Protection, caducan en 15 minutos e invalidan tokens previos después del cambio de contraseña. Mantén las claves Data Protection locales protegidas; no copies al repositorio.
- Alta pendiente si perfil falla; aviso de bienvenida no condiciona la activación una vez creado perfil. Fallo SMTP: respuesta genérica y posibilidad de reintentar; no se devuelven enlaces.
- HTTP 503 por dependencia no disponible al crear perfil; 401 sin autenticación o sesión revocada; 403 por falta de permisos; 409 por conflictos administrativos. Timeout capturado como TaskCanceledException; no se inventan 502/504.
- Las operaciones administrativas de cambio de rol/estado usan transacción serializable para preservar al menos un administrador activo. En concurrencia puede producirse un conflicto o deadlock SQL; se devuelve error genérico y se debe reintentar.
- HTTPS local; en producción requeriría gestión robusta de secretos, protección de claves, limitación de solicitudes, auditoría, monitorización y despliegue seguro. 2FA opcional no implementado.

Consulta `docs/FLUJOS.md` para DTO y errores, `docs/PRUEBAS.md` para evidencias y `docs/arquitectura.svg` para diagrama.
