using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Datos
{
    public class ApmDatos
    {
        private readonly AccesoDatos accesoDatos;

        public ApmDatos()
        {
            accesoDatos = new AccesoDatos();
        }

        public bool ExistePadron(int programaId)
        {
            const string consulta =
                "SELECT COUNT(1) FROM dbo.Apm WHERE ProgramaId = @ProgramaId;";

            object resultado = accesoDatos.EjecutarEscalar(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int) { Value = programaId });

            return Convert.ToInt32(resultado) > 0;
        }

        public DataTable ListarConfiguracionCiclo(int cicloId, string filtroApm)
        {
            const string consulta = @"
                SELECT CA.Id, CA.DiaPreparacion, CA.Fantasia, CA.ClienteCodigo,
                       CA.CodigoPostal, CA.Provincia, CA.Localidad,
                       CA.TiempoEntregaHoras, CA.FrecuenciaEntrega, CA.Analista,
                       ISNULL(CA.PrioridadManual, 0) AS PrioridadManual,
                       CA.DiaPlanificadoManual,
                       COUNT(P.Id) AS Pedidos
                FROM dbo.CicloApm CA
                LEFT JOIN dbo.Pedidos P ON P.CicloApmId = CA.Id
                WHERE CA.CicloId = @CicloId
                  AND (@FiltroApm = N''
                       OR CA.Fantasia LIKE N'%' + @FiltroApm + N'%'
                       OR CA.ClienteCodigo LIKE N'%' + @FiltroApm + N'%')
                GROUP BY CA.Id, CA.DiaPreparacion, CA.Fantasia, CA.ClienteCodigo,
                         CA.CodigoPostal, CA.Provincia, CA.Localidad,
                         CA.TiempoEntregaHoras, CA.FrecuenciaEntrega, CA.Analista,
                         CA.PrioridadManual, CA.DiaPlanificadoManual
                ORDER BY ISNULL(CA.PrioridadManual, 0) DESC,
                         CA.Fantasia, CA.ClienteCodigo;";

            return accesoDatos.EjecutarConsulta(consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId },
                new SqlParameter("@FiltroApm", SqlDbType.NVarChar, 200)
                { Value = (filtroApm ?? string.Empty).Trim() });
        }

        public DataTable ListarAnalistasCiclo(int cicloId)
        {
            const string consulta = @"
                SELECT DISTINCT LTRIM(RTRIM(Analista)) AS Analista
                FROM dbo.CicloApm
                WHERE CicloId = @CicloId
                  AND NULLIF(LTRIM(RTRIM(Analista)), N'') IS NOT NULL
                ORDER BY Analista;";

            return accesoDatos.EjecutarConsulta(consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
        }

        // La configuración operativa de un APM pertenece al padrón del programa,
        // no a una sola copia del ciclo. Por eso se replica a todos los ciclos
        // del mismo programa para que seguimiento y turnos muestren lo mismo.
        public void ActualizarConfiguracionCiclo(
            int cicloApmId,
            int cicloId,
            int slaHoras,
            string frecuencia,
            string analista,
            int prioridadManual,
            int? diaPlanificadoManual)
        {
            const string consulta = @"
                DECLARE @ProgramaNombre NVARCHAR(100), @ClienteCodigo NVARCHAR(30);
                SELECT @ProgramaNombre=P.Nombre, @ClienteCodigo=CA.ClienteCodigo
                FROM dbo.CicloApm CA
                INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId
                INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                WHERE CA.Id=@Id AND CA.CicloId=@CicloId;

                IF @ClienteCodigo IS NULL
                    THROW 50005, 'No se encontró el APM dentro del ciclo seleccionado.', 1;

                UPDATE A
                SET TiempoEntregaHoras=@SlaHoras,
                    FrecuenciaEntrega=@Frecuencia,
                    Analista=@Analista
                FROM dbo.Apm A
                INNER JOIN dbo.Programas P ON P.Id=A.ProgramaId
                WHERE P.Nombre=@ProgramaNombre AND A.ClienteCodigo=@ClienteCodigo;

                UPDATE CA
                SET TiempoEntregaHoras=@SlaHoras,
                    FrecuenciaEntrega=@Frecuencia,
                    Analista=@Analista,
                    PrioridadManual=@Prioridad,
                    DiaPlanificadoManual=@DiaManual
                FROM dbo.CicloApm CA
                INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId
                INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                WHERE P.Nombre=@ProgramaNombre AND CA.ClienteCodigo=@ClienteCodigo;";

            accesoDatos.EjecutarAccion(consulta,
                new SqlParameter("@Id", SqlDbType.Int) { Value = cicloApmId },
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId },
                new SqlParameter("@SlaHoras", SqlDbType.Int) { Value = slaHoras },
                new SqlParameter("@Frecuencia", SqlDbType.NVarChar, 250)
                {
                    Value = string.IsNullOrWhiteSpace(frecuencia) ? (object)DBNull.Value : frecuencia.Trim()
                },
                new SqlParameter("@Analista", SqlDbType.NVarChar, 150)
                {
                    Value = string.IsNullOrWhiteSpace(analista) ? (object)DBNull.Value : analista.Trim()
                },
                new SqlParameter("@Prioridad", SqlDbType.TinyInt) { Value = prioridadManual },
                new SqlParameter("@DiaManual", SqlDbType.Int)
                {
                    Value = diaPlanificadoManual.HasValue ? (object)diaPlanificadoManual.Value : DBNull.Value
                });
        }

        public void CrearApmEnCiclo(int programaId, int cicloId, Apm apm,
            int prioridadManual)
        {
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand validar = new SqlCommand(
                            "IF NOT EXISTS (SELECT 1 FROM dbo.Ciclos WHERE Id=@CicloId AND ProgramaId=@ProgramaId) " +
                            "THROW 50001, 'El ciclo no corresponde al programa seleccionado.', 1; " +
                            "IF EXISTS (SELECT 1 FROM dbo.CicloApm WHERE CicloId=@CicloId AND ClienteCodigo=@ClienteCodigo) " +
                            "THROW 50003, 'El código de cliente ya existe dentro de este ciclo.', 1;",
                            conexion, transaccion))
                        {
                            validar.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            validar.Parameters.Add("@ProgramaId", SqlDbType.Int).Value = programaId;
                            validar.Parameters.Add("@ClienteCodigo", SqlDbType.NVarChar, 30)
                                .Value = apm.ClienteCodigo.Trim();
                            validar.ExecuteNonQuery();
                        }

                        int apmId = Guardar(programaId, apm, conexion, transaccion);
                        using (SqlCommand existe = new SqlCommand(
                            "SELECT COUNT(1) FROM dbo.CicloApm WHERE CicloId=@CicloId AND ApmId=@ApmId;",
                            conexion, transaccion))
                        {
                            existe.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            existe.Parameters.Add("@ApmId", SqlDbType.Int).Value = apmId;
                            if (Convert.ToInt32(existe.ExecuteScalar()) == 0)
                                InsertarEnCiclo(cicloId, apmId, apm, conexion, transaccion);
                        }

                        // Si el código ya pertenecía al padrón general, el
                        // vínculo puede existir con datos anteriores. Se
                        // actualiza la foto del ciclo para que la receta use
                        // el APM cargado manualmente, sin pedir otro Excel.
                        using (SqlCommand actualizar = new SqlCommand(@"
                            UPDATE dbo.CicloApm
                            SET DiaPreparacion=@DiaPreparacion,
                                CodigoPostal=@CodigoPostal,
                                Provincia=@Provincia,
                                Localidad=@Localidad,
                                ClienteCodigo=@ClienteCodigo,
                                Fantasia=@Fantasia,
                                TiempoEntregaHoras=@TiempoEntregaHoras,
                                FrecuenciaEntrega=@FrecuenciaEntrega,
                                Analista=@Analista,
                                PrioridadManual=@Prioridad
                            WHERE CicloId=@CicloId AND ApmId=@ApmId;",
                            conexion, transaccion))
                        {
                            actualizar.Parameters.Add("@DiaPreparacion", SqlDbType.Int).Value = apm.DiaPreparacion;
                            AgregarTexto(actualizar, "@CodigoPostal", 10, apm.CodigoPostal);
                            AgregarTexto(actualizar, "@Provincia", 100, apm.Provincia);
                            AgregarTexto(actualizar, "@Localidad", 150, apm.Localidad);
                            AgregarTexto(actualizar, "@ClienteCodigo", 30, apm.ClienteCodigo);
                            AgregarTexto(actualizar, "@Fantasia", 200, apm.Fantasia);
                            actualizar.Parameters.Add("@TiempoEntregaHoras", SqlDbType.Int).Value = apm.TiempoEntregaHoras;
                            AgregarTexto(actualizar, "@FrecuenciaEntrega", 250, apm.FrecuenciaEntrega);
                            AgregarTexto(actualizar, "@Analista", 150, apm.Analista);
                            actualizar.Parameters.Add("@Prioridad", SqlDbType.TinyInt).Value = prioridadManual;
                            actualizar.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            actualizar.Parameters.Add("@ApmId", SqlDbType.Int).Value = apmId;
                            actualizar.ExecuteNonQuery();
                        }

                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        // Se desactiva el APM de la base y se quita de todos los ciclos que aún
        // no tienen pedidos. Los ciclos con pedidos lo conservan como historial.
        public void EliminarApmDelCiclo(int cicloApmId, int cicloId)
        {
            const string consulta = @"
                DECLARE @ProgramaNombre NVARCHAR(100), @ClienteCodigo NVARCHAR(30);
                SELECT @ProgramaNombre=P.Nombre, @ClienteCodigo=CA.ClienteCodigo
                FROM dbo.CicloApm CA
                INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId
                INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                WHERE CA.Id=@Id AND CA.CicloId=@CicloId;

                IF @ClienteCodigo IS NULL
                    THROW 50005, 'No se encontró el APM dentro del ciclo seleccionado.', 1;";
            const string finalizar = @"
                IF EXISTS (SELECT 1 FROM dbo.Pedidos WHERE CicloApmId=@Id)
                    THROW 50004, 'No se puede eliminar este APM porque tiene pedidos asociados.', 1;

                UPDATE A SET Activo=0
                FROM dbo.Apm A
                INNER JOIN dbo.Programas P ON P.Id=A.ProgramaId
                WHERE P.Nombre=@ProgramaNombre AND A.ClienteCodigo=@ClienteCodigo;

                DELETE CA
                FROM dbo.CicloApm CA
                INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId
                INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                WHERE P.Nombre=@ProgramaNombre AND CA.ClienteCodigo=@ClienteCodigo
                  AND NOT EXISTS (SELECT 1 FROM dbo.Pedidos PE WHERE PE.CicloApmId=CA.Id);";

            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand comando = new SqlCommand(consulta + finalizar, conexion, transaccion))
                        {
                            comando.Parameters.Add("@Id", SqlDbType.Int).Value = cicloApmId;
                            comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            comando.ExecuteNonQuery();
                        }
                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        private static int Guardar(
            int programaId,
            Apm apm,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta =
                "UPDATE dbo.Apm SET DiaPreparacion=@DiaPreparacion,ZonaPais=@ZonaPais," +
                "CodigoPostal=@CodigoPostal,ZonaAmba=@ZonaAmba,Provincia=@Provincia," +
                "Localidad=@Localidad,Fantasia=@Fantasia,SucursalDestino=@SucursalDestino," +
                "TiempoEntregaHoras=@TiempoEntregaHoras,FrecuenciaEntrega=@FrecuenciaEntrega," +
                "Analista=@Analista,Activo=1 WHERE ProgramaId=@ProgramaId AND ClienteCodigo=@ClienteCodigo; " +
                "IF @@ROWCOUNT = 0 INSERT INTO dbo.Apm " +
                "(ProgramaId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba,Provincia,Localidad," +
                "ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras,FrecuenciaEntrega,Analista,Activo) " +
                "VALUES (@ProgramaId,@DiaPreparacion,@ZonaPais,@CodigoPostal,@ZonaAmba,@Provincia," +
                "@Localidad,@ClienteCodigo,@Fantasia,@SucursalDestino,@TiempoEntregaHoras," +
                "@FrecuenciaEntrega,@Analista,1); " +
                "SELECT Id FROM dbo.Apm WHERE ProgramaId=@ProgramaId AND ClienteCodigo=@ClienteCodigo;";

            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                comando.Parameters.Add("@ProgramaId", SqlDbType.Int).Value = programaId;
                comando.Parameters.Add("@DiaPreparacion", SqlDbType.Int).Value = apm.DiaPreparacion;
                AgregarTexto(comando, "@ZonaPais", 50, apm.ZonaPais);
                AgregarTexto(comando, "@CodigoPostal", 10, apm.CodigoPostal);
                AgregarTexto(comando, "@ZonaAmba", 50, apm.ZonaAmba);
                AgregarTexto(comando, "@Provincia", 100, apm.Provincia);
                AgregarTexto(comando, "@Localidad", 150, apm.Localidad);
                AgregarTexto(comando, "@ClienteCodigo", 30, apm.ClienteCodigo);
                AgregarTexto(comando, "@Fantasia", 200, apm.Fantasia);
                AgregarTexto(comando, "@SucursalDestino", 100, apm.SucursalDestino);
                comando.Parameters.Add("@TiempoEntregaHoras", SqlDbType.Int).Value =
                    apm.TiempoEntregaHoras;
                AgregarTexto(comando, "@FrecuenciaEntrega", 250, apm.FrecuenciaEntrega);
                AgregarTexto(comando, "@Analista", 150, apm.Analista);
                return Convert.ToInt32(comando.ExecuteScalar());
            }
        }

        // La planificaciÃ³n se guarda como una foto del ciclo seleccionado;
        // no modifica los ciclos anteriores ni los otros ciclos activos.
        public void ReemplazarPadronDelCiclo(int programaId, int cicloId, IList<Apm> apms)
        {
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        const string validar = @"
                            IF NOT EXISTS (SELECT 1 FROM dbo.Ciclos WHERE Id=@CicloId AND ProgramaId=@ProgramaId)
                                THROW 50001, 'El ciclo seleccionado no corresponde al programa.', 1;
                            IF EXISTS (SELECT 1 FROM dbo.Pedidos WHERE CicloId=@CicloId)
                                THROW 50002, 'No se puede reemplazar la planificaciÃ³n de un ciclo que ya tiene recetas. Cree un ciclo nuevo para conservar el histÃ³rico.', 1;";
                        using (SqlCommand comando = new SqlCommand(validar, conexion, transaccion))
                        {
                            comando.Parameters.Add("@ProgramaId", SqlDbType.Int).Value = programaId;
                            comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            comando.ExecuteNonQuery();
                        }

                        using (SqlCommand borrar = new SqlCommand(
                            "DELETE FROM dbo.CicloApm WHERE CicloId=@CicloId;", conexion, transaccion))
                        {
                            borrar.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            borrar.ExecuteNonQuery();
                        }

                        foreach (Apm apm in apms)
                        {
                            int apmId = Guardar(programaId, apm, conexion, transaccion);
                            InsertarEnCiclo(cicloId, apmId, apm, conexion, transaccion);
                        }

                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        // Beta conserva un padrón base. La carga completa compara por código:
        // actualiza los datos recibidos o agrega APM nuevos, pero nunca elimina
        // los que no vengan en el archivo.
        public void SincronizarBaseBetaYciclo(int programaId, int cicloId, IList<Apm> apms)
        {
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand validar = new SqlCommand(@"
                            IF NOT EXISTS
                            (
                                SELECT 1 FROM dbo.Ciclos C
                                INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                                WHERE C.Id=@CicloId AND C.ProgramaId=@ProgramaId
                                  AND P.Nombre=N'Beta'
                            )
                                THROW 50006, 'La base fija solo se puede actualizar para un ciclo Beta.', 1;",
                            conexion, transaccion))
                        {
                            validar.Parameters.Add("@ProgramaId", SqlDbType.Int).Value = programaId;
                            validar.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            validar.ExecuteNonQuery();
                        }

                        foreach (Apm apm in apms)
                        {
                            int apmId = Guardar(programaId, apm, conexion, transaccion);
                            using (SqlCommand sincronizar = new SqlCommand(@"
                                IF EXISTS (SELECT 1 FROM dbo.CicloApm WHERE CicloId=@CicloId AND ClienteCodigo=@ClienteCodigo)
                                    UPDATE dbo.CicloApm
                                    SET ApmId=@ApmId, DiaPreparacion=@DiaPreparacion,
                                        ZonaPais=@ZonaPais, CodigoPostal=@CodigoPostal,
                                        ZonaAmba=@ZonaAmba, Provincia=@Provincia,
                                        Localidad=@Localidad, Fantasia=@Fantasia,
                                        SucursalDestino=@SucursalDestino,
                                        TiempoEntregaHoras=@TiempoEntregaHoras,
                                        FrecuenciaEntrega=@FrecuenciaEntrega, Analista=@Analista
                                    WHERE CicloId=@CicloId AND ClienteCodigo=@ClienteCodigo;
                                ELSE
                                    INSERT dbo.CicloApm
                                    (CicloId,ApmId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba,Provincia,Localidad,
                                     ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras,FrecuenciaEntrega,Analista)
                                    VALUES
                                    (@CicloId,@ApmId,@DiaPreparacion,@ZonaPais,@CodigoPostal,@ZonaAmba,@Provincia,@Localidad,
                                     @ClienteCodigo,@Fantasia,@SucursalDestino,@TiempoEntregaHoras,@FrecuenciaEntrega,@Analista);",
                                conexion, transaccion))
                            {
                                AgregarParametrosApm(sincronizar, cicloId, apmId, apm);
                                sincronizar.ExecuteNonQuery();
                            }
                        }
                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        // Sincroniza la matriz corporativa por código postal. Se limita a Beta
        // y a los cuatro campos definidos para no alterar pedidos ni turnos.
        public int ActualizarBaseBetaPorCodigoPostal(
            IList<ActualizacionPlanificacionCp> actualizaciones)
        {
            if (actualizaciones == null || actualizaciones.Count == 0)
                return 0;

            int filasActualizadas = 0;
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        const string consulta = @"
                            UPDATE A
                            SET TiempoEntregaHoras=@SlaHoras,
                                SucursalDestino=@SucursalDestino,
                                FrecuenciaEntrega=@Frecuencia,
                                Localidad=@Localidad
                            FROM dbo.Apm A
                            INNER JOIN dbo.Programas P ON P.Id=A.ProgramaId
                            WHERE P.Nombre=N'Beta' AND A.CodigoPostal=@CodigoPostal;

                            UPDATE CA
                            SET TiempoEntregaHoras=@SlaHoras,
                                SucursalDestino=@SucursalDestino,
                                FrecuenciaEntrega=@Frecuencia,
                                Localidad=@Localidad
                            FROM dbo.CicloApm CA
                            INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId
                            INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                            WHERE P.Nombre=N'Beta' AND CA.CodigoPostal=@CodigoPostal;";

                        foreach (ActualizacionPlanificacionCp actualizacion in actualizaciones)
                        {
                            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
                            {
                                comando.Parameters.Add("@CodigoPostal", SqlDbType.NVarChar, 10)
                                    .Value = actualizacion.CodigoPostal;
                                comando.Parameters.Add("@SlaHoras", SqlDbType.Int)
                                    .Value = actualizacion.SlaHoras;
                                AgregarTexto(comando, "@SucursalDestino", 100,
                                    actualizacion.SucursalDestino);
                                AgregarTexto(comando, "@Frecuencia", 250,
                                    actualizacion.Frecuencia);
                                AgregarTexto(comando, "@Localidad", 150,
                                    actualizacion.Localidad);
                                filasActualizadas += comando.ExecuteNonQuery();
                            }
                        }

                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }

            return filasActualizadas;
        }

        public void CrearSnapshotBaseBeta(int cicloId)
        {
            const string consulta = @"
                DECLARE @ProgramaId INT;
                SELECT @ProgramaId = C.ProgramaId
                FROM dbo.Ciclos C
                INNER JOIN dbo.Programas P ON P.Id=C.ProgramaId
                WHERE C.Id=@CicloId AND P.Nombre=N'Beta';

                IF @ProgramaId IS NULL RETURN;

                -- La base se copia una única vez, al nacer el ciclo vacío.
                -- Si el usuario borra un APM luego, esa decisión no se revierte.
                IF EXISTS (SELECT 1 FROM dbo.CicloApm WHERE CicloId=@CicloId) RETURN;

                ;WITH Fuente AS
                (
                    SELECT A.DiaPreparacion,A.ZonaPais,A.CodigoPostal,A.ZonaAmba,
                           A.Provincia,A.Localidad,A.ClienteCodigo,A.Fantasia,
                           A.SucursalDestino,A.TiempoEntregaHoras,A.FrecuenciaEntrega,A.Analista,
                           ROW_NUMBER() OVER
                           (
                               PARTITION BY A.ClienteCodigo
                               ORDER BY CASE WHEN A.ProgramaId=@ProgramaId THEN 0 ELSE 1 END, A.Id DESC
                           ) AS Orden
                    FROM dbo.Apm A
                    INNER JOIN dbo.Programas P ON P.Id=A.ProgramaId
                    WHERE P.Nombre=N'Beta' AND A.Activo=1
                )
                MERGE dbo.Apm AS Destino
                USING (SELECT * FROM Fuente WHERE Orden=1) AS Origen
                    ON Destino.ProgramaId=@ProgramaId
                   AND Destino.ClienteCodigo=Origen.ClienteCodigo
                WHEN MATCHED THEN UPDATE SET
                    DiaPreparacion=Origen.DiaPreparacion,
                    ZonaPais=Origen.ZonaPais,
                    CodigoPostal=Origen.CodigoPostal,
                    ZonaAmba=Origen.ZonaAmba,
                    Provincia=Origen.Provincia,
                    Localidad=Origen.Localidad,
                    Fantasia=Origen.Fantasia,
                    SucursalDestino=Origen.SucursalDestino,
                    TiempoEntregaHoras=Origen.TiempoEntregaHoras,
                    FrecuenciaEntrega=Origen.FrecuenciaEntrega,
                    Analista=Origen.Analista,
                    Activo=1
                WHEN NOT MATCHED THEN INSERT
                    (ProgramaId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba,Provincia,Localidad,
                     ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras,FrecuenciaEntrega,Analista,Activo)
                VALUES
                    (@ProgramaId,Origen.DiaPreparacion,Origen.ZonaPais,Origen.CodigoPostal,Origen.ZonaAmba,
                     Origen.Provincia,Origen.Localidad,Origen.ClienteCodigo,Origen.Fantasia,
                     Origen.SucursalDestino,Origen.TiempoEntregaHoras,Origen.FrecuenciaEntrega,
                     Origen.Analista,1);

                INSERT dbo.CicloApm
                (CicloId,ApmId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba,Provincia,Localidad,
                 ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras,FrecuenciaEntrega,Analista)
                SELECT @CicloId,A.Id,A.DiaPreparacion,A.ZonaPais,A.CodigoPostal,A.ZonaAmba,A.Provincia,
                       A.Localidad,A.ClienteCodigo,A.Fantasia,A.SucursalDestino,A.TiempoEntregaHoras,
                       A.FrecuenciaEntrega,A.Analista
                FROM dbo.Apm A
                WHERE A.ProgramaId=@ProgramaId AND A.Activo=1
                  AND NOT EXISTS
                  (
                      SELECT 1 FROM dbo.CicloApm CA
                      WHERE CA.CicloId=@CicloId
                        AND CA.ClienteCodigo=A.ClienteCodigo
                  );";
            accesoDatos.EjecutarAccion(consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
        }

        private static void InsertarEnCiclo(int cicloId, int apmId, Apm apm,
            SqlConnection conexion, SqlTransaction transaccion)
        {
            const string consulta = @"
                INSERT dbo.CicloApm
                    (CicloId,ApmId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba,Provincia,Localidad,
                     ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras,FrecuenciaEntrega,Analista)
                VALUES
                    (@CicloId,@ApmId,@DiaPreparacion,@ZonaPais,@CodigoPostal,@ZonaAmba,@Provincia,@Localidad,
                     @ClienteCodigo,@Fantasia,@SucursalDestino,@TiempoEntregaHoras,@FrecuenciaEntrega,@Analista);";
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                comando.Parameters.Add("@ApmId", SqlDbType.Int).Value = apmId;
                comando.Parameters.Add("@DiaPreparacion", SqlDbType.Int).Value = apm.DiaPreparacion;
                AgregarTexto(comando, "@ZonaPais", 50, apm.ZonaPais);
                AgregarTexto(comando, "@CodigoPostal", 10, apm.CodigoPostal);
                AgregarTexto(comando, "@ZonaAmba", 50, apm.ZonaAmba);
                AgregarTexto(comando, "@Provincia", 100, apm.Provincia);
                AgregarTexto(comando, "@Localidad", 150, apm.Localidad);
                AgregarTexto(comando, "@ClienteCodigo", 30, apm.ClienteCodigo);
                AgregarTexto(comando, "@Fantasia", 200, apm.Fantasia);
                AgregarTexto(comando, "@SucursalDestino", 100, apm.SucursalDestino);
                comando.Parameters.Add("@TiempoEntregaHoras", SqlDbType.Int).Value = apm.TiempoEntregaHoras;
                AgregarTexto(comando, "@FrecuenciaEntrega", 250, apm.FrecuenciaEntrega);
                AgregarTexto(comando, "@Analista", 150, apm.Analista);
                comando.ExecuteNonQuery();
            }
        }

        private static void AgregarParametrosApm(
            SqlCommand comando,
            int cicloId,
            int apmId,
            Apm apm)
        {
            comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
            comando.Parameters.Add("@ApmId", SqlDbType.Int).Value = apmId;
            comando.Parameters.Add("@DiaPreparacion", SqlDbType.Int).Value = apm.DiaPreparacion;
            AgregarTexto(comando, "@ZonaPais", 50, apm.ZonaPais);
            AgregarTexto(comando, "@CodigoPostal", 10, apm.CodigoPostal);
            AgregarTexto(comando, "@ZonaAmba", 50, apm.ZonaAmba);
            AgregarTexto(comando, "@Provincia", 100, apm.Provincia);
            AgregarTexto(comando, "@Localidad", 150, apm.Localidad);
            AgregarTexto(comando, "@ClienteCodigo", 30, apm.ClienteCodigo);
            AgregarTexto(comando, "@Fantasia", 200, apm.Fantasia);
            AgregarTexto(comando, "@SucursalDestino", 100, apm.SucursalDestino);
            comando.Parameters.Add("@TiempoEntregaHoras", SqlDbType.Int).Value = apm.TiempoEntregaHoras;
            AgregarTexto(comando, "@FrecuenciaEntrega", 250, apm.FrecuenciaEntrega);
            AgregarTexto(comando, "@Analista", 150, apm.Analista);
        }

        private static void AgregarTexto(
            SqlCommand comando,
            string nombre,
            int longitud,
            string valor)
        {
            comando.Parameters.Add(nombre, SqlDbType.NVarChar, longitud).Value =
                string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim();
        }
    }
}
