using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Datos
{
    public class CicloDatos
    {
        private readonly AccesoDatos accesoDatos;

        public CicloDatos()
        {
            accesoDatos = new AccesoDatos();
        }

        public IList<Ciclo> Listar()
        {
            const string consulta =
                "SELECT C.Id, C.ProgramaId, P.Nombre AS ProgramaNombre, C.Nombre, " +
                "C.FechaInicio, C.FechaCierre, C.CapacidadDiaria, " +
                "C.FechaPlanificacion, C.Activo " +
                "FROM dbo.Ciclos C " +
                "INNER JOIN dbo.Programas P ON P.Id = C.ProgramaId " +
                "WHERE P.Nombre IN (N'Beta', N'Austral') " +
                "ORDER BY C.FechaInicio DESC, P.Nombre, C.Nombre;";

            DataTable tabla = accesoDatos.EjecutarConsulta(consulta);
            IList<Ciclo> ciclos = new List<Ciclo>();

            foreach (DataRow fila in tabla.Rows)
            {
                ciclos.Add(Mapear(fila));
            }

            return ciclos;
        }

        public IList<Ciclo> ListarActivosPorPrograma(int programaId)
        {
            const string consulta =
                "SELECT C.Id, C.ProgramaId, P.Nombre AS ProgramaNombre, C.Nombre, " +
                "C.FechaInicio, C.FechaCierre, C.CapacidadDiaria, " +
                "C.FechaPlanificacion, C.Activo " +
                "FROM dbo.Ciclos C " +
                "INNER JOIN dbo.Programas P ON P.Id = C.ProgramaId " +
                // El nombre unifica registros históricos duplicados de Programas
                // sin mezclar Beta con Austral en los selectores.
                "WHERE P.Nombre = (SELECT Nombre FROM dbo.Programas WHERE Id = @ProgramaId) " +
                "ORDER BY C.FechaInicio DESC;";

            DataTable tabla = accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int) { Value = programaId });
            IList<Ciclo> ciclos = new List<Ciclo>();

            foreach (DataRow fila in tabla.Rows)
            {
                ciclos.Add(Mapear(fila));
            }

            return ciclos;
        }

        public bool Existe(int programaId, DateTime fechaInicio)
        {
            const string consulta =
                "SELECT COUNT(1) FROM dbo.Ciclos " +
                "WHERE ProgramaId = @ProgramaId AND FechaInicio = @FechaInicio;";

            object resultado = accesoDatos.EjecutarEscalar(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int) { Value = programaId },
                new SqlParameter("@FechaInicio", SqlDbType.Date) { Value = fechaInicio.Date });

            return Convert.ToInt32(resultado) > 0;
        }

        public bool EsProgramaHabilitado(int programaId)
        {
            const string consulta =
                "SELECT COUNT(1) FROM dbo.Programas " +
                "WHERE Id = @ProgramaId AND Activo = 1 " +
                "AND Nombre IN (N'Beta', N'Austral');";

            object resultado = accesoDatos.EjecutarEscalar(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int)
                {
                    Value = programaId
                });

            return Convert.ToInt32(resultado) == 1;
        }

        public bool ExisteSuperposicion(
            int programaId,
            DateTime fechaInicio,
            DateTime fechaCierre)
        {
            const string consulta =
                "SELECT COUNT(1) FROM dbo.Ciclos " +
                "WHERE ProgramaId = @ProgramaId " +
                "AND FechaInicio <= @FechaCierre " +
                "AND FechaCierre >= @FechaInicio;";

            object resultado = accesoDatos.EjecutarEscalar(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int) { Value = programaId },
                new SqlParameter("@FechaInicio", SqlDbType.Date) { Value = fechaInicio.Date },
                new SqlParameter("@FechaCierre", SqlDbType.Date) { Value = fechaCierre.Date });

            return Convert.ToInt32(resultado) > 0;
        }

        public Ciclo ObtenerPorId(int cicloId)
        {
            const string consulta =
                "SELECT C.Id, C.ProgramaId, P.Nombre AS ProgramaNombre, C.Nombre, " +
                "C.FechaInicio, C.FechaCierre, C.CapacidadDiaria, " +
                "C.FechaPlanificacion, C.Activo " +
                "FROM dbo.Ciclos C " +
                "INNER JOIN dbo.Programas P ON P.Id = C.ProgramaId " +
                "WHERE C.Id = @Id;";

            DataTable tabla = accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@Id", SqlDbType.Int) { Value = cicloId });

            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int ContarPedidos(int cicloId)
        {
            object resultado = accesoDatos.EjecutarEscalar(
                "SELECT COUNT(1) FROM dbo.Pedidos WHERE CicloId = @CicloId;",
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
            return Convert.ToInt32(resultado);
        }

        public IList<Ciclo> ListarSimultaneos(int cicloId)
        {
            const string consulta =
                "SELECT C2.Id, C2.ProgramaId, P.Nombre AS ProgramaNombre, C2.Nombre, " +
                "C2.FechaInicio, C2.FechaCierre, C2.CapacidadDiaria, " +
                "C2.FechaPlanificacion, C2.Activo " +
                "FROM dbo.Ciclos C1 " +
                "INNER JOIN dbo.Ciclos C2 ON C2.Id <> C1.Id " +
                "INNER JOIN dbo.Programas P ON P.Id = C2.ProgramaId " +
                "WHERE C1.Id = @CicloId " +
                "AND C1.Activo = 1 AND C2.Activo = 1 " +
                "AND C2.FechaInicio <= C1.FechaCierre " +
                "AND C2.FechaCierre >= C1.FechaInicio " +
                "ORDER BY C2.FechaInicio, P.Nombre;";

            DataTable tabla = accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
            IList<Ciclo> ciclos = new List<Ciclo>();
            foreach (DataRow fila in tabla.Rows)
                ciclos.Add(Mapear(fila));
            return ciclos;
        }

        public int Insertar(Ciclo ciclo)
        {
            const string consulta =
                "INSERT INTO dbo.Ciclos (ProgramaId, Nombre, FechaInicio, FechaCierre, Activo) " +
                "VALUES (@ProgramaId, @Nombre, @FechaInicio, @FechaCierre, 1); " +
                "SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object resultado = accesoDatos.EjecutarEscalar(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int) { Value = ciclo.ProgramaId },
                new SqlParameter("@Nombre", SqlDbType.NVarChar, 100) { Value = ciclo.Nombre },
                new SqlParameter("@FechaInicio", SqlDbType.Date) { Value = ciclo.FechaInicio.Date },
                new SqlParameter("@FechaCierre", SqlDbType.Date) { Value = ciclo.FechaCierre.Date });

            return Convert.ToInt32(resultado);
        }

        public void CambiarEstado(int cicloId, bool activo)
        {
            const string consulta =
                "UPDATE dbo.Ciclos SET Activo = @Activo WHERE Id = @Id;";

            int filas = accesoDatos.EjecutarAccion(
                consulta,
                new SqlParameter("@Activo", SqlDbType.Bit) { Value = activo },
                new SqlParameter("@Id", SqlDbType.Int) { Value = cicloId });

            if (filas == 0)
            {
                throw new InvalidOperationException("No se encontró el ciclo seleccionado.");
            }
        }

        public void Eliminar(int cicloId, string usuario)
        {
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();

                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        RegistrarEliminacion(
                            cicloId,
                            usuario,
                            conexion,
                            transaccion);
                        EliminarInformacionRelacionada(cicloId, conexion, transaccion);
                        EliminarCiclo(cicloId, conexion, transaccion);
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

        private static void RegistrarEliminacion(
            int cicloId,
            string usuario,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta = @"
                INSERT dbo.CiclosEliminadosAuditoria
                (
                    CicloIdOriginal, ProgramaId, Nombre, FechaInicio, FechaCierre,
                    PedidosEliminados, Usuario
                )
                SELECT
                    C.Id, C.ProgramaId, C.Nombre, C.FechaInicio, C.FechaCierre,
                    (SELECT COUNT(1) FROM dbo.Pedidos P WHERE P.CicloId = C.Id),
                    @Usuario
                FROM dbo.Ciclos C
                WHERE C.Id = @Id;";

            using (SqlCommand comando = new SqlCommand(
                consulta,
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = cicloId;
                comando.Parameters.Add("@Usuario", SqlDbType.NVarChar, 150).Value =
                    string.IsNullOrWhiteSpace(usuario) ? "Usuario local" : usuario;
                comando.ExecuteNonQuery();
            }
        }

        private static void EliminarInformacionRelacionada(
            int cicloId,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta = @"
                DELETE T
                FROM dbo.Turnos T
                INNER JOIN dbo.Pedidos P ON P.Id = T.PedidoId
                WHERE P.CicloId = @Id;

                DELETE PD
                FROM dbo.PedidoDetalles PD
                INNER JOIN dbo.Pedidos P ON P.Id = PD.PedidoId
                WHERE P.CicloId = @Id;

                DELETE FROM dbo.PlanificacionHistorial WHERE CicloId = @Id;
                DELETE FROM dbo.Importaciones WHERE CicloId = @Id;
                DELETE FROM dbo.Pedidos WHERE CicloId = @Id;
                DELETE FROM dbo.CicloApm WHERE CicloId = @Id;";

            using (SqlCommand comando = new SqlCommand(
                consulta,
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = cicloId;
                comando.ExecuteNonQuery();
            }
        }

        private static void EliminarCiclo(
            int cicloId,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            using (SqlCommand comando = new SqlCommand(
                "DELETE FROM dbo.Ciclos WHERE Id = @Id;",
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = cicloId;

                if (comando.ExecuteNonQuery() == 0)
                {
                    throw new InvalidOperationException(
                        "No se encontró el ciclo seleccionado.");
                }
            }
        }

        private static Ciclo Mapear(DataRow fila)
        {
            return new Ciclo
            {
                Id = Convert.ToInt32(fila["Id"]),
                ProgramaId = Convert.ToInt32(fila["ProgramaId"]),
                ProgramaNombre = Convert.ToString(fila["ProgramaNombre"]),
                Nombre = Convert.ToString(fila["Nombre"]),
                FechaInicio = Convert.ToDateTime(fila["FechaInicio"]),
                FechaCierre = Convert.ToDateTime(fila["FechaCierre"]),
                CapacidadDiaria = Convert.ToInt32(fila["CapacidadDiaria"]),
                FechaPlanificacion = fila["FechaPlanificacion"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(fila["FechaPlanificacion"]),
                Activo = Convert.ToBoolean(fila["Activo"])
            };
        }
    }
}
