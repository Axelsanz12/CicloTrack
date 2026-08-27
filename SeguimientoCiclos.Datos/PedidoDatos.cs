using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Datos
{
    public class PedidoDatos
    {
        private const string ConsultaSeguimiento = @"
            ;WITH Cantidades AS
            (
                SELECT
                    PD.PedidoId,
                    SUM(PD.Cantidad) AS CantidadTotal
                FROM dbo.PedidoDetalles PD
                INNER JOIN dbo.Pedidos PedidoFiltro ON PedidoFiltro.Id = PD.PedidoId
                WHERE PedidoFiltro.CicloId = @CicloId
                GROUP BY PD.PedidoId
            )
            SELECT
                CA.DiaPreparacion,
                CA.TiempoEntregaHoras,
                CA.ClienteCodigo,
                CA.Fantasia,
                CA.Provincia,
                CA.Localidad,
                CA.CodigoPostal,
                CASE
                    WHEN UPPER(ISNULL(CA.Analista, N'')) LIKE N'%XLOOKUP%'
                        THEN N'Sin asignar'
                    ELSE CA.Analista
                END AS Analista,
                P.NumeroPedidoMulti,
                P.PedidoNumero AS Pedido,
                P.Remito,
                P.FechaRemito,
                P.NumeroEntrega,
                P.EstadoRemito,
                P.EstadoGuia,
                P.FechaEntrega,
                P.CantidadLineas,
                C.CantidadTotal,
                P.OrdenPlanificacion,
                P.DiaPlanificado,
                P.FechaPlanificada,
                CASE
                    WHEN P.Id IS NULL THEN 'Sin pedido'
                    WHEN UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, '')))) = 'E'
                        THEN 'Entregado'
                    WHEN NULLIF(P.Remito, '') IS NOT NULL THEN 'Remitido'
                    ELSE 'Con pedido'
                END AS Estado
            FROM dbo.CicloApm CA
            LEFT JOIN dbo.Pedidos P ON P.CicloApmId = CA.Id
            LEFT JOIN Cantidades C ON C.PedidoId = P.Id
            WHERE CA.CicloId = @CicloId
                AND (@FiltroApm = N'' OR CA.Fantasia LIKE N'%' + @FiltroApm + N'%')
                AND (@Dia IS NULL OR P.DiaPlanificado = @Dia)
                AND
                (
                    @Remito = ''
                    OR (@Remito = 'Con' AND NULLIF(P.Remito, '') IS NOT NULL)
                    OR (@Remito = 'Sin' AND NULLIF(P.Remito, '') IS NULL)
                )
                AND
                (
                    @Entrega = ''
                    OR
                    (
                        @Entrega = 'Entregado'
                        AND UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, '')))) = 'E'
                    )
                    OR
                    (
                        @Entrega = 'Pendiente'
                        AND UPPER(LTRIM(RTRIM(ISNULL(P.EstadoGuia, '')))) <> 'E'
                    )
                )
                AND
                (
                    @NumeroPedido = ''
                    OR CHARINDEX(@NumeroPedido, ISNULL(P.NumeroPedidoMulti, '')) > 0
                    OR CHARINDEX(@NumeroPedido, ISNULL(P.PedidoNumero, '')) > 0
                )
                AND
                (
                    @NumeroGuia = ''
                    OR CHARINDEX(@NumeroGuia, ISNULL(P.Remito, '')) > 0
                )
                AND
                (
                    @GuiaGestionada = ''
                    OR (@GuiaGestionada = 'Con' AND NULLIF(LTRIM(RTRIM(P.NumeroEntrega)), '') IS NOT NULL)
                    OR (@GuiaGestionada = 'Sin' AND NULLIF(LTRIM(RTRIM(P.NumeroEntrega)), '') IS NULL)
                )
            ORDER BY
                CASE WHEN P.OrdenPlanificacion IS NULL THEN 1 ELSE 0 END,
                P.OrdenPlanificacion,
                CA.Fantasia;";

        private readonly AccesoDatos accesoDatos = new AccesoDatos();

        public ResultadoImportacion GuardarImportacion(
            int cicloId,
            string nombreArchivo,
            string hash,
            IList<Pedido> pedidos,
            int filasProcesadas,
            bool reemplazarPedidosAnteriores,
            string usuario)
        {
            SqlConnection conexion = accesoDatos.CrearConexion();
            SqlTransaction transaccion = null;
            try
            {
                conexion.Open();
                transaccion = conexion.BeginTransaction();
                CrearSnapshotSiFalta(cicloId, conexion, transaccion);
                if (reemplazarPedidosAnteriores)
                {
                    // Conserva los Id de pedidos existentes y, con ellos, sus turnos.
                    PrepararSincronizacionPedidos(conexion, transaccion);
                    CargarPedidosImportados(pedidos, conexion, transaccion);
                }
                else
                {
                    ConsolidarPedidosDuplicadosPorNumero(
                        cicloId,
                        conexion,
                        transaccion);
                }
                IDictionary<string, int> apms = CargarApms(cicloId, conexion, transaccion);

                int detalles = 0;
                foreach (Pedido pedido in pedidos)
                {
                    int cicloApmId;
                    if (!apms.TryGetValue(pedido.ClienteCodigo, out cicloApmId))
                    {
                        throw new InvalidOperationException(
                            "El cliente " + pedido.ClienteCodigo + " no existe en el padrón del ciclo.");
                    }

                    pedido.CicloId = cicloId;
                    pedido.CicloApmId = cicloApmId;
                    int pedidoId = GuardarPedido(pedido, conexion, transaccion);
                    ReemplazarDetalles(pedidoId, pedido.Detalles, conexion, transaccion);
                    detalles += pedido.Detalles.Count;
                }

                if (reemplazarPedidosAnteriores)
                    EliminarPedidosQueNoEstanEnImportacion(cicloId, conexion, transaccion);

                GenerarPlanificacion(
                    cicloId,
                    "Sistema",
                    "Actualización por importación",
                    true,
                    false,
                    conexion,
                    transaccion);

                RegistrarImportacion(
                    cicloId, nombreArchivo, hash, filasProcesadas, pedidos.Count, usuario,
                    conexion, transaccion);
                transaccion.Commit();

                int pedidosGuardados = ContarPedidos(cicloId, conexion);

                return new ResultadoImportacion
                {
                    FilasProcesadas = filasProcesadas,
                    PedidosProcesados = pedidos.Count,
                    DetallesProcesados = detalles,
                    PedidosGuardadosEnCiclo = pedidosGuardados
                };
            }
            catch
            {
                if (transaccion != null) transaccion.Rollback();
                throw;
            }
            finally
            {
                if (transaccion != null) transaccion.Dispose();
                conexion.Close();
                conexion.Dispose();
            }
        }

        public void Replanificar(int cicloId, string usuario, int diasPlanificacion,
            bool conservarCambiosManuales)
        {
            if (diasPlanificacion < 1 || diasPlanificacion > 365)
                throw new ArgumentException("La cantidad de días debe estar entre 1 y 365.");

            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();

                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        int capacidad = CalcularCapacidadParaDias(
                            cicloId, diasPlanificacion, conexion, transaccion);

                        using (SqlCommand comando = new SqlCommand(
                            "UPDATE dbo.Ciclos SET CapacidadDiaria = @Capacidad WHERE Id = @CicloId;",
                            conexion,
                            transaccion))
                        {
                            comando.Parameters.Add("@CicloId", SqlDbType.Int)
                                .Value = cicloId;
                            comando.Parameters.Add("@Capacidad", SqlDbType.Int)
                                .Value = capacidad;

                            if (comando.ExecuteNonQuery() == 0)
                            {
                                throw new InvalidOperationException(
                                    "No se encontró el ciclo seleccionado.");
                            }
                        }

                        GenerarPlanificacion(
                            cicloId,
                            usuario,
                            "Replanificación " + (conservarCambiosManuales
                                ? "con cambios manuales" : "completa") +
                                " en " + diasPlanificacion + " día(s)",
                            true,
                            conservarCambiosManuales,
                            conexion,
                            transaccion);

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

        private static int CalcularCapacidadParaDias(
            int cicloId,
            int diasPlanificacion,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta = @"
                ;WITH Cantidades AS
                (
                    SELECT PedidoId, SUM(Cantidad) AS CantidadTotal
                    FROM dbo.PedidoDetalles
                    GROUP BY PedidoId
                ),
                PedidosOrdenados AS
                (
                    SELECT
                        COALESCE(NULLIF(UPPER(LTRIM(RTRIM(CA.Fantasia))), N''),
                                 N'CLIENTE-' + ISNULL(CA.ClienteCodigo, N'SIN-CODIGO')) AS Grupo,
                        ROW_NUMBER() OVER
                        (
                            ORDER BY CA.TiempoEntregaHoras DESC,
                                     ISNULL(P.CantidadLineas, 0) DESC,
                                     ISNULL(C.CantidadTotal, 0) DESC,
                                     P.NumeroPedidoMulti ASC
                        ) AS PrioridadOriginal
                    FROM dbo.Pedidos P
                    INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                    LEFT JOIN Cantidades C ON C.PedidoId = P.Id
                    WHERE P.CicloId = @CicloId
                )
                SELECT COUNT(1) AS CantidadPedidos
                FROM PedidosOrdenados
                GROUP BY Grupo
                ORDER BY MIN(PrioridadOriginal);";

            IList<int> grupos = new List<int>();
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                using (SqlDataReader lector = comando.ExecuteReader())
                    while (lector.Read()) grupos.Add(lector.GetInt32(0));
            }

            if (grupos.Count == 0)
                throw new InvalidOperationException(
                    "No hay pedidos cargados para replanificar este ciclo.");

            int total = 0;
            int mayorGrupo = 0;
            foreach (int grupo in grupos)
            {
                total += grupo;
                if (grupo > mayorGrupo) mayorGrupo = grupo;
            }

            int capacidadInicial = Math.Max(
                mayorGrupo,
                (int)Math.Ceiling((double)total / diasPlanificacion));
            for (int capacidad = capacidadInicial; capacidad <= total; capacidad++)
            {
                int dia = 1;
                int ocupacion = 0;
                foreach (int grupo in grupos)
                {
                    if (ocupacion + grupo <= capacidad) ocupacion += grupo;
                    else { dia++; ocupacion = grupo; }
                }
                if (dia <= diasPlanificacion) return capacidad;
            }
            return total;
        }

        public DataTable ListarSeguimiento(
            int cicloId,
            int? diaPlanificado,
            string filtroRemito,
            string filtroEntrega,
            string numeroPedido,
            string numeroGuia,
            string filtroGuiaGestionada,
            string filtroApm = null)
        {
            return accesoDatos.EjecutarConsulta(
                ConsultaSeguimiento,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId },
                new SqlParameter("@Dia", SqlDbType.Int)
                {
                    Value = diaPlanificado.HasValue
                        ? (object)diaPlanificado.Value
                        : DBNull.Value
                },
                new SqlParameter("@Remito", SqlDbType.NVarChar, 10)
                {
                    Value = filtroRemito ?? string.Empty
                },
                new SqlParameter("@Entrega", SqlDbType.NVarChar, 10)
                {
                    Value = filtroEntrega ?? string.Empty
                },
                new SqlParameter("@NumeroPedido", SqlDbType.NVarChar, 50)
                {
                    Value = (numeroPedido ?? string.Empty).Trim()
                },
                new SqlParameter("@NumeroGuia", SqlDbType.NVarChar, 50)
                {
                    Value = (numeroGuia ?? string.Empty).Trim()
                },
                new SqlParameter("@GuiaGestionada", SqlDbType.NVarChar, 10)
                {
                    Value = filtroGuiaGestionada ?? string.Empty
                },
                new SqlParameter("@FiltroApm", SqlDbType.NVarChar, 200)
                {
                    Value = (filtroApm ?? string.Empty).Trim()
                });
        }

        public DataTable ListarDiasPlanificados(int cicloId)
        {
            const string consulta = @"
                SELECT DISTINCT DiaPlanificado, FechaPlanificada
                FROM dbo.Pedidos
                WHERE CicloId = @CicloId
                  AND DiaPlanificado IS NOT NULL
                ORDER BY DiaPlanificado;";

            return accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
        }

        public DateTime? ObtenerFinPlanificacion(int cicloId)
        {
            object resultado = accesoDatos.EjecutarEscalar(
                "SELECT MAX(FechaPlanificada) FROM dbo.Pedidos WHERE CicloId = @CicloId;",
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
            return resultado == null || resultado == DBNull.Value
                ? (DateTime?)null
                : Convert.ToDateTime(resultado);
        }

        public IDictionary<string, string> ListarClientesYFantasiasDelCiclo(
            int cicloId)
        {
            const string consulta = @"
                SELECT ClienteCodigo, Fantasia
                FROM dbo.CicloApm
                WHERE CicloId = @CicloId;";
            DataTable tabla = accesoDatos.EjecutarConsulta(
                consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
            IDictionary<string, string> clientes =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in tabla.Rows)
            {
                string cliente = Convert.ToString(fila["ClienteCodigo"]).Trim();
                string fantasia = Convert.ToString(fila["Fantasia"]).Trim();
                if (cliente.Length > 0 && fantasia.Length > 0 &&
                    !clientes.ContainsKey(cliente))
                    clientes.Add(cliente, fantasia);
            }
            return clientes;
        }

        public int ObtenerUltimoCicloConPedidos(int programaId)
        {
            const string consulta = @"
                SELECT TOP (1) P.CicloId
                FROM dbo.Pedidos P
                INNER JOIN dbo.Ciclos C ON C.Id = P.CicloId
                WHERE C.ProgramaId = @ProgramaId
                GROUP BY P.CicloId
                ORDER BY MAX(P.FechaActualizacion) DESC, P.CicloId DESC;";

            object resultado = accesoDatos.EjecutarEscalar(
                consulta,
                new SqlParameter("@ProgramaId", SqlDbType.Int) { Value = programaId });
            return resultado == null || resultado == DBNull.Value
                ? 0
                : Convert.ToInt32(resultado);
        }

        public DataTable ObtenerUltimaImportacionRecetas(int cicloId)
        {
            const string consulta = @"
                SELECT TOP (1) FechaCarga, NombreArchivo, PedidosProcesados
                FROM dbo.Importaciones
                WHERE CicloId = @CicloId AND PedidosProcesados > 0
                ORDER BY FechaCarga DESC, Id DESC;";
            return accesoDatos.EjecutarConsulta(consulta,
                new SqlParameter("@CicloId", SqlDbType.Int) { Value = cicloId });
        }

        public void RegistrarImportacionPlanificacion(int cicloId, string nombreArchivo, int filas, string usuario)
        {
            using (SqlConnection conexion = accesoDatos.CrearConexion())
            {
                conexion.Open();
                RegistrarImportacion(cicloId, nombreArchivo, new string('0', 64), filas, 0, usuario, conexion, null);
            }
        }

        private static int ContarPedidos(int cicloId, SqlConnection conexion)
        {
            using (SqlCommand comando = new SqlCommand(
                "SELECT COUNT(1) FROM dbo.Pedidos WHERE CicloId = @CicloId;",
                conexion))
            {
                comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                return Convert.ToInt32(comando.ExecuteScalar());
            }
        }

        private static void PrepararSincronizacionPedidos(
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            using (SqlCommand comando = new SqlCommand(
                "CREATE TABLE #PedidosImportados (NumeroPedidoMulti NVARCHAR(30) COLLATE DATABASE_DEFAULT NOT NULL, ClienteCodigo NVARCHAR(30) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (NumeroPedidoMulti, ClienteCodigo));",
                conexion,
                transaccion))
            {
                comando.ExecuteNonQuery();
            }
        }

        private static void CargarPedidosImportados(
            IEnumerable<Pedido> pedidos,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            using (SqlCommand comando = new SqlCommand(
                "INSERT #PedidosImportados (NumeroPedidoMulti, ClienteCodigo) VALUES (@NumeroPedidoMulti, @ClienteCodigo);",
                conexion,
                transaccion))
            {
                SqlParameter numero = comando.Parameters.Add(
                    "@NumeroPedidoMulti", SqlDbType.NVarChar, 30);
                SqlParameter cliente = comando.Parameters.Add(
                    "@ClienteCodigo", SqlDbType.NVarChar, 30);
                foreach (Pedido pedido in pedidos)
                {
                    numero.Value = pedido.NumeroPedidoMulti;
                    cliente.Value = pedido.ClienteCodigo;
                    comando.ExecuteNonQuery();
                }
            }
        }

        private static void EliminarPedidosQueNoEstanEnImportacion(
            int cicloId,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta = @"
                DELETE P
                FROM dbo.Pedidos P
                WHERE P.CicloId = @CicloId
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM #PedidosImportados I
                      WHERE I.NumeroPedidoMulti COLLATE DATABASE_DEFAULT =
                            P.NumeroPedidoMulti COLLATE DATABASE_DEFAULT
                        AND I.ClienteCodigo COLLATE DATABASE_DEFAULT =
                            P.ClienteCodigo COLLATE DATABASE_DEFAULT
                  );";
            using (SqlCommand comando = new SqlCommand(
                consulta,
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                comando.ExecuteNonQuery();
            }
        }

        private static void ConsolidarPedidosDuplicadosPorNumero(
            int cicloId,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            IDictionary<string, int> pedidosPorNumero =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            IDictionary<int, string> numeroNormalizadoPorId =
                new Dictionary<int, string>();
            IList<KeyValuePair<int, string>> duplicados =
                new List<KeyValuePair<int, string>>();

            using (SqlCommand comando = new SqlCommand(
                "SELECT Id, NumeroPedidoMulti, ClienteCodigo FROM dbo.Pedidos WHERE CicloId = @CicloId ORDER BY Id;",
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        int id = lector.GetInt32(0);
                        string numero = NormalizarNumeroPedido(lector.GetString(1));
                        string cliente = lector.IsDBNull(2) ? string.Empty : lector.GetString(2);
                        string clave = numero + "|" + cliente.Trim().ToUpperInvariant();
                        if (pedidosPorNumero.ContainsKey(clave))
                        {
                            duplicados.Add(new KeyValuePair<int, string>(id, numero));
                        }
                        else
                        {
                            pedidosPorNumero.Add(clave, id);
                            numeroNormalizadoPorId.Add(id, numero);
                        }
                    }
                }
            }

            foreach (KeyValuePair<int, string> duplicado in duplicados)
            {
                using (SqlCommand comando = new SqlCommand(
                    "DELETE FROM dbo.Pedidos WHERE Id = @Id;",
                    conexion,
                    transaccion))
                {
                    comando.Parameters.Add("@Id", SqlDbType.Int).Value = duplicado.Key;
                    comando.ExecuteNonQuery();
                }
            }

            foreach (KeyValuePair<int, string> pedido in numeroNormalizadoPorId)
            {
                using (SqlCommand comando = new SqlCommand(
                    "UPDATE dbo.Pedidos SET NumeroPedidoMulti = @Numero WHERE Id = @Id;",
                    conexion,
                    transaccion))
                {
                    comando.Parameters.Add("@Numero", SqlDbType.NVarChar, 30).Value = pedido.Value;
                    comando.Parameters.Add("@Id", SqlDbType.Int).Value = pedido.Key;
                    comando.ExecuteNonQuery();
                }
            }
        }

        private static string NormalizarNumeroPedido(string valor)
        {
            string numero = (valor ?? string.Empty).Trim();
            bool soloDigitos = numero.Length > 0;
            foreach (char caracter in numero)
            {
                if (!char.IsDigit(caracter))
                {
                    soloDigitos = false;
                    break;
                }
            }

            if (!soloDigitos) return numero;
            numero = numero.TrimStart('0');
            return numero.Length == 0 ? "0" : numero;
        }

        private static void GenerarPlanificacion(
            int cicloId,
            string usuario,
            string motivo,
            bool forzar,
            bool conservarCambiosManuales,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string consulta = @"
                IF @Forzar = 0
                   AND EXISTS
                   (
                       SELECT 1
                       FROM dbo.Pedidos
                       WHERE CicloId = @CicloId
                         AND OrdenPlanificacion IS NOT NULL
                   )
                    RETURN;

                UPDATE dbo.Pedidos
                SET OrdenPlanificacion = NULL,
                    DiaPlanificado = NULL,
                    FechaPlanificada = NULL
                WHERE CicloId = @CicloId;

                DECLARE @Capacidad INT =
                    (SELECT CapacidadDiaria FROM dbo.Ciclos WHERE Id = @CicloId);
                DECLARE @FechaInicio DATE =
                    (SELECT FechaInicio FROM dbo.Ciclos WHERE Id = @CicloId);

                IF @Capacidad IS NULL OR @Capacidad <= 0
                BEGIN
                    RAISERROR(N'La capacidad diaria del ciclo no es válida.', 16, 1);
                    RETURN;
                END;

                -- Un mismo APM debe salir junto para no duplicar recorridos.
                -- Si por sí solo supera la capacidad, se avisa en lugar de partirlo.
                IF EXISTS
                (
                    SELECT 1
                    FROM dbo.Pedidos P
                    INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                    WHERE P.CicloId = @CicloId
                    GROUP BY COALESCE(NULLIF(UPPER(LTRIM(RTRIM(CA.Fantasia))), N''),
                                      N'CLIENTE-' + ISNULL(CA.ClienteCodigo, N'SIN-CODIGO'))
                    HAVING COUNT(1) > @Capacidad
                )
                BEGIN
                    RAISERROR(N'Un APM tiene más pedidos que la capacidad diaria. Aumentá la capacidad antes de replanificar.', 16, 1);
                    RETURN;
                END;

                ;WITH Cantidades AS
                (
                    SELECT PedidoId, SUM(Cantidad) AS CantidadTotal
                    FROM dbo.PedidoDetalles
                    GROUP BY PedidoId
                ),
                PedidosOrdenados AS
                (
                    SELECT
                        P.Id,
                        COALESCE(NULLIF(UPPER(LTRIM(RTRIM(CA.Fantasia))), N''),
                                 N'CLIENTE-' + ISNULL(CA.ClienteCodigo, N'SIN-CODIGO')) AS Grupo,
                        ROW_NUMBER() OVER
                        (
                            ORDER BY ISNULL(CA.PrioridadManual, 0) DESC,
                                     CA.TiempoEntregaHoras DESC,
                                     ISNULL(P.CantidadLineas, 0) DESC,
                                     ISNULL(C.CantidadTotal, 0) DESC,
                                     P.NumeroPedidoMulti ASC
                        ) AS PrioridadOriginal
                    FROM dbo.Pedidos P
                    INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                    LEFT JOIN Cantidades C ON C.PedidoId = P.Id
                    WHERE P.CicloId = @CicloId
                ),
                GruposBase AS
                (
                    SELECT
                        PO.Grupo,
                        COUNT(1) AS CantidadPedidos,
                        MIN(PO.PrioridadOriginal) AS PrimeraPrioridad
                    FROM PedidosOrdenados PO
                    GROUP BY PO.Grupo
                ),
                Grupos AS
                (
                    SELECT
                        Grupo,
                        CantidadPedidos,
                        ROW_NUMBER() OVER
                        (
                            ORDER BY PrimeraPrioridad ASC
                        ) AS NumeroGrupo
                    FROM GruposBase
                ),
                PlanGrupos AS
                (
                    SELECT
                        NumeroGrupo,
                        Grupo,
                        CantidadPedidos,
                        1 AS Dia,
                        CantidadPedidos AS Ocupacion
                    FROM Grupos
                    WHERE NumeroGrupo = 1

                    UNION ALL

                    SELECT
                        G.NumeroGrupo,
                        G.Grupo,
                        G.CantidadPedidos,
                        CASE WHEN PG.Ocupacion + G.CantidadPedidos <= @Capacidad
                             THEN PG.Dia ELSE PG.Dia + 1 END,
                        CASE WHEN PG.Ocupacion + G.CantidadPedidos <= @Capacidad
                             THEN PG.Ocupacion + G.CantidadPedidos ELSE G.CantidadPedidos END
                    FROM PlanGrupos PG
                    INNER JOIN Grupos G ON G.NumeroGrupo = PG.NumeroGrupo + 1
                ),
                Ordenados AS
                (
                    SELECT
                        PO.Id,
                        PG.Dia,
                        PG.NumeroGrupo,
                        ROW_NUMBER() OVER
                        (
                            PARTITION BY PG.Dia
                            ORDER BY PG.NumeroGrupo, PO.PrioridadOriginal
                        ) AS OrdenDia
                    FROM PedidosOrdenados PO
                    INNER JOIN PlanGrupos PG ON PG.Grupo = PO.Grupo
                )
                UPDATE P
                SET OrdenPlanificacion = ((O.Dia - 1) * @Capacidad) + O.OrdenDia,
                    DiaPlanificado = O.Dia
                FROM dbo.Pedidos P
                INNER JOIN Ordenados O ON O.Id = P.Id
                OPTION (MAXRECURSION 0);

                IF @ConservarCambiosManuales = 1
                BEGIN
                    UPDATE P
                    SET DiaPlanificado = CA.DiaPlanificadoManual
                    FROM dbo.Pedidos P
                    INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                    WHERE P.CicloId = @CicloId
                      AND CA.DiaPlanificadoManual IS NOT NULL;

                    ;WITH OrdenManual AS
                    (
                        SELECT P.Id,
                               ROW_NUMBER() OVER
                               (
                                   ORDER BY P.DiaPlanificado,
                                            ISNULL(CA.PrioridadManual, 0) DESC,
                                            P.OrdenPlanificacion
                               ) AS Orden
                        FROM dbo.Pedidos P
                        INNER JOIN dbo.CicloApm CA ON CA.Id = P.CicloApmId
                        WHERE P.CicloId = @CicloId
                    )
                    UPDATE P SET OrdenPlanificacion = O.Orden
                    FROM dbo.Pedidos P
                    INNER JOIN OrdenManual O ON O.Id = P.Id;
                END;

                ;WITH Numeros AS
                (
                    SELECT 0 AS Numero
                    UNION ALL
                    SELECT Numero + 1 FROM Numeros WHERE Numero < 365
                ),
                DiasHabiles AS
                (
                    SELECT
                        DATEADD(DAY, Numero, @FechaInicio) AS Fecha,
                        ROW_NUMBER() OVER (ORDER BY Numero) AS Dia
                    FROM Numeros
                    WHERE DATEDIFF(DAY, '19000101', DATEADD(DAY, Numero, @FechaInicio)) % 7
                          NOT IN (5, 6)
                      AND NOT EXISTS
                      (
                          SELECT 1
                          FROM dbo.Feriados F
                          WHERE F.Fecha = DATEADD(DAY, Numero, @FechaInicio)
                            AND UPPER(ISNULL(F.Descripcion, N'')) NOT LIKE N'%NO LABORABLE%'
                      )
                )
                UPDATE P
                SET FechaPlanificada = D.Fecha
                FROM dbo.Pedidos P
                INNER JOIN DiasHabiles D ON D.Dia = P.DiaPlanificado
                WHERE P.CicloId = @CicloId
                OPTION (MAXRECURSION 366);

                DECLARE @Planificados INT =
                    (SELECT COUNT(1) FROM dbo.Pedidos
                     WHERE CicloId = @CicloId AND OrdenPlanificacion IS NOT NULL);

                UPDATE dbo.Ciclos
                SET FechaPlanificacion = SYSDATETIME()
                WHERE Id = @CicloId;

                INSERT dbo.PlanificacionHistorial
                    (CicloId, Usuario, CapacidadDiaria, PedidosPlanificados, Motivo)
                VALUES
                    (@CicloId, @Usuario, @Capacidad, @Planificados, @Motivo);";

            using (SqlCommand comando = new SqlCommand(
                consulta,
                conexion,
                transaccion))
            {
                comando.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                comando.Parameters.Add("@Usuario", SqlDbType.NVarChar, 150)
                    .Value = string.IsNullOrWhiteSpace(usuario) ? "Desconocido" : usuario;
                comando.Parameters.Add("@Motivo", SqlDbType.NVarChar, 50).Value = motivo;
                comando.Parameters.Add("@Forzar", SqlDbType.Bit).Value = forzar;
                comando.Parameters.Add("@ConservarCambiosManuales", SqlDbType.Bit)
                    .Value = conservarCambiosManuales;
                comando.ExecuteNonQuery();
            }
        }

        private static void CrearSnapshotSiFalta(int cicloId, SqlConnection c, SqlTransaction t)
        {
            const string sql =
                "IF NOT EXISTS (SELECT 1 FROM dbo.CicloApm WHERE CicloId=@CicloId) " +
                "INSERT dbo.CicloApm (CicloId,ApmId,DiaPreparacion,ZonaPais,CodigoPostal,ZonaAmba," +
                "Provincia,Localidad,ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras," +
                "FrecuenciaEntrega,Analista) SELECT @CicloId,Id,DiaPreparacion,ZonaPais,CodigoPostal," +
                "ZonaAmba,Provincia,Localidad,ClienteCodigo,Fantasia,SucursalDestino,TiempoEntregaHoras," +
                "FrecuenciaEntrega,Analista FROM dbo.Apm WHERE ProgramaId=(SELECT ProgramaId FROM dbo.Ciclos WHERE Id=@CicloId) AND Activo=1;";
            using (SqlCommand cmd = new SqlCommand(sql, c, t))
            {
                cmd.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                cmd.ExecuteNonQuery();
            }
        }

        private static IDictionary<string, int> CargarApms(int cicloId, SqlConnection c, SqlTransaction t)
        {
            IDictionary<string, int> resultado =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            using (SqlCommand cmd = new SqlCommand(
                "SELECT Id,ClienteCodigo FROM dbo.CicloApm WHERE CicloId=@CicloId", c, t))
            {
                cmd.Parameters.Add("@CicloId", SqlDbType.Int).Value = cicloId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                    while (reader.Read()) resultado[reader.GetString(1)] = reader.GetInt32(0);
            }
            return resultado;
        }

        private static int GuardarPedido(Pedido p, SqlConnection c, SqlTransaction t)
        {
            const string buscar = "SELECT Id FROM dbo.Pedidos WHERE CicloId=@CicloId AND NumeroPedidoMulti=@Numero AND ClienteCodigo=@Cliente";
            int? id = null;
            using (SqlCommand cmd = new SqlCommand(buscar, c, t))
            {
                cmd.Parameters.Add("@CicloId", SqlDbType.Int).Value = p.CicloId;
                cmd.Parameters.Add("@Numero", SqlDbType.NVarChar, 30).Value = p.NumeroPedidoMulti;
                cmd.Parameters.Add("@Cliente", SqlDbType.NVarChar, 30).Value = p.ClienteCodigo;
                object valor = cmd.ExecuteScalar();
                if (valor != null) id = Convert.ToInt32(valor);
            }

            string columnas =
                "CicloApmId=@CicloApmId,NumeroInterno=@NumeroInterno,Fecha=@Fecha,ClienteCodigo=@Cliente," +
                "Fantasia=@Fantasia,Direccion=@Direccion,Localidad=@Localidad,CodigoPostal=@CP,Provincia=@Provincia," +
                "FechaPedido=@FechaPedido,PedidoNumero=@PedidoNumero,Remito=@Remito,FechaRemito=@FechaRemito," +
                "EstadoRemito=@EstadoRemito,CantidadLineas=@Lineas,NumeroEntrega=@Entrega,FechaOl=@FechaOl," +
                "SucursalDestino=@Sucursal,FechaEntrega=@FechaEntrega,EstadoGuia=@EstadoGuia," +
                "Observaciones=@Observaciones,FechaActualizacion=SYSDATETIME()";
            string sql = id.HasValue
                ? "UPDATE dbo.Pedidos SET " + columnas + " WHERE Id=@Id"
                : "INSERT dbo.Pedidos (CicloId,NumeroPedidoMulti,CicloApmId,NumeroInterno,Fecha,ClienteCodigo," +
                  "Fantasia,Direccion,Localidad,CodigoPostal,Provincia,FechaPedido,PedidoNumero,Remito,FechaRemito," +
                  "EstadoRemito,CantidadLineas,NumeroEntrega,FechaOl,SucursalDestino,FechaEntrega,EstadoGuia,Observaciones) " +
                  "VALUES (@CicloId,@Numero,@CicloApmId,@NumeroInterno,@Fecha,@Cliente,@Fantasia,@Direccion,@Localidad," +
                  "@CP,@Provincia,@FechaPedido,@PedidoNumero,@Remito,@FechaRemito,@EstadoRemito,@Lineas,@Entrega,@FechaOl," +
                  "@Sucursal,@FechaEntrega,@EstadoGuia,@Observaciones); SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (SqlCommand cmd = new SqlCommand(sql, c, t))
            {
                cmd.Parameters.Add("@CicloId", SqlDbType.Int).Value = p.CicloId;
                cmd.Parameters.Add("@Numero", SqlDbType.NVarChar, 30).Value = p.NumeroPedidoMulti;
                cmd.Parameters.Add("@CicloApmId", SqlDbType.Int).Value = p.CicloApmId;
                Texto(cmd, "@NumeroInterno", 30, p.NumeroInterno); Fecha(cmd, "@Fecha", p.Fecha);
                Texto(cmd, "@Cliente", 30, p.ClienteCodigo); Texto(cmd, "@Fantasia", 200, p.Fantasia);
                Texto(cmd, "@Direccion", 250, p.Direccion); Texto(cmd, "@Localidad", 150, p.Localidad);
                Texto(cmd, "@CP", 10, p.CodigoPostal); Texto(cmd, "@Provincia", 100, p.Provincia);
                Fecha(cmd, "@FechaPedido", p.FechaPedido); Texto(cmd, "@PedidoNumero", 30, p.PedidoNumero);
                Texto(cmd, "@Remito", 50, p.NumeroRemito); Fecha(cmd, "@FechaRemito", p.FechaRemito);
                Texto(cmd, "@EstadoRemito", 20, p.EstadoRemito);
                cmd.Parameters.Add("@Lineas", SqlDbType.Int).Value = (object)p.CantidadLineas ?? DBNull.Value;
                Texto(cmd, "@Entrega", 50, p.NumeroEntrega); Fecha(cmd, "@FechaOl", p.FechaOl);
                Texto(cmd, "@Sucursal", 50, p.SucursalDestino); Fecha(cmd, "@FechaEntrega", p.FechaEntrega);
                Texto(cmd, "@EstadoGuia", 20, p.EstadoGuia); Texto(cmd, "@Observaciones", 500, p.Observaciones);
                if (id.HasValue) { cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id.Value; cmd.ExecuteNonQuery(); return id.Value; }
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static void ReemplazarDetalles(int pedidoId, IList<PedidoDetalle> detalles, SqlConnection c, SqlTransaction t)
        {
            using (SqlCommand borrar = new SqlCommand("DELETE dbo.PedidoDetalles WHERE PedidoId=@Id", c, t))
            { borrar.Parameters.Add("@Id", SqlDbType.Int).Value = pedidoId; borrar.ExecuteNonQuery(); }
            foreach (PedidoDetalle d in detalles)
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT dbo.PedidoDetalles(PedidoId,Cantidad,Peso,Descripcion) VALUES(@Id,@Cantidad,@Peso,@Descripcion)", c, t))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = pedidoId;
                    cmd.Parameters.Add("@Cantidad", SqlDbType.Decimal).Value = (object)d.Cantidad ?? DBNull.Value;
                    cmd.Parameters.Add("@Peso", SqlDbType.Decimal).Value = (object)d.Peso ?? DBNull.Value;
                    Texto(cmd, "@Descripcion", 250, d.Descripcion); cmd.ExecuteNonQuery();
                }
        }

        private static void RegistrarImportacion(int cicloId, string nombre, string hash, int filas, int pedidos, string usuario, SqlConnection c, SqlTransaction t)
        {
            const string consulta = @"
                IF COL_LENGTH(N'dbo.Importaciones', N'Usuario') IS NULL
                    INSERT dbo.Importaciones(CicloId,NombreArchivo,HashSha256,FilasProcesadas,PedidosProcesados,Estado)
                    VALUES(@Ciclo,@Nombre,@Hash,@Filas,@Pedidos,'Completada');
                ELSE
                    EXEC sp_executesql
                        N'INSERT dbo.Importaciones(CicloId,NombreArchivo,HashSha256,FilasProcesadas,PedidosProcesados,Usuario,Estado)
                          VALUES(@Ciclo,@Nombre,@Hash,@Filas,@Pedidos,@Usuario,N''Completada'')',
                        N'@Ciclo INT,@Nombre NVARCHAR(260),@Hash CHAR(64),@Filas INT,@Pedidos INT,@Usuario NVARCHAR(150)',
                        @Ciclo=@Ciclo,@Nombre=@Nombre,@Hash=@Hash,@Filas=@Filas,@Pedidos=@Pedidos,@Usuario=@Usuario;";
            using (SqlCommand cmd = new SqlCommand(consulta, c, t))
            {
                cmd.Parameters.Add("@Ciclo", SqlDbType.Int).Value = cicloId;
                cmd.Parameters.Add("@Nombre", SqlDbType.NVarChar, 260).Value = nombre;
                cmd.Parameters.Add("@Hash", SqlDbType.Char, 64).Value = hash;
                cmd.Parameters.Add("@Filas", SqlDbType.Int).Value = filas;
                cmd.Parameters.Add("@Pedidos", SqlDbType.Int).Value = pedidos;
                cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 150).Value = string.IsNullOrWhiteSpace(usuario) ? "Usuario local" : usuario;
                cmd.ExecuteNonQuery();
            }
        }

        private static void Texto(SqlCommand cmd, string nombre, int longitud, string valor)
        { cmd.Parameters.Add(nombre, SqlDbType.NVarChar, longitud).Value = string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim(); }
        private static void Fecha(SqlCommand cmd, string nombre, DateTime? valor)
        { cmd.Parameters.Add(nombre, SqlDbType.DateTime).Value = valor.HasValue ? (object)valor.Value : DBNull.Value; }
    }
}
