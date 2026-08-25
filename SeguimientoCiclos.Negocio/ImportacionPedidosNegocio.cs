using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NPOI.SS.UserModel;
using SeguimientoCiclos.Datos;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Negocio
{
    public class ImportacionPedidosNegocio
    {
        private readonly PedidoDatos pedidoDatos = new PedidoDatos();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();

        public ResultadoImportacion Procesar(
            int cicloId,
            int programaId,
            string nombreArchivo,
            Stream archivo,
            string usuario)
        {
            if (cicloId <= 0) throw new ArgumentException("Debe seleccionar un ciclo.");
            cicloNegocio.ValidarParaImportacion(cicloId, programaId);
            if (archivo == null || !archivo.CanRead) throw new ArgumentException("El archivo no se puede leer.");

            string hash;
            archivo.Position = 0;
            using (SHA256 sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(archivo)).Replace("-", string.Empty);

            archivo.Position = 0;
            int filas;
            IList<Pedido> pedidos = Leer(archivo, out filas);
            if (pedidos.Count == 0) throw new InvalidOperationException("El archivo no contiene pedidos.");
            VincularPedidosConPadron(cicloId, pedidos);
            ValidarApmsConfigurados(cicloId, pedidos);
            return pedidoDatos.GuardarImportacion(
                cicloId,
                nombreArchivo,
                hash,
                pedidos,
                filas,
                reemplazarPedidosAnteriores: true,
                usuario: usuario);
        }

        public ResultadoImportacion ProcesarAustral(
            int cicloId,
            int programaId,
            string nombreArchivo,
            Stream archivo,
            string usuario)
        {
            if (cicloId <= 0) throw new ArgumentException("Debe seleccionar un ciclo.");
            cicloNegocio.ValidarParaImportacion(cicloId, programaId);
            if (archivo == null || !archivo.CanRead)
                throw new ArgumentException("El archivo no se puede leer.");

            string hash;
            archivo.Position = 0;
            using (SHA256 sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(archivo)).Replace("-", string.Empty);

            archivo.Position = 0;
            int filas;
            IList<Pedido> pedidos = LeerAustral(archivo, out filas);
            VincularPedidosConPadron(cicloId, pedidos);
            ValidarApmsConfigurados(cicloId, pedidos);
            ResultadoImportacion resultado = pedidoDatos.GuardarImportacion(
                cicloId,
                nombreArchivo,
                hash,
                pedidos,
                filas,
                reemplazarPedidosAnteriores: true,
                usuario: usuario);
            resultado.PedidosFueraPlanificacion = 0;
            return resultado;
        }

        private void VincularPedidosConPadron(
            int cicloId,
            IEnumerable<Pedido> pedidos)
        {
            IDictionary<string, string> padron =
                pedidoDatos.ListarClientesYFantasiasDelCiclo(cicloId);
            ISet<string> clientesPlanificados = new HashSet<string>(
                padron.Keys, StringComparer.OrdinalIgnoreCase);
            IDictionary<string, string> clientesPorFantasia =
                CrearIndiceClientesPorFantasia(padron);

            foreach (Pedido pedido in pedidos)
            {
                string codigo = (pedido.ClienteCodigo ?? string.Empty).Trim();
                string fantasiaDelCodigo;
                if (clientesPlanificados.Contains(codigo) &&
                    padron.TryGetValue(codigo, out fantasiaDelCodigo) &&
                    (string.IsNullOrWhiteSpace(pedido.Fantasia) ||
                     ClaveFantasiaAustral(pedido.Fantasia) ==
                     ClaveFantasiaAustral(fantasiaDelCodigo)))
                    continue;

                string clientePlanificado;
                if (clientesPorFantasia.TryGetValue(
                    ClaveFantasiaAustral(pedido.Fantasia),
                    out clientePlanificado))
                {
                    // Algunas bajadas pueden traer un código distinto al de
                    // la planificación. Si el nombre identifica un APM de
                    // forma única, se conserva el código del ciclo.
                    pedido.ClienteCodigo = clientePlanificado;
                }
            }
        }

        private void ValidarApmsConfigurados(int cicloId, IEnumerable<Pedido> pedidos)
        {
            IDictionary<string, string> padron =
                pedidoDatos.ListarClientesYFantasiasDelCiclo(cicloId);
            string[] faltantes = pedidos
                .Where(x => !CoincideConPadron(x, padron))
                .Select(DescripcionApm)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToArray();
            if (faltantes.Length > 0)
                throw new InvalidOperationException(
                    "La receta contiene APM que no pertenecen a la planificación del ciclo: " +
                    string.Join(", ", faltantes) +
                    ". Agréguelos primero en Planificación y luego vuelva a cargar el archivo.");
        }

        private static bool CoincideConPadron(
            Pedido pedido,
            IDictionary<string, string> padron)
        {
            string codigo = (pedido.ClienteCodigo ?? string.Empty).Trim();
            string fantasiaPlanificada;
            if (!padron.TryGetValue(codigo, out fantasiaPlanificada))
                return false;

            // El código identifica al APM. Si la receta además informa una
            // fantasía, debe corresponder a la que fue cargada en ese ciclo;
            // así no se incorpora un APM nuevo por error bajo un código usado.
            if (string.IsNullOrWhiteSpace(pedido.Fantasia) ||
                string.IsNullOrWhiteSpace(fantasiaPlanificada))
                return true;

            return ClaveFantasiaAustral(pedido.Fantasia) ==
                   ClaveFantasiaAustral(fantasiaPlanificada);
        }

        private static string DescripcionApm(Pedido pedido)
        {
            string fantasia = (pedido.Fantasia ?? string.Empty).Trim();
            string codigo = (pedido.ClienteCodigo ?? string.Empty).Trim();
            return fantasia.Length == 0 ? codigo : fantasia + " (" + codigo + ")";
        }

        private static IDictionary<string, string> CrearIndiceClientesPorFantasia(
            IDictionary<string, string> padron)
        {
            return padron
                .Select(x => new
                {
                    Cliente = x.Key,
                    Clave = ClaveFantasiaAustral(x.Value)
                })
                .Where(x => x.Cliente.Length > 0 && x.Clave.Length > 0)
                .GroupBy(x => x.Clave, StringComparer.OrdinalIgnoreCase)
                // El nombre es respaldo únicamente si identifica a un APM.
                .Where(x => x.Count() == 1)
                .ToDictionary(
                    x => x.Key,
                    x => x.First().Cliente,
                    StringComparer.OrdinalIgnoreCase);
        }

        public System.Data.DataTable ListarSeguimiento(
            int cicloId,
            int? diaPlanificado,
            string filtroRemito,
            string filtroEntrega,
            string numeroPedido,
            string numeroGuia,
            string filtroGuiaGestionada)
        {
            if (cicloId <= 0)
            {
                throw new ArgumentException("El ciclo seleccionado no es válido.");
            }

            if (diaPlanificado.HasValue &&
                (diaPlanificado.Value < 1 || diaPlanificado.Value > 31))
            {
                throw new ArgumentException("El día planificado no es válido.");
            }

            return pedidoDatos.ListarSeguimiento(
                cicloId,
                diaPlanificado,
                filtroRemito,
                filtroEntrega,
                numeroPedido,
                numeroGuia,
                filtroGuiaGestionada);
        }

        public int ObtenerUltimoCicloConPedidos(int programaId)
        {
            return programaId <= 0
                ? 0
                : pedidoDatos.ObtenerUltimoCicloConPedidos(programaId);
        }

        public System.Data.DataTable ListarDiasPlanificados(int cicloId)
        {
            if (cicloId <= 0)
            {
                return new System.Data.DataTable();
            }

            return pedidoDatos.ListarDiasPlanificados(cicloId);
        }

        public DateTime? ObtenerFinPlanificacion(int cicloId)
        {
            return cicloId <= 0
                ? (DateTime?)null
                : pedidoDatos.ObtenerFinPlanificacion(cicloId);
        }

        public System.Data.DataTable ObtenerUltimaImportacionRecetas(int cicloId)
        {
            return cicloId <= 0 ? new System.Data.DataTable() : pedidoDatos.ObtenerUltimaImportacionRecetas(cicloId);
        }

        public void RegistrarImportacionPlanificacion(int cicloId, string nombreArchivo, int filas, string usuario)
        {
            pedidoDatos.RegistrarImportacionPlanificacion(cicloId, nombreArchivo, filas, usuario);
        }

        public void Replanificar(
            int cicloId,
            string usuario,
            int diasPlanificacion,
            bool conservarCambiosManuales)
        {
            if (cicloId <= 0)
            {
                throw new ArgumentException("Debe seleccionar un ciclo.");
            }

            pedidoDatos.Replanificar(cicloId, usuario, diasPlanificacion,
                conservarCambiosManuales);
        }

        private static IList<Pedido> Leer(Stream archivo, out int filasProcesadas)
        {
            if (EsTablaHtml(archivo))
                return LeerTablaHtml(archivo, out filasProcesadas);

            IWorkbook libro = WorkbookFactory.Create(archivo);
            try
            {
                ISheet hoja = libro.GetSheetAt(0);
                DataFormatter formato = new DataFormatter();
                IRow encabezado = hoja.GetRow(hoja.FirstRowNum);
                ValidarEncabezados(encabezado, formato);

                IDictionary<string, Pedido> agrupados =
                    new Dictionary<string, Pedido>(StringComparer.OrdinalIgnoreCase);
                filasProcesadas = 0;
                for (int i = hoja.FirstRowNum + 1; i <= hoja.LastRowNum; i++)
                {
                    IRow fila = hoja.GetRow(i);
                    if (fila == null) continue;
                    string numero = NormalizarNumeroPedido(Texto(fila, 0, formato));
                    if (string.IsNullOrWhiteSpace(numero))
                    {
                        if (FilaVacia(fila, formato)) continue;
                        throw new InvalidOperationException(
                            "La fila " + (i + 1) + " no tiene NroPed.");
                    }
                    filasProcesadas++;
                    if (filasProcesadas > 10000)
                        throw new InvalidOperationException("El archivo supera el máximo de 10.000 filas.");

                    string cliente = Texto(fila, 3, formato);
                    if (string.IsNullOrWhiteSpace(cliente))
                        throw new InvalidOperationException(
                            "La fila " + (i + 1) + " no tiene Cliente.");

                    Pedido pedido;
                    string clavePedido = ClavePedidoCliente(numero, cliente);
                    if (!agrupados.TryGetValue(clavePedido, out pedido))
                    {
                        pedido = new Pedido { NumeroPedidoMulti = numero };
                        agrupados.Add(clavePedido, pedido);
                    }

                    pedido.NumeroInterno = Elegir(pedido.NumeroInterno, Texto(fila, 1, formato));
                    pedido.Fecha = Fecha(fila, 2, formato, i, "Fecha") ?? pedido.Fecha;
                    pedido.ClienteCodigo = Elegir(pedido.ClienteCodigo, cliente);
                    pedido.Fantasia = Elegir(pedido.Fantasia, Texto(fila, 4, formato));
                    pedido.Direccion = Elegir(pedido.Direccion, Texto(fila, 5, formato));
                    pedido.Localidad = Elegir(pedido.Localidad, Texto(fila, 6, formato));
                    pedido.CodigoPostal = Elegir(pedido.CodigoPostal, Texto(fila, 7, formato));
                    pedido.Provincia = Elegir(pedido.Provincia, Texto(fila, 8, formato));
                    pedido.FechaPedido = Fecha(fila, 9, formato, i, "Fecha Ped") ?? pedido.FechaPedido;
                    pedido.PedidoNumero = Elegir(pedido.PedidoNumero, Texto(fila, 10, formato));
                    pedido.NumeroRemito = Elegir(pedido.NumeroRemito, Texto(fila, 11, formato));
                    pedido.FechaRemito = Fecha(fila, 12, formato, i, "Fecha Rem") ?? pedido.FechaRemito;
                    pedido.EstadoRemito = Elegir(pedido.EstadoRemito, Texto(fila, 13, formato));
                    pedido.CantidadLineas = Entero(fila, 14, formato, i, "Cant. Lineas") ?? pedido.CantidadLineas;
                    pedido.NumeroEntrega = Elegir(pedido.NumeroEntrega, Texto(fila, 15, formato));
                    pedido.FechaOl = Fecha(fila, 16, formato, i, "Fecha_OL") ?? pedido.FechaOl;
                    pedido.SucursalDestino = Elegir(pedido.SucursalDestino, Texto(fila, 17, formato));
                    pedido.FechaEntrega = Fecha(fila, 18, formato, i, "FechaEntrega") ?? pedido.FechaEntrega;
                    pedido.EstadoGuia = Elegir(pedido.EstadoGuia, Texto(fila, 19, formato));
                    pedido.Observaciones = Elegir(pedido.Observaciones, Texto(fila, 23, formato));

                    decimal? cantidad = Decimal(fila, 20, formato, i, "Cant");
                    decimal? peso = Decimal(fila, 21, formato, i, "Peso");
                    string descripcion = Texto(fila, 22, formato);
                    if (cantidad.HasValue || peso.HasValue || !string.IsNullOrWhiteSpace(descripcion))
                        pedido.Detalles.Add(new PedidoDetalle
                        {
                            Cantidad = cantidad,
                            Peso = peso,
                            Descripcion = descripcion
                        });
                }
                return agrupados.Values.ToList();
            }
            finally { libro.Close(); }
        }

        private static IList<Pedido> LeerAustral(
            Stream archivo,
            out int filasProcesadas)
        {
            // La descarga actual de Austral conserva la extensión .xls, pero
            // se entrega como una tabla HTML. Se procesa con el lector de
            // tablas para respetar sus encabezados y no interpretarla como CSV.
            if (EsTablaHtml(archivo))
                return LeerTablaHtml(archivo, out filasProcesadas);

            IDictionary<string, Pedido> agrupados =
                new Dictionary<string, Pedido>(StringComparer.OrdinalIgnoreCase);
            filasProcesadas = 0;

            using (StreamReader lector = new StreamReader(
                archivo, Encoding.GetEncoding(1252), true, 4096, true))
            {
                string encabezadoTexto = lector.ReadLine();
                if (encabezadoTexto == null)
                    throw new InvalidOperationException("El archivo Austral esta vacio.");

                string[] encabezados = SepararLinea(encabezadoTexto);
                IDictionary<string, int> columnas = MapearColumnasAustral(encabezados);
                string linea;
                int filaExcel = 1;

                while ((linea = lector.ReadLine()) != null)
                {
                    filaExcel++;
                    if (string.IsNullOrWhiteSpace(linea)) continue;
                    string[] valores = SepararLinea(linea);
                    if (valores.All(string.IsNullOrWhiteSpace)) continue;
                    if (valores.Length < encabezados.Length)
                        Array.Resize(ref valores, encabezados.Length);

                    string numero = NormalizarNumeroPedido(
                        Valor(valores, columnas["NROPED"]));
                    if (string.IsNullOrWhiteSpace(numero))
                        throw new InvalidOperationException(
                            "La fila " + filaExcel + " no tiene NROPED.");

                    filasProcesadas++;
                    if (filasProcesadas > 10000)
                        throw new InvalidOperationException(
                            "El archivo supera el maximo de 10.000 filas.");

                    string cliente = Valor(valores, columnas["CLIENTE"]);
                    if (string.IsNullOrWhiteSpace(cliente))
                        throw new InvalidOperationException(
                            "La fila " + filaExcel + " no tiene CLIENTE.");

                    Pedido pedido;
                    string clavePedido = ClavePedidoCliente(numero, cliente);
                    if (!agrupados.TryGetValue(clavePedido, out pedido))
                    {
                        pedido = new Pedido { NumeroPedidoMulti = numero };
                        agrupados.Add(clavePedido, pedido);
                    }

                    pedido.NumeroInterno = Elegir(
                        pedido.NumeroInterno, Valor(valores, Indice(columnas, "NROINT")));
                    pedido.Fecha =
                        FechaAustral(Valor(valores, Indice(columnas, "FECHA")), filaExcel, "FECHA") ??
                        pedido.Fecha;
                    pedido.ClienteCodigo = Elegir(pedido.ClienteCodigo, cliente);
                    pedido.Fantasia = Elegir(
                        pedido.Fantasia, Valor(valores, Indice(columnas, "FANTASIA")));
                    pedido.PedidoNumero =
                        Elegir(pedido.PedidoNumero, Valor(valores, Indice(columnas, "PEDIDO")));
                    pedido.FechaPedido =
                        FechaAustral(Valor(valores, Indice(columnas, "FCH_PED")), filaExcel, "FCH_PED") ??
                        pedido.FechaPedido;
                    pedido.NumeroRemito =
                        Elegir(pedido.NumeroRemito, Valor(valores, Indice(columnas, "REMITO")));
                    pedido.FechaRemito =
                        FechaAustral(Valor(valores, Indice(columnas, "FCH_REM")), filaExcel, "FCH_REM") ??
                        pedido.FechaRemito;
                    pedido.EstadoRemito =
                        Elegir(pedido.EstadoRemito, Valor(valores, Indice(columnas, "ESTADO")));
                    pedido.SucursalDestino =
                        Elegir(pedido.SucursalDestino, Valor(valores, Indice(columnas, "SUCURSAL")));
                    pedido.FechaEntrega =
                        FechaAustral(Valor(valores, Indice(columnas, "FCHENTREM")), filaExcel, "FCHENTREM") ??
                        pedido.FechaEntrega;

                    decimal? cantidad = DecimalAustral(
                        Valor(valores, Indice(columnas, "CANTIDAD1")), filaExcel, "CANTIDAD1");
                    string articulo = Valor(valores, Indice(columnas, "ARTICULO1"));
                    string descripcion = Valor(valores, Indice(columnas, "DESCRIP1"));
                    if (!string.IsNullOrWhiteSpace(articulo))
                        descripcion = string.IsNullOrWhiteSpace(descripcion)
                            ? articulo
                            : articulo + " - " + descripcion;

                    pedido.Detalles.Add(new PedidoDetalle
                    {
                        Cantidad = cantidad,
                        Descripcion = descripcion
                    });
                }
            }

            foreach (Pedido pedido in agrupados.Values)
                pedido.CantidadLineas = pedido.Detalles.Count;
            return agrupados.Values.ToList();
        }

        private static bool EsTablaHtml(Stream archivo)
        {
            archivo.Position = 0;
            using (StreamReader lector = new StreamReader(
                archivo, Encoding.GetEncoding(1252), true, 1024, true))
            {
                char[] buffer = new char[512];
                int cantidad = lector.Read(buffer, 0, buffer.Length);
                string inicio = new string(buffer, 0, cantidad)
                    .TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                archivo.Position = 0;
                return inicio.StartsWith(
                           "<TABLE",
                           StringComparison.OrdinalIgnoreCase) &&
                       inicio.IndexOf(
                           "<TR",
                           StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        private static IList<Pedido> LeerTablaHtml(
            Stream archivo,
            out int filasProcesadas)
        {
            string html;
            archivo.Position = 0;
            using (StreamReader lector = new StreamReader(
                archivo, Encoding.GetEncoding(1252), true, 4096, true))
                html = lector.ReadToEnd();

            MatchCollection filas = Regex.Matches(
                html, @"<TR\b[^>]*>(.*?)</TR>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (filas.Count == 0)
                throw new InvalidOperationException(
                    "El archivo no contiene una tabla de pedidos.");

            string[] encabezados = LeerCeldasHtml(filas[0].Groups[1].Value);
            ValidarEncabezadosHtml(encabezados);

            IDictionary<string, Pedido> agrupados =
                new Dictionary<string, Pedido>(StringComparer.OrdinalIgnoreCase);
            filasProcesadas = 0;
            for (int i = 1; i < filas.Count; i++)
            {
                string[] valores = LeerCeldasHtml(filas[i].Groups[1].Value);
                if (valores.All(string.IsNullOrWhiteSpace)) continue;

                string numero = NormalizarNumeroPedido(Valor(valores, 0));
                if (string.IsNullOrWhiteSpace(numero))
                    throw new InvalidOperationException(
                        "La fila " + (i + 1) + " no tiene NroPed.");

                filasProcesadas++;
                if (filasProcesadas > 10000)
                    throw new InvalidOperationException(
                        "El archivo supera el maximo de 10.000 filas.");

                string cliente = Valor(valores, 3);
                if (string.IsNullOrWhiteSpace(cliente))
                    throw new InvalidOperationException(
                        "La fila " + (i + 1) + " no tiene Cliente.");

                Pedido pedido;
                string clavePedido = ClavePedidoCliente(numero, cliente);
                if (!agrupados.TryGetValue(clavePedido, out pedido))
                {
                    pedido = new Pedido { NumeroPedidoMulti = numero };
                    agrupados.Add(clavePedido, pedido);
                }

                pedido.NumeroInterno = Elegir(pedido.NumeroInterno, Valor(valores, 1));
                pedido.Fecha = FechaAustral(Valor(valores, 2), i + 1, "Fecha") ?? pedido.Fecha;
                pedido.ClienteCodigo = Elegir(pedido.ClienteCodigo, cliente);
                pedido.Fantasia = Elegir(pedido.Fantasia, Valor(valores, 4));
                pedido.Direccion = Elegir(pedido.Direccion, Valor(valores, 5));
                pedido.Localidad = Elegir(pedido.Localidad, Valor(valores, 6));
                pedido.CodigoPostal = Elegir(pedido.CodigoPostal, Valor(valores, 7));
                pedido.Provincia = Elegir(pedido.Provincia, Valor(valores, 8));
                pedido.FechaPedido = FechaAustral(Valor(valores, 9), i + 1, "Fecha Ped") ?? pedido.FechaPedido;
                pedido.PedidoNumero = Elegir(pedido.PedidoNumero, Valor(valores, 10));
                pedido.NumeroRemito = Elegir(pedido.NumeroRemito, Valor(valores, 11));
                pedido.FechaRemito = FechaAustral(Valor(valores, 12), i + 1, "Fecha Rem") ?? pedido.FechaRemito;
                pedido.EstadoRemito = Elegir(pedido.EstadoRemito, Valor(valores, 13));
                decimal? lineas = DecimalAustral(Valor(valores, 14), i + 1, "Cant. Lineas");
                if (lineas.HasValue) pedido.CantidadLineas = Convert.ToInt32(lineas.Value);
                pedido.NumeroEntrega = Elegir(pedido.NumeroEntrega, Valor(valores, 15));
                pedido.FechaOl = FechaAustral(Valor(valores, 16), i + 1, "Fecha_OL") ?? pedido.FechaOl;
                pedido.SucursalDestino = Elegir(pedido.SucursalDestino, Valor(valores, 17));
                pedido.FechaEntrega = FechaAustral(Valor(valores, 18), i + 1, "FechaEntrega") ?? pedido.FechaEntrega;
                pedido.EstadoGuia = Elegir(pedido.EstadoGuia, Valor(valores, 19));
                pedido.Observaciones = Elegir(pedido.Observaciones, Valor(valores, 23));

                decimal? cantidad = DecimalAustral(Valor(valores, 20), i + 1, "Cant");
                decimal? peso = DecimalAustral(Valor(valores, 21), i + 1, "Peso");
                string descripcion = Valor(valores, 22);
                if (cantidad.HasValue || peso.HasValue || !string.IsNullOrWhiteSpace(descripcion))
                    pedido.Detalles.Add(new PedidoDetalle
                    {
                        Cantidad = cantidad,
                        Peso = peso,
                        Descripcion = descripcion
                    });
            }

            return agrupados.Values.ToList();
        }

        private static string[] LeerCeldasHtml(string contenidoFila)
        {
            MatchCollection celdas = Regex.Matches(
                contenidoFila, @"<T[DH]\b[^>]*>(.*?)</T[DH]>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return celdas.Cast<Match>()
                .Select(x => System.Net.WebUtility.HtmlDecode(
                    Regex.Replace(
                        x.Groups[1].Value,
                        @"<[^>]+>",
                        string.Empty,
                        RegexOptions.Singleline)).Trim())
                .ToArray();
        }

        private static void ValidarEncabezadosHtml(string[] encabezados)
        {
            string[] esperados =
            {
                "NroPed", "NroInt", "Fecha", "Cliente", "Fantasia", "Direccion",
                "Localidad", "CodPost", "Provincia", "Fecha Ped", "Pedido", "Remito",
                "Fecha Rem", "EstadoRem", "Cant. Lineas", "Nro Entrega", "Fecha_OL",
                "SucDest", "FechaEntrega", "EstadoGuia", "Cant", "Peso", "Descrip", "Obsent"
            };
            for (int i = 0; i < esperados.Length; i++)
                if (encabezados.Length <= i ||
                    !Valor(encabezados, i).Equals(
                        esperados[i], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        "Falta la columna obligatoria '" + esperados[i] +
                        "' en la posicion " + (i + 1) + ".");
        }

        private static string[] SepararLinea(string linea)
        {
            IList<string> valores = new List<string>();
            StringBuilder actual = new StringBuilder();
            bool entreComillas = false;
            for (int i = 0; i < linea.Length; i++)
            {
                char caracter = linea[i];
                if (caracter == '"')
                {
                    if (entreComillas && i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        actual.Append('"');
                        i++;
                    }
                    else entreComillas = !entreComillas;
                }
                else if (caracter == ';' && !entreComillas)
                {
                    valores.Add(actual.ToString().Trim());
                    actual.Clear();
                }
                else actual.Append(caracter);
            }
            valores.Add(actual.ToString().Trim());
            return valores.ToArray();
        }

        private static IDictionary<string, int> MapearColumnasAustral(
            string[] encabezados)
        {
            IDictionary<string, int> columnas = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);
            for (int indice = 0; indice < encabezados.Length; indice++)
            {
                string nombre = NormalizarEncabezado(Valor(encabezados, indice));
                if (nombre.Length > 0 && !columnas.ContainsKey(nombre))
                    columnas.Add(nombre, indice);
            }

            // La descarga directa de Austral es un CSV con extensión .xls.
            // Algunas descargas agregan caracteres invisibles a la cabecera y
            // hacen que el nombre no coincida, aunque el diseño sea el mismo.
            // NROPED y CLIENTE ocupan siempre las posiciones 1 y 5 de ese
            // formato, por lo que usamos ese respaldo sin rechazar la bajada.
            if (!columnas.ContainsKey("NROPED") && encabezados.Length > 0)
                columnas["NROPED"] = 0;
            if (!columnas.ContainsKey("CLIENTE") && encabezados.Length > 4)
                columnas["CLIENTE"] = 4;

            if (!columnas.ContainsKey("NROPED") ||
                !columnas.ContainsKey("CLIENTE"))
                throw new InvalidOperationException(
                    "La bajada Austral no tiene el formato de recetas esperado.");

            return columnas;
        }

        private static int Indice(IDictionary<string, int> columnas, string nombre)
        {
            int indice;
            return columnas.TryGetValue(nombre, out indice) ? indice : -1;
        }

        private static string NormalizarEncabezado(string valor)
        {
            return (valor ?? string.Empty)
                .TrimStart('\uFEFF')
                .Trim()
                .Trim('"')
                .Replace(" ", string.Empty)
                .Replace("_", string.Empty)
                .ToUpperInvariant();
        }

        private static string ClaveFantasiaAustral(string valor)
        {
            string sinAcentos = new string((valor ?? string.Empty)
                .Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) !=
                    UnicodeCategory.NonSpacingMark)
                .ToArray());
            return string.Join(" ", Regex.Matches(
                    sinAcentos.ToUpperInvariant(), @"[A-Z0-9]+")
                .Cast<Match>()
                .Select(x => x.Value)
                .Distinct()
                .OrderBy(x => x));
        }

        private static string Valor(string[] valores, int indice)
        {
            return valores != null && indice >= 0 && indice < valores.Length
                ? (valores[indice] ?? string.Empty).Trim().TrimStart('\uFEFF').Trim('"')
                : string.Empty;
        }

        private static string NormalizarNumeroPedido(string valor)
        {
            string numero = (valor ?? string.Empty).Trim();
            if (!Regex.IsMatch(numero, @"^\d+$")) return numero;

            numero = numero.TrimStart('0');
            return numero.Length == 0 ? "0" : numero;
        }

        private static string ClavePedidoCliente(string numeroPedido, string cliente)
        {
            return NormalizarNumeroPedido(numeroPedido) + "|" +
                   (cliente ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static DateTime? FechaAustral(
            string texto,
            int fila,
            string nombre)
        {
            texto = (texto ?? string.Empty).Trim();
            if (texto.Length == 0 || texto == "0" ||
                texto.All(c => c == '-' || c == ':' || char.IsWhiteSpace(c)))
                return null;

            DateTime fecha;
            string[] formatos =
            {
                "dd-MM-yyyy", "dd-MM-yyyy HH:mm:ss", "dd/MM/yyyy",
                "dd/MM/yyyy HH:mm:ss", "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss"
            };
            if (DateTime.TryParseExact(
                    texto, formatos, CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces, out fecha) ||
                DateTime.TryParse(
                    texto, CultureInfo.GetCultureInfo("es-AR"),
                    DateTimeStyles.AllowWhiteSpaces, out fecha))
                return fecha;
            throw new InvalidOperationException(
                "La fila " + fila + " tiene " + nombre + " invalida.");
        }

        private static decimal? DecimalAustral(
            string texto,
            int fila,
            string nombre)
        {
            texto = (texto ?? string.Empty).Trim();
            if (texto.Length == 0) return null;
            decimal valor;
            if (decimal.TryParse(
                    texto, NumberStyles.Any,
                    CultureInfo.GetCultureInfo("es-AR"), out valor) ||
                decimal.TryParse(
                    texto, NumberStyles.Any,
                    CultureInfo.InvariantCulture, out valor))
                return valor;
            throw new InvalidOperationException(
                "La fila " + fila + " tiene " + nombre + " invalida.");
        }

        private static string Texto(IRow fila, int columna, DataFormatter formato)
        {
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            return celda == null ? string.Empty : formato.FormatCellValue(celda).Trim();
        }
        private static DateTime? Fecha(
            IRow fila, int columna, DataFormatter formato, int filaExcel, string nombre)
        {
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            if (celda == null) return null;
            if (celda.CellType == CellType.Numeric)
            {
                // Multi utiliza 0/1 como indicadores en algunas columnas de fecha.
                if (celda.NumericCellValue < 20000) return null;
                return celda.DateCellValue;
            }
            string texto = formato.FormatCellValue(celda).Trim();
            if (texto.Length == 0 || texto == "0" || texto == "1") return null;
            DateTime valor;
            if (DateTime.TryParse(
                texto, CultureInfo.GetCultureInfo("es-AR"), DateTimeStyles.None, out valor))
                return valor;
            throw new InvalidOperationException(
                "La fila " + (filaExcel + 1) + " tiene " + nombre + " inválida.");
        }
        private static decimal? Decimal(
            IRow fila, int columna, DataFormatter formato, int filaExcel, string nombre)
        {
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            if (celda == null) return null;
            if (celda.CellType == CellType.Numeric) return Convert.ToDecimal(celda.NumericCellValue);
            decimal valor;
            string texto = formato.FormatCellValue(celda).Trim();
            if (texto.Length == 0) return null;
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.CurrentCulture, out valor) ||
                decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out valor))
                return valor;
            throw new InvalidOperationException(
                "La fila " + (filaExcel + 1) + " tiene " + nombre + " inválido.");
        }
        private static int? Entero(
            IRow fila, int columna, DataFormatter formato, int filaExcel, string nombre)
        {
            decimal? valor = Decimal(fila, columna, formato, filaExcel, nombre);
            if (!valor.HasValue) return null;
            if (valor.Value != Math.Truncate(valor.Value))
                throw new InvalidOperationException(
                    "La fila " + (filaExcel + 1) + " tiene " + nombre + " inválido.");
            return Convert.ToInt32(valor.Value);
        }
        private static string Elegir(string actual, string nuevo)
        { return string.IsNullOrWhiteSpace(nuevo) ? actual : nuevo; }

        private static bool FilaVacia(IRow fila, DataFormatter formato)
        {
            for (int columna = 0; columna < 24; columna++)
                if (!string.IsNullOrWhiteSpace(Texto(fila, columna, formato))) return false;
            return true;
        }

        private static void ValidarEncabezados(IRow fila, DataFormatter formato)
        {
            string[] esperados =
            {
                "NroPed", "NroInt", "Fecha", "Cliente", "Fantasia", "Direccion",
                "Localidad", "CodPost", "Provincia", "Fecha Ped", "Pedido", "Remito",
                "Fecha Rem", "EstadoRem", "Cant. Lineas", "Nro Entrega", "Fecha_OL",
                "SucDest", "FechaEntrega", "EstadoGuia", "Cant", "Peso", "Descrip", "Obsent"
            };
            if (fila == null)
                throw new InvalidOperationException("El archivo no contiene encabezados.");
            for (int i = 0; i < esperados.Length; i++)
                if (!Texto(fila, i, formato).Equals(
                    esperados[i], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        "Falta la columna obligatoria '" + esperados[i] +
                        "' en la posición " + (i + 1) + ".");
        }
    }
}
