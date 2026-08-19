using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Datos
{
    public class TurnoDatos
    {
        private readonly AccesoDatos accesoDatos = new AccesoDatos();

        public DataTable Listar(
            int cicloId,
            string analista,
            string estado,
            DateTime? fechaPlanificada)
        {
            const string consulta = @"
                SELECT
                    P.Id AS PedidoId,
                    CASE
                        WHEN UPPER(ISNULL(CA.Analista, N'')) LIKE N'%XLOOKUP%'
                            THEN N'Sin asignar'
                        ELSE CA.Analista
                    END AS Analista,
                    CA.ClienteCodigo,
                    CA.Fantasia AS Apm,
                    CA.Provincia,
                    CA.Localidad,
                    CA.FrecuenciaEntrega,
                    P.FechaPlanificada,
                    P.NumeroEntrega,
                    P.NumeroPedidoMulti,
                    P.Remito,
                    P.EstadoGuia,
                    T.FechaTurno,
                    T.FranjaHoraria,
                    CASE
                        WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) = N'E' OR ISNULL(T.Estado, N'') = N'Entregado'
                            THEN N'Entregado'
                        ELSE ISNULL(T.Estado, N'Pendiente')
                    END AS EstadoTurno
                FROM dbo.Pedidos P
                INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                INNER JOIN dbo.Ciclos C ON C.Id = P.CicloId
                INNER JOIN dbo.Programas PR ON PR.Id = C.ProgramaId
                LEFT JOIN dbo.Turnos T ON T.PedidoId = P.Id
                WHERE P.CicloId = @CicloId
                  AND PR.Nombre = N'Beta'
                  AND NULLIF(LTRIM(RTRIM(P.NumeroEntrega)), N'') IS NOT NULL
                  AND (@Analista = N'' OR ISNULL(CA.Analista, N'') = @Analista)
                  AND (@FechaPlanificada IS NULL
                       OR P.FechaPlanificada = @FechaPlanificada)
                  AND
                  (
                      @Estado = N''
                      OR CASE
                            WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) = N'E' OR ISNULL(T.Estado, N'') = N'Entregado'
                                THEN N'Entregado'
                            ELSE ISNULL(T.Estado, N'Pendiente')
                         END = @Estado
                  )
                ORDER BY
                    ISNULL(CA.Analista, N''),
                    CA.Fantasia,
                    P.NumeroPedidoMulti;";

            return accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId },
                new SqlParameter("@Analista", SqlDbType.NVarChar, 150)
                {
                    Value = analista ?? string.Empty
                },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30)
                {
                    Value = estado ?? string.Empty
                },
                new SqlParameter("@FechaPlanificada", SqlDbType.Date)
                {
                    Value = fechaPlanificada.HasValue
                        ? (object)fechaPlanificada.Value.Date
                        : DBNull.Value
                });
        }

        public DataTable ListarAnalistas(int cicloId)
        {
            const string consulta = @"
                SELECT DISTINCT ISNULL(CA.Analista, N'') AS Analista
                FROM dbo.Pedidos P
                INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                INNER JOIN dbo.Ciclos C ON C.Id = P.CicloId
                INNER JOIN dbo.Programas PR ON PR.Id = C.ProgramaId
                WHERE P.CicloId = @CicloId
                  AND PR.Nombre = N'Beta'
                  AND NULLIF(LTRIM(RTRIM(P.NumeroEntrega)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(CA.Analista)), N'') IS NOT NULL
                  AND UPPER(CA.Analista) NOT LIKE N'%XLOOKUP%'
                ORDER BY Analista;";

            return accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
        }

        public DataTable ListarParaExportar(
            int cicloId,
            string analista,
            string estado,
            DateTime? fechaPlanificada)
        {
            const string consulta = @"
                ;WITH Detalles AS
                (
                    SELECT PD.PedidoId,
                           SUM(ISNULL(PD.Cantidad, 0)) AS Cantidad,
                           STUFF((SELECT N' | ' + ISNULL(PD2.Descripcion, N'')
                                  FROM dbo.PedidoDetalles PD2
                                  WHERE PD2.PedidoId = PD.PedidoId
                                    AND NULLIF(LTRIM(RTRIM(PD2.Descripcion)), N'') IS NOT NULL
                                  FOR XML PATH(N''), TYPE).value(N'.', N'nvarchar(max)'), 1, 3, N'') AS Descripcion
                    FROM dbo.PedidoDetalles PD
                    GROUP BY PD.PedidoId
                )
                SELECT P.NumeroPedidoMulti AS NroPed, P.Fecha, CA.Fantasia, P.Direccion,
                       COALESCE(NULLIF(P.Localidad, N''), CA.Localidad) AS Localidad,
                       COALESCE(NULLIF(P.CodigoPostal, N''), CA.CodigoPostal) AS CodPost,
                       COALESCE(NULLIF(P.SucursalDestino, N''), CA.SucursalDestino) AS Sucursal,
                       COALESCE(NULLIF(P.Provincia, N''), CA.Provincia) AS Provincia,
                       P.Remito, P.FechaRemito, P.EstadoRemito AS EstadoRem,
                       P.NumeroEntrega AS NroEntrega, P.FechaOl AS FechaGuia,
                       CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) = N'E'
                                  OR ISNULL(T.Estado, N'') = N'Entregado' THEN N'Entregado'
                            ELSE ISNULL(T.Estado, N'Pendiente') END AS EstadoTurno,
                       ISNULL(D.Cantidad, 0) AS Cantidad, D.Descripcion,
                       T.FechaTurno AS Turno, T.FranjaHoraria AS Horario,
                       CASE WHEN UPPER(ISNULL(CA.Analista, N'')) LIKE N'%XLOOKUP%'
                                THEN N'Sin asignar' ELSE CA.Analista END AS Analista,
                       CA.FrecuenciaEntrega AS Frecuencia, P.Observaciones
                FROM dbo.Pedidos P
                INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                INNER JOIN dbo.Ciclos C ON C.Id = P.CicloId
                INNER JOIN dbo.Programas PR ON PR.Id = C.ProgramaId
                LEFT JOIN dbo.Turnos T ON T.PedidoId = P.Id
                LEFT JOIN Detalles D ON D.PedidoId = P.Id
                WHERE P.CicloId = @CicloId AND PR.Nombre = N'Beta'
                  AND NULLIF(LTRIM(RTRIM(P.NumeroEntrega)), N'') IS NOT NULL
                  AND (@Analista = N'' OR ISNULL(CA.Analista, N'') = @Analista)
                  AND (@FechaPlanificada IS NULL OR P.FechaPlanificada = @FechaPlanificada)
                  AND (@Estado = N'' OR CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) = N'E'
                                               OR ISNULL(T.Estado, N'') = N'Entregado' THEN N'Entregado'
                                              ELSE ISNULL(T.Estado, N'Pendiente') END = @Estado)
                ORDER BY CA.Analista, CA.Fantasia, P.NumeroPedidoMulti;";

            return accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId },
                new SqlParameter("@Analista", SqlDbType.NVarChar, 150) { Value = analista ?? string.Empty },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30) { Value = estado ?? string.Empty },
                new SqlParameter("@FechaPlanificada", SqlDbType.Date)
                {
                    Value = fechaPlanificada.HasValue ? (object)fechaPlanificada.Value.Date : DBNull.Value
                });
        }

        public DataTable ListarDias(int cicloId)
        {
            const string consulta = @"
                SELECT DISTINCT P.FechaPlanificada
                FROM dbo.Pedidos P
                INNER JOIN dbo.Ciclos C ON C.Id = P.CicloId
                INNER JOIN dbo.Programas PR ON PR.Id = C.ProgramaId
                WHERE P.CicloId = @CicloId
                  AND PR.Nombre = N'Beta'
                  AND P.FechaPlanificada IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(P.NumeroEntrega)), N'') IS NOT NULL
                ORDER BY P.FechaPlanificada;";

            return accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
        }

        public DataTable ListarFeriados()
        {
            return accesoDatos.EjecutarConsulta(
                "SELECT Fecha FROM dbo.Feriados ORDER BY Fecha;");
        }

        public void Guardar(
            int pedidoId,
            DateTime? fechaTurno,
            string franjaHoraria,
            string estado)
        {
            const string consulta = @"
                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.Pedidos
                    WHERE Id = @PedidoId
                      AND UPPER(LTRIM(RTRIM(ISNULL(EstadoGuia, N'')))) = N'E'
                )
                BEGIN
                    RAISERROR(
                        N'El pedido ya está entregado y no puede modificarse.',
                        16,
                        1);
                    RETURN;
                END;

                IF NOT EXISTS
                (
                    SELECT 1 FROM dbo.Pedidos
                    WHERE Id = @PedidoId
                      AND NULLIF(LTRIM(RTRIM(NumeroEntrega)), N'') IS NOT NULL
                )
                BEGIN
                    RAISERROR(N'El pedido no tiene guía generada y no puede turnarse.', 16, 1);
                    RETURN;
                END;

                MERGE dbo.Turnos AS Destino
                USING
                (
                    SELECT @PedidoId AS PedidoId
                ) AS Origen
                    ON Destino.PedidoId = Origen.PedidoId
                WHEN MATCHED THEN
                    UPDATE SET
                        FechaTurno = @FechaTurno,
                        FranjaHoraria = @FranjaHoraria,
                        Estado = @Estado,
                        FechaActualizacion = SYSDATETIME()
                WHEN NOT MATCHED THEN
                    INSERT (PedidoId, FechaTurno, FranjaHoraria, Estado)
                    VALUES (@PedidoId, @FechaTurno, @FranjaHoraria, @Estado);";

            accesoDatos.EjecutarAccion(
                consulta,
                new SqlParameter("@PedidoId", SqlDbType.Int)
                {
                    Value = pedidoId
                },
                new SqlParameter("@FechaTurno", SqlDbType.Date)
                {
                    Value = fechaTurno.HasValue
                        ? (object)fechaTurno.Value.Date
                        : DBNull.Value
                },
                new SqlParameter("@FranjaHoraria", SqlDbType.NVarChar, 30)
                {
                    Value = string.IsNullOrWhiteSpace(franjaHoraria)
                        ? (object)DBNull.Value
                        : franjaHoraria.Trim()
                },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30)
                {
                    Value = estado
                });
        }

        public bool EstaEntregado(int pedidoId)
        {
            const string consulta = @"
                SELECT CASE
                    WHEN EXISTS
                    (
                        SELECT 1
                        FROM dbo.Pedidos
                        WHERE Id = @PedidoId
                          AND UPPER(LTRIM(RTRIM(ISNULL(EstadoGuia, N'')))) = N'E'
                    )
                    THEN 1 ELSE 0
                END AS Entregado;";

            DataTable resultado = accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@PedidoId", SqlDbType.Int) { Value = pedidoId });

            return resultado.Rows.Count > 0 &&
                   Convert.ToBoolean(resultado.Rows[0]["Entregado"]);
        }

        public ResultadoImportacionTurnos ActualizarDesdeImportacion(
            int cicloId, IList<TurnoImportado> turnos)
        {
            var resultado = new ResultadoImportacionTurnos();
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        foreach (TurnoImportado turno in turnos)
                        {
                            int pedidoId;
                            int cicloApmId;
                            using (SqlCommand buscar = new SqlCommand(@"
                                SELECT Id, CicloApmId FROM dbo.Pedidos
                                WHERE CicloId=@CicloId AND NumeroPedidoMulti=@NumeroPedido;",
                                conexion, transaccion))
                            {
                                buscar.Parameters.AddWithValue("@CicloId", cicloId);
                                buscar.Parameters.AddWithValue("@NumeroPedido", turno.NumeroPedido);
                                using (SqlDataReader lector = buscar.ExecuteReader())
                                {
                                    if (!lector.Read())
                                    {
                                        resultado.PedidosNoEncontrados++;
                                        continue;
                                    }
                                    pedidoId = lector.GetInt32(0);
                                    cicloApmId = lector.GetInt32(1);
                                }
                            }

                            if (!string.IsNullOrWhiteSpace(turno.Analista))
                            {
                                using (SqlCommand analista = new SqlCommand(
                                    "UPDATE dbo.CicloApm SET Analista=@Analista WHERE Id=@Id;",
                                    conexion, transaccion))
                                {
                                    analista.Parameters.Add("@Analista", SqlDbType.NVarChar, 150).Value = turno.Analista.Trim();
                                    analista.Parameters.AddWithValue("@Id", cicloApmId);
                                    analista.ExecuteNonQuery();
                                }
                            }

                            using (SqlCommand guardar = new SqlCommand(@"
                                MERGE dbo.Turnos AS Destino
                                USING (SELECT @PedidoId AS PedidoId) AS Origen ON Destino.PedidoId=Origen.PedidoId
                                WHEN MATCHED THEN UPDATE SET FechaTurno=@FechaTurno, FranjaHoraria=@Horario,
                                    Estado=@Estado, FechaActualizacion=SYSDATETIME()
                                WHEN NOT MATCHED THEN INSERT (PedidoId, FechaTurno, FranjaHoraria, Estado)
                                    VALUES (@PedidoId, @FechaTurno, @Horario, @Estado);",
                                conexion, transaccion))
                            {
                                guardar.Parameters.AddWithValue("@PedidoId", pedidoId);
                                guardar.Parameters.Add("@FechaTurno", SqlDbType.Date).Value = turno.FechaTurno.HasValue ? (object)turno.FechaTurno.Value : DBNull.Value;
                                guardar.Parameters.Add("@Horario", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(turno.Horario) ? (object)DBNull.Value : turno.Horario.Trim();
                                guardar.Parameters.Add("@Estado", SqlDbType.NVarChar, 30).Value = turno.Estado;
                                guardar.ExecuteNonQuery();
                            }
                            resultado.TurnosActualizados++;
                        }
                        transaccion.Commit();
                        return resultado;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
