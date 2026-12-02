# Flujos distribuidos y contratos

| Flujo | API iniciadora → receptora | Método y endpoint | DTO JSON (campos) | Resultado y errores |
|---|---|---|---|---|
| Registro | Cliente → Auth | POST /api/auth/registro | nombre,email,password,confirmPassword | 201 usuarioId,rol,notificacionEnviada; 400 inválido/duplicado; 503 pendiente |
| Crear perfil | Auth → Usuarios | POST /api/internal/perfiles | usuarioId,nombre,email | 201 nuevo; 200 idempotente; 409 inconsistencia; 401 clave inválida |
| Bienvenida | Auth → Notificaciones | POST /api/internal/correos | email,asunto,mensaje | 200 enviado; 503 fallido; 401 sin clave |
| Login | Cliente → Auth | POST /api/auth/login | email,password | 200 token,expiresUtc,usuarioId,roles; 401 genérico |
| Google | Navegador → Auth → Google → Auth | GET /api/auth/google, /signin-google, /api/auth/google/complete | Código OIDC y cookie temporal; no DTO público | 200 JWT propio; 401 inválido; 409 correo existente; 503 perfil/configuración |
| Recuperar | Cliente → Auth → Notificaciones | POST /api/auth/recuperar; POST /api/internal/correos | email; email,asunto,mensaje | 200 genérico; SMTP fallido registrado sin enlace |
| Restablecer | Cliente → Auth | POST /api/auth/restablecer | email,token,password,confirmPassword | 200 actualizado; 400 inválido/vencido/reutilizado |
| Cambiar contraseña | Cliente → Auth | POST /api/auth/cambiar-password | currentPassword,password,confirmPassword | 200; 400 inválido; 401 sesión inválida |
| Perfil propio | Cliente → Usuarios | GET /api/perfiles/me | JWT Bearer | 200 perfil; 401; 404 |
| Editar propio | Cliente → Usuarios | PUT /api/perfiles/me | nombre,telefono,ciudad | 200 perfil; 400; 401 |
| Consultar por ID | Usuario → Usuarios | GET /api/perfiles/{id} | JWT Bearer | 200 propio/admin; 403 ajeno; 404 |
| Listar perfiles | Admin → Usuarios | GET /api/perfiles | JWT Bearer | 200 lista; 403 cliente; 401 |
| Listar cuentas | Admin → Auth | GET /api/admin/usuarios | JWT Bearer | 200 lista; 403 cliente; 401 |
| Rol | Admin → Auth | PUT /api/admin/usuarios/{id}/rol | role: Cliente o Administrador | 200; 400 inválido; 409 último admin/perfil pendiente; 404 |
| Estado | Admin → Auth | PUT /api/admin/usuarios/{id}/estado | enabled: true/false | 200; 409 último admin o perfil pendiente; 404 |
| Reparar | Admin → Auth → Usuarios | POST /api/admin/usuarios/{id}/reparar-perfil | nombre | 200 pendiente de habilitar; 503 dependencia; 409 ya listo |
| Validación sesión | Usuarios → Auth | POST /api/internal/session | usuarioId,stamp | 200 vigente; 401 revocado; fallo de red deniega acceso |

Los endpoints internos exigen X-Service-Key. Los demás protegidos usan Authorization: Bearer JWT. Todos los JSON se transmiten por HTTPS. No se transportan contraseñas a Usuarios ni Notificaciones. Auth es propietario de identidad y roles, Usuarios de perfil, Notificaciones de registro de envío. El registro no activa la identidad hasta que se confirma el perfil. El timeout de HTTP es de cinco segundos y se captura por separado de errores de transporte. El SMTP tiene su propio límite de cuatro segundos y registra el resultado; un timeout de red no prueba que el destinatario no haya recibido un mensaje.
