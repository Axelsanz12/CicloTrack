# Operacion en MonsterASP

Este documento registra configuraciones realizadas directamente en MonsterASP.
No agregar contrasenas, hashes, cadenas de conexion completas ni archivos descargados
del servidor.

## Sitio y base de datos

- Sitio: `site82326`
- Dominio: `seguimientoplanificacion.runasp.net`
- Base MSSQL: `db61775`
- Servidor MSSQL para acceso desde el sitio: `db61775.databaseasp.net`
- Ruta del sitio: `wwwroot`

## Archivos configurados directamente en el servidor

### `wwwroot/Web.config`

La entrada `connectionStrings/SeguimientoCiclos` debe usar la cadena generada por
MonsterASP para acceso local desde sitios. No usar `Data Source=.\SQLEXPRESS` en
produccion.

Mantener:

```xml
<customErrors mode="RemoteOnly" />
```

Usar `Off` solamente durante un diagnostico breve y volver inmediatamente a
`RemoteOnly`.

### `wwwroot/App_Data/seguridad.config`

Este archivo contiene secretos y esta excluido de Git y de la publicacion. Debe
conservar, segun corresponda, las claves:

- `Seguridad.Admin.Usuario`
- `Seguridad.Admin.PasswordHash`
- `Seguridad.Invitado.Usuario`
- `Seguridad.Invitado.PasswordHash`
- `Seguridad.Customer.Usuario`
- `Seguridad.Customer.PasswordHash`
- `Seguridad.Seguridad.Usuario`
- `Seguridad.Seguridad.PasswordHash`
- `Sincronizacion.Planificacion.ClaveSecreta`

Antes de editarlo, hacer una copia desde el administrador de archivos. Agregar o
reemplazar solamente las claves necesarias; no sustituir el archivo completo con
el ejemplo local.

## Publicacion WebDeploy

- Usuario WebDeploy: `site82326`
- La contrasena WebDeploy fue cambiada en el panel de MonsterASP.
- La contrasena anterior guardada por Visual Studio fue eliminada del perfil
  local; Visual Studio debe solicitar la nueva en la proxima publicacion.
- No guardar la contrasena en `.pubxml`, scripts ni documentacion.
- El perfil local `site82326-WebDeploy` incluye la regla
  `ConservarWebConfigProduccion`: Web Deploy omite `web.config` y conserva la
  conexion SQL configurada directamente en MonsterASP.
- Si se descarga o importa nuevamente el perfil de MonsterASP, volver a agregar
  esa regla antes de publicar, porque los perfiles se mantienen fuera de Git.

## Incidentes conocidos

### `ERROR_EXCEEDED_MAX_SITE_CONNECTIONS`

Es un limite de conexiones simultaneas del sitio o de WebDeploy, no un limite de
modificaciones. Esperar, cerrar intentos de publicacion y, si persiste, solicitar
a soporte que libere las conexiones de WebDeploy/WMSVC.

### `Server cannot append header after HTTP headers have been sent`

Se corrigio eliminando la escritura de encabezados desde
`Application_EndRequest`. Los encabezados de seguridad se configuran en
`system.webServer/httpProtocol/customHeaders` dentro de `Web.config`.

### Error 26 de SQL Server

Indica que se publico la cadena local o un servidor incorrecto. Revisar la cadena
`SeguimientoCiclos` en el `Web.config` remoto.

### `Login failed for user 'db61775'`

El servidor SQL es accesible, pero la clave SQL no coincide. Copiar nuevamente la
cadena generada por MonsterASP y evitar caracteres XML sin escapar.

## Lista de control antes de publicar

1. Confirmar que el proyecto compila en `Release`.
2. Confirmar que el perfil excluye `App_Data`.
3. En la vista previa, confirmar que `Web.config` no figure entre los archivos
   que se reemplazaran.
4. Realizar un solo intento de publicacion.
5. Probar inicio de sesion, Seguimiento, Turnos e Indicadores.
6. Revisar `Websites > Manage > Logs` si aparece un error 500.

## Copias y soporte

- No reiniciar repetidamente el sitio.
- Reiniciar la aplicacion no borra archivos ni la base, pero cierra sesiones y
  limpia bloqueos de inicio de sesion guardados en memoria.
- Para soporte, indicar siempre el sitio `site82326` y copiar el codigo de error
  sin incluir credenciales.
