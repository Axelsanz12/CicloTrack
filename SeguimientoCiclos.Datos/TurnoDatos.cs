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
                    CA.TiempoEntregaHoras,
                    P.FechaPlanificada,
                    P.NumeroEntrega,
                    P.FechaOl AS FechaGuia,
                    P.NumeroPedidoMulti,
                    P.Remito,
                    P.EstadoGuia,
                    T.FechaTurno,
                    T.FranjaHoraria,
                    ISNULL(T.Bloqueado, 0) AS Bloqueado,
                    ISNULL(CA.CantidadReturnados, 0) AS CantidadReturnados,
                    UR.Observacion AS UltimaObservacion,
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
                OUTER APPLY
                (
                    SELECT TOP (1) R.Observacion
                    FROM dbo.TurnoReturnados R
                    WHERE R.PedidoId = P.Id
                    ORDER BY R.FechaModificacion DESC, R.Id DESC
                ) UR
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

        public DataTable ListarApmsReturnables(int cicloId)
        {
            const string consulta = @"
                SELECT DISTINCT CA.ClienteCodigo, CA.Fantasia
                FROM dbo.CicloApm CA
                INNER JOIN dbo.Pedidos P ON P.CicloApmId = CA.Id
                INNER JOIN dbo.Turnos T ON T.PedidoId = P.Id
                WHERE CA.CicloId = @CicloId
                  AND ISNULL(T.Bloqueado, 0) = 1
                  AND T.Estado = N'Turnado'
                  AND UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) <> N'E'
                  AND ISNULL(T.Estado, N'') <> N'Entregado'
                ORDER BY CA.Fantasia, CA.ClienteCodigo;";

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

        public DataTable ListarCompletoParaExportar(
            int cicloId,
            string analista,
            string estado,
            DateTime? fechaPlanificada)
        {
            const string consulta = @"
                SELECT
                    P.Remito,
                    CA.ClienteCodigo AS Cliente,
                    CA.Fantasia,
                    P.Direccion,
                    COALESCE(NULLIF(P.Localidad, N''), CA.Localidad) AS Localidad,
                    COALESCE(NULLIF(P.Provincia, N''), CA.Provincia) AS Provincia,
                    P.PedidoNumero AS Pedido,
                    P.NumeroEntrega AS NroEntrega,
                    P.FechaOl AS FechaOl,
                    P.FechaEntrega,
                    P.EstadoGuia,
                    CASE
                        WHEN P.Id IS NULL THEN N'Pendiente'
                        WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) = N'E'
                             OR ISNULL(T.Estado, N'') = N'Entregado' THEN N'Entregado'
                        ELSE ISNULL(T.Estado, N'Pendiente')
                    END AS EstadoTurno,
                    T.FechaTurno AS Turno,
                    T.FranjaHoraria AS Horario,
                    CASE
                        WHEN UPPER(ISNULL(CA.Analista, N'')) LIKE N'%XLOOKUP%'
                            THEN N'Sin asignar'
                        ELSE CA.Analista
                    END AS Analista
                    ,ISNULL(CA.CantidadReturnados, 0) AS CantidadReturnados
                FROM dbo.CicloApm CA
                INNER JOIN dbo.Ciclos C ON C.Id = CA.CicloId
                INNER JOIN dbo.Programas PR ON PR.Id = C.ProgramaId
                LEFT JOIN dbo.Pedidos P ON P.CicloApmId = CA.Id
                LEFT JOIN dbo.Turnos T ON T.PedidoId = P.Id
                WHERE CA.CicloId = @CicloId
                  AND PR.Nombre = N'Beta'
                  AND (@Analista = N'' OR ISNULL(CA.Analista, N'') = @Analista)
                  AND (@FechaPlanificada IS NULL OR P.FechaPlanificada = @FechaPlanificada)
                  AND
                  (
                      @Estado = N''
                      OR CASE
                            WHEN P.Id IS NULL THEN N'Pendiente'
                            WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) = N'E'
                                 OR ISNULL(T.Estado, N'') = N'Entregado' THEN N'Entregado'
                            ELSE ISNULL(T.Estado, N'Pendiente')
                         END = @Estado
                  )
                ORDER BY ISNULL(CA.Analista, N''), CA.Fantasia, P.PedidoNumero;";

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
                @"SELECT Fecha
                  FROM dbo.Feriados
                  WHERE UPPER(ISNULL(Descripcion, N'')) NOT LIKE N'%NO LABORABLE%'
                  ORDER BY Fecha;");
        }

        public DataTable ObtenerDatosParaGuardar(int pedidoId)
        {
            const string consulta = @"
                SELECT CA.FrecuenciaEntrega, CA.TiempoEntregaHoras, P.FechaOl,
                       CA.Fantasia AS Apm
                FROM dbo.Pedidos P
                INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                INNER JOIN dbo.Ciclos C ON C.Id = P.CicloId
                INNER JOIN dbo.Programas PR ON PR.Id = C.ProgramaId
                WHERE P.Id = @PedidoId
                  AND PR.Nombre = N'Beta';";

            return accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@PedidoId", SqlDbType.Int) { Value = pedidoId });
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

                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.Turnos
                    WHERE PedidoId = @PedidoId
                      AND ISNULL(Bloqueado, 0) = 1
                )
                BEGIN
                    RAISERROR(
                        N'El turno ya está asignado. Use Returnar para modificarlo.',
                        16,
                        1);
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
                        Bloqueado = CASE WHEN @Estado = N'Turnado' THEN 1 ELSE Bloqueado END,
                        FechaActualizacion = SYSDATETIME()
                WHEN NOT MATCHED THEN
                    INSERT (PedidoId, FechaTurno, FranjaHoraria, Estado, Bloqueado)
                    VALUES (@PedidoId, @FechaTurno, @FranjaHoraria, @Estado,
                            CASE WHEN @Estado = N'Turnado' THEN 1 ELSE 0 END);";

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

        public void GuardarReturnado(
            int cicloId,
            string clienteCodigo,
            IList<int> pedidoIds,
            IList<DateTime?> fechas,
            IList<string> franjas,
            IList<string> estados,
            string observacion)
        {
            if (pedidoIds == null || pedidoIds.Count == 0 ||
                fechas == null || franjas == null || estados == null ||
                pedidoIds.Count != fechas.Count ||
                pedidoIds.Count != franjas.Count ||
                pedidoIds.Count != estados.Count)
                throw new ArgumentException("No hay cambios de returnado válidos.");
            if (string.IsNullOrWhiteSpace(observacion) || observacion.Trim().Length > 500)
                throw new ArgumentException("La observación es obligatoria y admite hasta 500 caracteres.");

            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        int cicloApmId;
                        using (SqlCommand validarApm = new SqlCommand(@"
                            SELECT Id
                            FROM dbo.CicloApm
                            WHERE CicloId = @CicloId
                              AND ClienteCodigo = @ClienteCodigo;",
                            conexion, transaccion))
                        {
                            validarApm.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                            validarApm.Parameters.Add("@ClienteCodigo", SqlDbType.NVarChar, 30).Value = clienteCodigo;
                            object valor = validarApm.ExecuteScalar();
                            if (valor == null)
                                throw new InvalidOperationException("El APM seleccionado no pertenece al ciclo.");
                            cicloApmId = Convert.ToInt32(valor);
                        }

                        int numeroReturnado;
                        using (SqlCommand contar = new SqlCommand(@"
                            UPDATE dbo.CicloApm
                            SET CantidadReturnados = ISNULL(CantidadReturnados, 0) + 1
                            WHERE Id = @CicloApmId;
                            SELECT CantidadReturnados FROM dbo.CicloApm WHERE Id = @CicloApmId;",
                            conexion, transaccion))
                        {
                            contar.Parameters.Add("@CicloApmId", SqlDbType.Int).Value = cicloApmId;
                            numeroReturnado = Convert.ToInt32(contar.ExecuteScalar());
                        }

                        for (int indice = 0; indice < pedidoIds.Count; indice++)
                        {
                            using (SqlCommand guardar = new SqlCommand(@"
                                IF NOT EXISTS
                                (
                                    SELECT 1
                                    FROM dbo.Pedidos P
                                    INNER JOIN dbo.Turnos T ON T.PedidoId = P.Id
                                    WHERE P.Id = @PedidoId
                                      AND P.CicloId = @CicloId
                                      AND P.CicloApmId = @CicloApmId
                                      AND ISNULL(T.Bloqueado, 0) = 1
                                      AND T.Estado = N'Turnado'
                                      AND UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, N'')))) <> N'E'
                                      AND ISNULL(T.Estado, N'') <> N'Entregado'
                                )
                                BEGIN
                                    RAISERROR(N'El turno no puede returnarse o ya fue entregado.', 16, 1);
                                    RETURN;
                                END;

                                INSERT dbo.TurnoReturnados
                                (CicloId,CicloApmId,PedidoId,ClienteCodigo,Fantasia,Analista,
                                 Provincia,Localidad,FrecuenciaEntrega,
                                 Remito,NumeroPedido,NumeroEntrega,FechaPlanificada,
                                 FechaTurnoAnterior,FechaTurnoNueva,HorarioAnterior,HorarioNuevo,
                                 Observacion,NumeroReturnado)
                                SELECT P.CicloId,P.CicloApmId,P.Id,CA.ClienteCodigo,CA.Fantasia,CA.Analista,
                                       CA.Provincia,CA.Localidad,CA.FrecuenciaEntrega,
                                       P.Remito,P.NumeroPedidoMulti,P.NumeroEntrega,P.FechaPlanificada,
                                       T.FechaTurno,@FechaTurno,T.FranjaHoraria,@FranjaHoraria,
                                       @Observacion,@NumeroReturnado
                                FROM dbo.Pedidos P
                                INNER JOIN dbo.CicloApm CA ON CA.Id=P.CicloApmId
                                INNER JOIN dbo.Turnos T ON T.PedidoId=P.Id
                                WHERE P.Id=@PedidoId;

                                UPDATE dbo.Turnos
                                SET FechaTurno = @FechaTurno,
                                    FranjaHoraria = @FranjaHoraria,
                                    Bloqueado = 1,
                                    FechaActualizacion = SYSDATETIME()
                                WHERE PedidoId = @PedidoId;",
                                conexion, transaccion))
                            {
                                guardar.Parameters.Add("@PedidoId", SqlDbType.Int).Value = pedidoIds[indice];
                                guardar.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                                guardar.Parameters.Add("@CicloApmId", SqlDbType.Int).Value = cicloApmId;
                                guardar.Parameters.Add("@FechaTurno", SqlDbType.Date).Value =
                                    fechas[indice].HasValue ? (object)fechas[indice].Value.Date : DBNull.Value;
                                guardar.Parameters.Add("@FranjaHoraria", SqlDbType.NVarChar, 30).Value =
                                    string.IsNullOrWhiteSpace(franjas[indice])
                                        ? (object)DBNull.Value
                                        : franjas[indice].Trim();
                                guardar.Parameters.Add("@Estado", SqlDbType.NVarChar, 30).Value = estados[indice];
                                guardar.Parameters.Add("@Observacion", SqlDbType.NVarChar, 500).Value = observacion.Trim();
                                guardar.Parameters.Add("@NumeroReturnado", SqlDbType.Int).Value = numeroReturnado;
                                guardar.ExecuteNonQuery();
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

        public DataTable ListarHistorialReturnados(int cicloId, string analista,
            string estado, DateTime? fechaPlanificada, string filtroApm)
        {
            const string consulta = @"
                SELECT FechaModificacion, N'Turnado' AS EstadoTurno,
                       Analista, ClienteCodigo, Fantasia, Provincia, Localidad,
                       FrecuenciaEntrega, Remito,
                       NumeroPedido, NumeroEntrega, FechaPlanificada,
                       FechaTurnoAnterior, FechaTurnoNueva,
                       HorarioAnterior, HorarioNuevo, Observacion, NumeroReturnado
                FROM dbo.TurnoReturnados
                WHERE CicloId=@CicloId
                  AND (@Analista=N'' OR ISNULL(Analista,N'')=@Analista)
                  AND (@Estado=N'' OR @Estado=N'Turnado')
                  AND (@Fecha IS NULL OR FechaPlanificada=@Fecha)
                  AND (@Apm=N'' OR Fantasia LIKE N'%' + @Apm + N'%')
                ORDER BY FechaModificacion DESC, Id DESC;";
            return accesoDatos.EjecutarConsulta(consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId },
                new SqlParameter("@Analista", SqlDbType.NVarChar, 150) { Value = analista ?? string.Empty },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30) { Value = estado ?? string.Empty },
                new SqlParameter("@Fecha", SqlDbType.Date) { Value = fechaPlanificada.HasValue ? (object)fechaPlanificada.Value.Date : DBNull.Value },
                new SqlParameter("@Apm", SqlDbType.NVarChar, 200) { Value = (filtroApm ?? string.Empty).Trim() });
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

    }
}
