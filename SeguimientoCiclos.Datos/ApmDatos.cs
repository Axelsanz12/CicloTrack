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

        public void ReemplazarPadron(int programaId, IList<Apm> apms)
        {
            SqlConnection conexion = accesoDatos.CrearConexion();
            SqlTransaction transaccion = null;

            try
            {
                conexion.Open();
                transaccion = conexion.BeginTransaction();

                DesactivarPadron(programaId, conexion, transaccion);
                foreach (Apm apm in apms)
                {
                    Guardar(programaId, apm, conexion, transaccion);
                }

                ActualizarCiclosActivos(programaId, conexion, transaccion);
                transaccion.Commit();
            }
            catch
            {
                if (transaccion != null)
                {
                    transaccion.Rollback();
                }

                throw;
            }
            finally
            {
                if (transaccion != null)
                {
                    transaccion.Dispose();
                }

                conexion.Close();
                conexion.Dispose();
            }
        }

        private static void DesactivarPadron(
            int programaId,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            using (SqlCommand comando = new SqlCommand(
                "UPDATE dbo.Apm SET Activo = 0 WHERE ProgramaId = @ProgramaId;",
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@ProgramaId", SqlDbType.Int).Value = programaId;
                comando.ExecuteNonQuery();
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

        private static void ActualizarCiclosActivos(
            int programaId,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta =
                "UPDATE CA SET " +
                "CA.DiaPreparacion=A.DiaPreparacion,CA.ZonaPais=A.ZonaPais," +
                "CA.CodigoPostal=A.CodigoPostal,CA.ZonaAmba=A.ZonaAmba," +
                "CA.Provincia=A.Provincia,CA.Localidad=A.Localidad," +
                "CA.ClienteCodigo=A.ClienteCodigo,CA.Fantasia=A.Fantasia," +
                "CA.SucursalDestino=A.SucursalDestino," +
                "CA.TiempoEntregaHoras=A.TiempoEntregaHoras," +
                "CA.FrecuenciaEntrega=A.FrecuenciaEntrega,CA.Analista=A.Analista " +
                "FROM dbo.CicloApm CA " +
                "INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId " +
                "INNER JOIN dbo.Apm A ON A.Id=CA.ApmId " +
                "WHERE C.ProgramaId=@ProgramaId AND C.Activo=1 " +
                "AND A.ProgramaId=@ProgramaId AND A.Activo=1; " +
                "DELETE CA FROM dbo.CicloApm CA INNER JOIN dbo.Ciclos C ON C.Id=CA.CicloId " +
                "LEFT JOIN dbo.Apm A ON A.Id=CA.ApmId AND A.Activo=1 " +
                "WHERE C.ProgramaId=@ProgramaId AND C.Activo=1 " +
                "AND A.Id IS NULL " +
                "AND NOT EXISTS (SELECT 1 FROM dbo.Pedidos P WHERE P.CicloApmId=CA.Id); " +
                "INSERT dbo.CicloApm (CicloId,ApmId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba," +
                "Provincia,Localidad,ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras," +
                "FrecuenciaEntrega,Analista) " +
                "SELECT C.Id,A.Id,A.DiaPreparacion,A.ZonaPais,A.CodigoPostal,A.ZonaAmba,A.Provincia," +
                "A.Localidad,A.ClienteCodigo,A.Fantasia,A.SucursalDestino,A.TiempoEntregaHoras," +
                "A.FrecuenciaEntrega,A.Analista FROM dbo.Ciclos C CROSS JOIN dbo.Apm A " +
                "WHERE C.ProgramaId=@ProgramaId AND C.Activo=1 AND A.ProgramaId=@ProgramaId " +
                "AND A.Activo=1 " +
                "AND NOT EXISTS (SELECT 1 FROM dbo.CicloApm CA " +
                "WHERE CA.CicloId=C.Id AND CA.ApmId=A.Id);";

            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                comando.Parameters.Add("@ProgramaId", SqlDbType.Int).Value = programaId;
                comando.ExecuteNonQuery();
            }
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
