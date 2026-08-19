# Operación en producción

## Backups

En MonsterASP: **Databases > db61775 > Backups > Create BAK file**. Crear uno semanal y otro antes de publicar cambios o ejecutar scripts SQL. Descargar una copia mensual fuera del hosting. La programación automática depende del plan contratado; en el plan gratuito puede no estar disponible.

## Publicación segura

- Publicar siempre con configuración **Release**.
- `Web.config` está configurado con `debug="false"`, `customErrors="RemoteOnly"` y sin credenciales versionadas.
- No subir `App_Data/seguridad.config`, `Web.config` de producción ni perfiles `.publishSettings` a Git.
- Antes de publicar, ejecutar el script SQL nuevo correspondiente en WebMSSQL.

## Migración futura a un hosting pago

Cuando aumenten usuarios o se maneje información crítica: crear backup BAK, contratar SQL Server administrado y hosting con SSL, restaurar la base, actualizar únicamente la cadena de conexión del perfil de publicación y probar Inicio, Importar, Seguimiento e Indicadores. Mantener MonsterASP como respaldo hasta validar la nueva instancia.
