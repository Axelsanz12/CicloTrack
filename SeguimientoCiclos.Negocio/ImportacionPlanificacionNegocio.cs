using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NPOI.SS.UserModel;
using SeguimientoCiclos.Datos;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Negocio
{
    public class ImportacionPlanificacionNegocio
    {
        private readonly ApmDatos apmDatos;

        public ImportacionPlanificacionNegocio()
        {
            apmDatos = new ApmDatos();
        }

        public DataTable ListarConfiguracionCiclo(int cicloId, string filtroApm)
        {
            return cicloId <= 0 ? new DataTable() :
                apmDatos.ListarConfiguracionCiclo(cicloId, filtroApm);
        }

        public DataTable ListarAnalistasCiclo(int cicloId)
        {
            return cicloId <= 0 ? new DataTable() :
                apmDatos.ListarAnalistasCiclo(cicloId);
        }

        public void ActualizarConfiguracionCiclo(int cicloApmId, int cicloId,
            int slaHoras, string frecuencia, string analista, int prioridadManual,
            int? diaPlanificadoManual)
        {
            if (cicloApmId <= 0 || cicloId <= 0)
                throw new ArgumentException("El APM seleccionado no es válido.");
            if (slaHoras < 0 || slaHoras > 720)
                throw new ArgumentException("El SLA debe estar entre 0 y 720 horas.");
            if (prioridadManual < 0 || prioridadManual > 100)
                throw new ArgumentException("La prioridad debe estar entre 0 y 100.");
            if (diaPlanificadoManual.HasValue &&
                (diaPlanificadoManual.Value < 1 || diaPlanificadoManual.Value > 365))
                throw new ArgumentException("El día manual debe estar entre 1 y 365.");

            apmDatos.ActualizarConfiguracionCiclo(cicloApmId, cicloId, slaHoras,
                frecuencia, analista, prioridadManual, diaPlanificadoManual);
        }

        public void CrearApmEnCiclo(int programaId, int cicloId, Apm apm,
            int prioridadManual)
        {
            if (programaId <= 0 || cicloId <= 0 || apm == null ||
                string.IsNullOrWhiteSpace(apm.ClienteCodigo) ||
                string.IsNullOrWhiteSpace(apm.Fantasia))
                throw new ArgumentException("Código y nombre del APM son obligatorios.");
            if (apm.TiempoEntregaHoras < 0 || apm.TiempoEntregaHoras > 720)
                throw new ArgumentException("El SLA debe estar entre 0 y 720 horas.");
            if (prioridadManual < 0 || prioridadManual > 100)
                throw new ArgumentException("La prioridad debe estar entre 0 y 100.");

            apmDatos.CrearApmEnCiclo(programaId, cicloId, apm, prioridadManual);
        }

        public void EliminarApmDelCiclo(int cicloApmId, int cicloId)
        {
            if (cicloApmId <= 0 || cicloId <= 0)
                throw new ArgumentException("El APM seleccionado no es válido.");
            apmDatos.EliminarApmDelCiclo(cicloApmId, cicloId);
        }

        public int ActualizarBaseBetaDesdeExportacion(
            int programaId,
            int cicloId,
            Stream archivo)
        {
            if (programaId <= 0 || cicloId <= 0)
                throw new ArgumentException("Debe seleccionar un ciclo Beta.");
            if (archivo == null || !archivo.CanRead)
                throw new ArgumentException("El archivo no se puede leer.");

            IList<Apm> apms = LeerExportacionBeta(archivo);
            if (apms.Count == 0)
                throw new InvalidOperationException("El archivo no contiene APM para actualizar.");

            string clienteDuplicado = apms
                .GroupBy(x => x.ClienteCodigo, StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .FirstOrDefault();
            if (clienteDuplicado != null)
                throw new InvalidOperationException(
                    "El archivo contiene el código de cliente duplicado " + clienteDuplicado + ".");

            apmDatos.SincronizarBaseBetaYciclo(programaId, cicloId, apms);
            return apms.Count;
        }

        public int SincronizarBaseBetaPorCodigoPostal(
            IList<ActualizacionPlanificacionCp> filas)
        {
            if (filas == null || filas.Count == 0)
                throw new ArgumentException("La sincronización no contiene filas válidas.");

            IList<ActualizacionPlanificacionCp> validas = filas
                .Where(fila => fila != null)
                .Select(fila => new ActualizacionPlanificacionCp
                {
                    CodigoPostal = LimpiarCodigoPostal(fila.CodigoPostal),
                    SlaHoras = fila.SlaHoras,
                    SucursalDestino = LimpiarTexto(fila.SucursalDestino),
                    Frecuencia = LimpiarTexto(fila.Frecuencia),
                    Localidad = LimpiarTexto(fila.Localidad)
                })
                .Where(fila => !EsPiedraBuena(fila.SucursalDestino))
                .ToList();

            if (validas.Count == 0)
                throw new ArgumentException("No hay filas para sincronizar después de ignorar Piedra Buena.");

            foreach (ActualizacionPlanificacionCp fila in validas)
            {
                if (string.IsNullOrWhiteSpace(fila.CodigoPostal) ||
                    string.IsNullOrWhiteSpace(fila.SucursalDestino) ||
                    string.IsNullOrWhiteSpace(fila.Frecuencia) ||
                    string.IsNullOrWhiteSpace(fila.Localidad) ||
                    fila.SlaHoras < 0 || fila.SlaHoras > 720)
                {
                    throw new ArgumentException(
                        "Cada fila debe incluir CP, SLA (0 a 720), sucursal destino, frecuencia y localidad.");
                }
            }

            string cpDuplicado = validas
                .GroupBy(fila => fila.CodigoPostal, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(grupo => grupo.Select(fila =>
                    fila.SlaHoras + "|" + fila.SucursalDestino + "|" +
                    fila.Frecuencia + "|" + fila.Localidad)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)?.Key;
            if (!string.IsNullOrWhiteSpace(cpDuplicado))
                throw new ArgumentException(
                    "El CP " + cpDuplicado + " aparece con datos distintos en la planificación.");

            return apmDatos.ActualizarBaseBetaPorCodigoPostal(
                validas.GroupBy(fila => fila.CodigoPostal, StringComparer.OrdinalIgnoreCase)
                    .Select(grupo => grupo.First()).ToList());
        }

        public int ImportarAustral(int programaId, int cicloId, Stream archivo)
        {
            if (programaId <= 0)
                throw new ArgumentException("Debe seleccionar el programa Austral.");
            if (cicloId <= 0)
                throw new ArgumentException("Debe seleccionar un ciclo.");
            if (archivo == null || !archivo.CanRead)
                throw new ArgumentException("El archivo no se puede leer.");

            archivo.Position = 0;
            IWorkbook libro = WorkbookFactory.Create(archivo);
            try
            {
                ISheet hoja = libro.GetSheet("Hoja1") ?? libro.GetSheetAt(0);
                DataFormatter formato = new DataFormatter();
                ValidarEncabezadoAustral(hoja.GetRow(hoja.FirstRowNum), formato);
                IList<Apm> apms = new List<Apm>();

                for (int indice = hoja.FirstRowNum + 1;
                     indice <= hoja.LastRowNum;
                     indice++)
                {
                    IRow fila = hoja.GetRow(indice);
                    if (fila == null || FilaVacia(fila, 0, 8, formato))
                        continue;

                    string cliente = Texto(fila, 1, formato);
                    string fantasia = Texto(fila, 2, formato);
                    string codigoPostal = LimpiarCodigoPostal(Texto(fila, 5, formato));
                    if (string.IsNullOrWhiteSpace(cliente) ||
                        string.IsNullOrWhiteSpace(fantasia) ||
                        string.IsNullOrWhiteSpace(codigoPostal))
                        throw new InvalidOperationException(
                            "La fila " + (indice + 1) +
                            " no tiene cliente, fantasia o codigo postal.");

                    int horas;
                    if (!Entero(fila, 7, formato, out horas) || horas < 0)
                        throw new InvalidOperationException(
                            "La fila " + (indice + 1) +
                            " tiene un tiempo de entrega invalido.");

                    apms.Add(new Apm
                    {
                        DiaPreparacion = 1,
                        CodigoPostal = codigoPostal,
                        Provincia = Texto(fila, 6, formato),
                        Localidad = Texto(fila, 4, formato),
                        ClienteCodigo = cliente,
                        Codigo = cliente,
                        Fantasia = fantasia,
                        Nombre = fantasia,
                        TiempoEntregaHoras = horas,
                        Activo = true
                    });
                }

                if (apms.Count == 0)
                    throw new InvalidOperationException(
                        "La planificacion Austral no contiene pedidos para importar.");

                string clienteDuplicado = apms
                    .GroupBy(x => x.ClienteCodigo, StringComparer.OrdinalIgnoreCase)
                    .Where(x => x.Count() > 1)
                    .Select(x => x.Key)
                    .FirstOrDefault();
                if (clienteDuplicado != null)
                    throw new InvalidOperationException(
                        "La planificacion contiene el cliente duplicado " +
                        clienteDuplicado + ".");

                IDictionary<int, int> diaPorSla = apms
                    .Select(x => x.TiempoEntregaHoras)
                    .Distinct()
                    .OrderByDescending(x => x)
                    .Select((horas, indice) => new { horas, dia = indice + 1 })
                    .ToDictionary(x => x.horas, x => x.dia);
                foreach (Apm apm in apms)
                    apm.DiaPreparacion = diaPorSla[apm.TiempoEntregaHoras];

                apmDatos.ReemplazarPadronDelCiclo(programaId, cicloId, apms);
                return apms.Count;
            }
            finally
            {
                libro.Close();
            }
        }

        // Recibe la misma estructura que genera Exportar en Planificación.
        // Admite tanto el .xls HTML generado por la aplicación como un Excel
        // guardado nuevamente por el usuario en .xls/.xlsx.
        private static IList<Apm> LeerExportacionBeta(Stream archivo)
        {
            using (MemoryStream copia = new MemoryStream())
            {
                archivo.Position = 0;
                archivo.CopyTo(copia);
                byte[] contenido = copia.ToArray();
                if (contenido.Length == 0)
                    throw new InvalidOperationException("El archivo está vacío.");

                bool esLibro = contenido.Length >= 2 &&
                    ((contenido[0] == 0xD0 && contenido.Length >= 4 &&
                      contenido[1] == 0xCF && contenido[2] == 0x11 && contenido[3] == 0xE0) ||
                     (contenido[0] == 0x50 && contenido[1] == 0x4B));

                if (esLibro)
                {
                    using (MemoryStream libroStream = new MemoryStream(contenido))
                    {
                        IWorkbook libro = WorkbookFactory.Create(libroStream);
                        try
                        {
                            return LeerExportacionDesdeHoja(libro.GetSheetAt(0));
                        }
                        finally
                        {
                            libro.Close();
                        }
                    }
                }

                return LeerExportacionHtml(Encoding.UTF8.GetString(contenido));
            }
        }

        private static IList<Apm> LeerExportacionDesdeHoja(ISheet hoja)
        {
            DataFormatter formato = new DataFormatter();
            IRow encabezado = hoja.GetRow(hoja.FirstRowNum);
            IDictionary<string, int> columnas = CrearColumnas(
                Enumerable.Range(0, encabezado == null ? 0 : encabezado.LastCellNum)
                    .Select(indice => Texto(encabezado, indice, formato)));
            ValidarColumnasExportacion(columnas);
            IList<Apm> resultado = new List<Apm>();

            for (int fila = hoja.FirstRowNum + 1; fila <= hoja.LastRowNum; fila++)
            {
                IRow actual = hoja.GetRow(fila);
                if (actual == null) continue;
                string cliente = Texto(actual, columnas["cliente"], formato);
                if (string.IsNullOrWhiteSpace(cliente)) continue;
                resultado.Add(CrearApmExportado(
                    clave => Texto(actual, columnas[clave], formato), fila + 1));
            }
            return resultado;
        }

        private static IList<Apm> LeerExportacionHtml(string html)
        {
            MatchCollection filas = Regex.Matches(html ?? string.Empty,
                @"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (filas.Count < 2)
                throw new InvalidOperationException("El archivo exportado no contiene una tabla válida.");

            string[] encabezados = LeerCeldasHtml(filas[0].Groups[1].Value);
            IDictionary<string, int> columnas = CrearColumnas(encabezados);
            ValidarColumnasExportacion(columnas);
            IList<Apm> resultado = new List<Apm>();
            for (int indice = 1; indice < filas.Count; indice++)
            {
                string[] celdas = LeerCeldasHtml(filas[indice].Groups[1].Value);
                string cliente = Valor(celdas, columnas["cliente"]);
                if (string.IsNullOrWhiteSpace(cliente)) continue;
                resultado.Add(CrearApmExportado(
                    clave => Valor(celdas, columnas[clave]), indice + 1));
            }
            return resultado;
        }

        private static string[] LeerCeldasHtml(string fila)
        {
            return Regex.Matches(fila ?? string.Empty,
                @"<(?:td|th)[^>]*>(.*?)</(?:td|th)>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline)
                .Cast<Match>()
                .Select(x => System.Net.WebUtility.HtmlDecode(
                    Regex.Replace(x.Groups[1].Value, "<.*?>", string.Empty)).Trim())
                .ToArray();
        }

        private static IDictionary<string, int> CrearColumnas(IEnumerable<string> encabezados)
        {
            string[] requeridas =
            {
                "dia", "codigopostal", "provincia", "localidad", "cliente",
                "apm", "sla", "frecuencia", "analista"
            };
            IDictionary<string, int> resultado = new Dictionary<string, int>();
            int indice = 0;
            foreach (string encabezado in encabezados)
            {
                string normalizado = Normalizar(encabezado).Replace(" ", string.Empty);
                foreach (string requerida in requeridas)
                {
                    if (!resultado.ContainsKey(requerida) &&
                        (normalizado == requerida || normalizado.StartsWith(requerida)))
                        resultado.Add(requerida, indice);
                }
                indice++;
            }
            return resultado;
        }

        private static void ValidarColumnasExportacion(IDictionary<string, int> columnas)
        {
            string[] obligatorias = { "dia", "codigopostal", "cliente", "apm", "sla" };
            string faltante = obligatorias.FirstOrDefault(x => !columnas.ContainsKey(x));
            if (faltante != null)
                throw new InvalidOperationException(
                    "El archivo debe ser el exportado desde Planificación y contener la columna " +
                    faltante + ".");

            foreach (string opcional in new[] { "provincia", "localidad", "frecuencia", "analista" })
                if (!columnas.ContainsKey(opcional)) columnas.Add(opcional, -1);
        }

        private static Apm CrearApmExportado(Func<string, string> valor, int fila)
        {
            int dia;
            int sla;
            if (!int.TryParse(valor("dia"), NumberStyles.Integer,
                    CultureInfo.CurrentCulture, out dia) || dia < 1 ||
                !int.TryParse(valor("sla"), NumberStyles.Integer,
                    CultureInfo.CurrentCulture, out sla) || sla < 0)
                throw new InvalidOperationException(
                    "La fila " + fila + " tiene Día de preparación o SLA inválido.");

            string cliente = valor("cliente");
            string fantasia = valor("apm");
            string codigoPostal = LimpiarCodigoPostal(valor("codigopostal"));
            if (string.IsNullOrWhiteSpace(cliente) || string.IsNullOrWhiteSpace(fantasia) ||
                string.IsNullOrWhiteSpace(codigoPostal))
                throw new InvalidOperationException(
                    "La fila " + fila + " no tiene código, APM o código postal.");

            return new Apm
            {
                DiaPreparacion = dia,
                CodigoPostal = codigoPostal,
                Provincia = valor("provincia"),
                Localidad = valor("localidad"),
                ClienteCodigo = cliente.Trim(),
                Codigo = cliente.Trim(),
                Fantasia = fantasia.Trim(),
                Nombre = fantasia.Trim(),
                TiempoEntregaHoras = sla,
                FrecuenciaEntrega = valor("frecuencia"),
                Analista = valor("analista"),
                Activo = true
            };
        }

        private static string Valor(string[] valores, int indice)
        {
            return indice >= 0 && indice < valores.Length ? valores[indice].Trim() : string.Empty;
        }

        private static string Texto(IRow fila, int columna, DataFormatter formato)
        {
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            return celda == null ? string.Empty : formato.FormatCellValue(celda).Trim();
        }

        private static bool Entero(
            IRow fila,
            int columna,
            DataFormatter formato,
            out int resultado)
        {
            resultado = 0;
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            if (celda == null)
            {
                return false;
            }

            if (celda.CellType == CellType.Numeric)
            {
                double valor = celda.NumericCellValue;
                if (valor < int.MinValue || valor > int.MaxValue ||
                    Math.Abs(valor - Math.Round(valor)) > 0.000001)
                {
                    return false;
                }

                resultado = Convert.ToInt32(Math.Round(valor));
                return true;
            }

            string texto = formato.FormatCellValue(celda).Trim();
            int entero;
            if (int.TryParse(texto, NumberStyles.Integer, CultureInfo.CurrentCulture, out entero) ||
                int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out entero))
            {
                resultado = entero;
                return true;
            }

            double decimalExcel;
            if (double.TryParse(
                    texto,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out decimalExcel) ||
                double.TryParse(
                    texto,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimalExcel))
            {
                if (Math.Abs(decimalExcel - Math.Round(decimalExcel)) <= 0.000001)
                {
                    resultado = Convert.ToInt32(Math.Round(decimalExcel));
                    return true;
                }
            }

            return false;
        }

        private static string Normalizar(string valor)
        {
            string descompuesto = (valor ?? string.Empty)
                .Normalize(NormalizationForm.FormD);
            StringBuilder resultado = new StringBuilder();

            foreach (char caracter in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) !=
                    UnicodeCategory.NonSpacingMark)
                {
                    resultado.Append(char.ToLowerInvariant(caracter));
                }
            }

            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }

        private static void ValidarEncabezadoAustral(IRow fila, DataFormatter formato)
        {
            if (fila == null ||
                Normalizar(Texto(fila, 0, formato)) != "nroped" ||
                Normalizar(Texto(fila, 1, formato)) != "cliente" ||
                Normalizar(Texto(fila, 2, formato)) != "fantasia1" ||
                !Normalizar(Texto(fila, 5, formato)).Contains("entrcodpos") ||
                !Normalizar(Texto(fila, 7, formato)).Contains("entrega"))
                throw new InvalidOperationException(
                    "La planificacion Austral debe tener las columnas nroped, cliente, fantasia1, entrlocal, entrcodpos, entrprovi y tiempo de entrega.");
        }

        private static string LimpiarCodigoPostal(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
            StringBuilder resultado = new StringBuilder();
            foreach (char caracter in valor.Trim())
            {
                if (char.IsDigit(caracter)) resultado.Append(caracter);
                else if (resultado.Length > 0) break;
            }
            return resultado.ToString();
        }

        private static string LimpiarTexto(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? string.Empty : valor.Trim();
        }

        private static bool EsPiedraBuena(string sucursalDestino)
        {
            return Normalizar(sucursalDestino).Trim() == "piedra buena";
        }

        private static bool FilaVacia(
            IRow fila, int desde, int hasta, DataFormatter formato)
        {
            for (int columna = desde; columna <= hasta; columna++)
                if (!string.IsNullOrWhiteSpace(Texto(fila, columna, formato)))
                    return false;
            return true;
        }

    }
}
