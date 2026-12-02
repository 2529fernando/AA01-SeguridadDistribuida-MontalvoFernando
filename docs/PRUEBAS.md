# Matriz de pruebas (pendientes de ejecución)
Importar colección y entorno. Usar correo real propio para los casos de email; usar un correo distinto para el administrador. Cambiar variables de prueba en Postman local, no versionarlas. Los scripts verifican códigos HTTP, pero no sustituyen las comprobaciones manuales de SQL y buzón.

| N.º | Pasos | Resultado esperado / evidencia a obtener |
|---|---|---|
| 1 | Registro válido con email único | 201, usuarioId guardado; comprobar AspNetUsers/AspNetUserRoles y Perfiles; bienvenida en buzón |
| 2 | Repetir registro; probar password inválida | 400; sin duplicado |
| 3 | Login válido, luego erróneo 5 veces con cuenta separada | 200 JWT y 401, bloqueo temporal; no bloquear la cuenta principal durante otras pruebas |
| 4 | GET me sin token y con token expirado (esperar 15 min) | 401 ambos |
| 5 | Iniciar sesión admin para obtener otroId; Cliente GET admin y GET perfil ajeno | 403 ambos |
| 6 | Login admin; cambiar rol de cliente a Administrador y volver a Cliente; deshabilitar y habilitar | 200, JWT anterior 401, login actualizado; último admin activo protegido con 409 |
| 7 | Abrir navegador Auth /, Google y completar | JWT local, rol Cliente; consultar perfil con JWT |
| 8 | Abrir callback /signin-google?code=invalid&state=invalid o /api/auth/google/complete sin cookie | 401; sin sesión ni usuario nuevo |
| 9 | Solicitar recuperación con correo real | 200 genérico, correo con enlace funcional, estado Enviado en NotificacionesDB |
| 10 | Abrir enlace y usar nueva contraseña; iniciar sesión con ella | 200, nuevo hash (no mostrarlo), login correcto |
| 11 | Reusar token del caso 10, alterar un token nuevo y esperar 15 min para vencimiento | 400 en las tres variantes |
| 12 | Detener Usuarios.Api; registrar email nuevo | 503; AuthDB Enabled=0 y ProfileReady=0; login rechazado. Reiniciar Usuarios y reparar perfil mediante admin si se desea |
| 13 | Detener Notificaciones.Api y recuperar contraseña | 200 genérico; log sin token; reiniciar y reintentar |
| 14 | Detener temporalmente ejecución de Usuarios.Api con breakpoint al inicio de Create por >5 s (no detener proceso); registrar email nuevo | 503; log Timeout; no cuenta habilitada. Continuar breakpoint; perfil podría llegar tarde, reparar es idempotente |
| 15 | POST notificaciones sin clave de servicio | 401; no envío |
| 16 | POST cambiar-password con JWT y contraseña actual incorrecta | 400; login con contraseña anterior sigue válido |

Para evidencias reales agrega capturas a `docs/evidencias/` después de ejecutar: códigos HTTP, registros SQL sin hash/secretos, captura de buzón sin enlace visible, Google sin token visible y logs de timeout sin información sensible. No se han realizado pruebas reales en este entorno. El caso 14 utiliza un breakpoint para latencia, no un endpoint inseguro de simulación.
