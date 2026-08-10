using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NPOI.SS.UserModel;
using SeguimientoCiclos.Datos;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Negocio
{
    public class ImportacionPlanificacionNegocio
    {
        private const int CantidadEsperadaBeta = 141;
        private readonly ApmDatos apmDatos;

        public ImportacionPlanificacionNegocio()
        {
            apmDatos = new ApmDatos();
        }

        public int ImportarBeta(int programaId, Stream archivo)
        {
            if (programaId <= 0)
            {
                throw new ArgumentException("Debe seleccionar el programa Beta.");
            }

            if (archivo == null || !archivo.CanRead)
            {
                throw new ArgumentException("El archivo no se puede leer.");
            }

            IList<Apm> apms = LeerArchivo(archivo);
            if (apms.Count != CantidadEsperadaBeta)
            {
                throw new InvalidOperationException(
                    string.Format(
                        "La planificación Beta debe contener {0} APM y se encontraron {1}.",
                        CantidadEsperadaBeta,
                        apms.Count));
            }

            string clienteDuplicado = apms
                .GroupBy(x => x.ClienteCodigo, StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .FirstOrDefault();

            if (clienteDuplicado != null)
            {
                throw new InvalidOperationException(
                    "El archivo contiene un cliente duplicado: " + clienteDuplicado + ".");
            }

            apmDatos.ReemplazarPadron(programaId, apms);
            return apms.Count;
        }

        public int ImportarAustral(int programaId, Stream archivo)
        {
            if (programaId <= 0)
                throw new ArgumentException("Debe seleccionar el programa Austral.");
            if (archivo == null || !archivo.CanRead)
                throw new ArgumentException("El archivo no se puede leer.");

            archivo.Position = 0;
            IWorkbook libro = WorkbookFactory.Create(archivo);
            try
            {
                ISheet representacion = libro.GetSheet("Representacion");
                ISheet canalizador = libro.GetSheet("canalizador");
                if (representacion == null || canalizador == null)
                    throw new InvalidOperationException(
                        "El archivo Austral debe contener las hojas 'Representacion' y 'canalizador'.");

                DataFormatter formato = new DataFormatter();
                ValidarEncabezadoAustral(
                    representacion.GetRow(representacion.FirstRowNum), formato);
                IDictionary<string, DatosSla> slaPorCp =
                    LeerCanalizador(canalizador, formato);
                IDictionary<int, int> diaPorSla = new Dictionary<int, int>();
                IList<Apm> apms = new List<Apm>();

                for (int indice = representacion.FirstRowNum + 1;
                     indice <= representacion.LastRowNum;
                     indice++)
                {
                    IRow fila = representacion.GetRow(indice);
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
                            " de Representacion no tiene cliente, paciente o codigo postal.");

                    DatosSla datosSla;
                    if (!slaPorCp.TryGetValue(codigoPostal, out datosSla))
                        throw new InvalidOperationException(
                            "No se encontro el codigo postal " + codigoPostal +
                            " de la fila " + (indice + 1) + " en canalizador.");

                    int dia;
                    if (!diaPorSla.TryGetValue(datosSla.Horas, out dia))
                    {
                        dia = diaPorSla.Count + 1;
                        diaPorSla.Add(datosSla.Horas, dia);
                    }

                    apms.Add(new Apm
                    {
                        DiaPreparacion = dia,
                        ZonaPais = Texto(fila, 6, formato),
                        CodigoPostal = codigoPostal,
                        Provincia = Texto(fila, 6, formato),
                        Localidad = Texto(fila, 4, formato),
                        ClienteCodigo = cliente,
                        Codigo = cliente,
                        Fantasia = fantasia,
                        Nombre = fantasia,
                        SucursalDestino = datosSla.Sucursal,
                        TiempoEntregaHoras = datosSla.Horas,
                        FrecuenciaEntrega = datosSla.Frecuencia,
                        Activo = true
                    });
                }

                if (apms.Count == 0)
                    throw new InvalidOperationException(
                        "La hoja Representacion no contiene pedidos para importar.");

                string clienteDuplicado = apms
                    .GroupBy(x => x.ClienteCodigo, StringComparer.OrdinalIgnoreCase)
                    .Where(x => x.Count() > 1)
                    .Select(x => x.Key)
                    .FirstOrDefault();
                if (clienteDuplicado != null)
                    throw new InvalidOperationException(
                        "Representacion contiene el cliente duplicado " +
                        clienteDuplicado + ".");

                apmDatos.ReemplazarPadron(programaId, apms);
                return apms.Count;
            }
            finally
            {
                libro.Close();
            }
        }

        private static IList<Apm> LeerArchivo(Stream archivo)
        {
            archivo.Position = 0;
            IWorkbook libro = WorkbookFactory.Create(archivo);

            try
            {
                ISheet hoja = ObtenerHoja(libro);
                int filaEncabezados = BuscarFilaEncabezados(hoja);
                if (filaEncabezados < 0)
                {
                    throw new InvalidOperationException(
                        "No se encontró la tabla de planificación con la columna 'Día de Preparación'.");
                }

                DataFormatter formato = new DataFormatter();
                IList<Apm> apms = new List<Apm>();

                for (int indice = filaEncabezados + 1; indice <= hoja.LastRowNum; indice++)
                {
                    IRow fila = hoja.GetRow(indice);
                    if (fila == null)
                    {
                        continue;
                    }

                    string primeraCelda = Texto(fila, 0, formato);
                    if (Normalizar(primeraCelda).Contains("dia de preparacion"))
                    {
                        continue;
                    }

                    string cliente = Texto(fila, 6, formato);
                    if (string.IsNullOrWhiteSpace(cliente))
                    {
                        continue;
                    }

                    int dia;
                    if (!Entero(fila, 0, formato, out dia))
                    {
                        throw new InvalidOperationException(
                            "La fila " + (indice + 1) +
                            " tiene un Día de Preparación inválido.");
                    }

                    int horas;
                    if (!Entero(fila, 9, formato, out horas))
                    {
                        throw new InvalidOperationException(
                            "La fila " + (indice + 1) +
                            " tiene un Tiempo de Entrega inválido.");
                    }

                    string codigoPostal = Texto(fila, 2, formato);
                    string fantasia = Texto(fila, 7, formato);
                    if (string.IsNullOrWhiteSpace(codigoPostal) ||
                        string.IsNullOrWhiteSpace(fantasia))
                    {
                        throw new InvalidOperationException(
                            "La fila " + (indice + 1) + " no tiene CP o fantasía.");
                    }

                    apms.Add(new Apm
                    {
                        DiaPreparacion = dia,
                        ZonaPais = Texto(fila, 1, formato),
                        CodigoPostal = codigoPostal,
                        ZonaAmba = Texto(fila, 3, formato),
                        Provincia = Texto(fila, 4, formato),
                        Localidad = Texto(fila, 5, formato),
                        ClienteCodigo = cliente,
                        Codigo = cliente,
                        Fantasia = fantasia,
                        Nombre = fantasia,
                        SucursalDestino = Texto(fila, 8, formato),
                        TiempoEntregaHoras = horas,
                        FrecuenciaEntrega = Texto(fila, 10, formato),
                        Analista = LimpiarAnalista(Texto(fila, 13, formato)),
                        Activo = true
                    });
                }

                return apms;
            }
            finally
            {
                libro.Close();
            }
        }

        private static ISheet ObtenerHoja(IWorkbook libro)
        {
            ISheet basePlanificacion = libro.GetSheet("Base");
            return basePlanificacion ?? libro.GetSheetAt(0);
        }

        private static int BuscarFilaEncabezados(ISheet hoja)
        {
            DataFormatter formato = new DataFormatter();
            for (int indice = hoja.FirstRowNum; indice <= hoja.LastRowNum; indice++)
            {
                IRow fila = hoja.GetRow(indice);
                string primeraCelda = fila == null ? string.Empty : Texto(fila, 0, formato);
                string cliente = fila == null ? string.Empty : Texto(fila, 6, formato);
                string tiempoEntrega = fila == null ? string.Empty : Texto(fila, 9, formato);

                if (Normalizar(primeraCelda).Contains("dia de preparacion") &&
                    Normalizar(cliente) == "cliente" &&
                    Normalizar(tiempoEntrega).Contains("tiempo entrega"))
                {
                    return indice;
                }
            }

            return -1;
        }

        private static string Texto(IRow fila, int columna, DataFormatter formato)
        {
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            return celda == null ? string.Empty : formato.FormatCellValue(celda).Trim();
        }

        private static string LimpiarAnalista(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                return string.Empty;
            }

            string texto = valor.Trim();
            bool esFormulaSinCalcular =
                (texto.StartsWith("=") || texto.StartsWith("+")) &&
                texto.IndexOf("XLOOKUP", StringComparison.OrdinalIgnoreCase) >= 0;

            // NPOI no puede calcular XLOOKUP: en ese caso devuelve la fórmula
            // en lugar del nombre. El analista real se completa desde Turnos.
            return esFormulaSinCalcular ? string.Empty : texto;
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

        private static IDictionary<string, DatosSla> LeerCanalizador(
            ISheet hoja,
            DataFormatter formato)
        {
            IRow encabezado = hoja.GetRow(hoja.FirstRowNum);
            if (encabezado == null ||
                Normalizar(Texto(encabezado, 0, formato)) != "codigo postal" ||
                !Normalizar(Texto(encabezado, 5, formato)).Contains("tiempo de entrega"))
                throw new InvalidOperationException(
                    "La hoja canalizador no tiene las columnas esperadas.");

            IDictionary<string, DatosSla> resultado =
                new Dictionary<string, DatosSla>(StringComparer.OrdinalIgnoreCase);
            for (int indice = hoja.FirstRowNum + 1; indice <= hoja.LastRowNum; indice++)
            {
                IRow fila = hoja.GetRow(indice);
                if (fila == null) continue;
                string codigoPostal = LimpiarCodigoPostal(Texto(fila, 0, formato));
                if (string.IsNullOrWhiteSpace(codigoPostal)) continue;

                int horas;
                if (!Entero(fila, 5, formato, out horas) || horas <= 0)
                    throw new InvalidOperationException(
                        "La fila " + (indice + 1) +
                        " de canalizador tiene un SLA invalido.");

                if (!resultado.ContainsKey(codigoPostal))
                    resultado.Add(codigoPostal, new DatosSla
                    {
                        Horas = horas,
                        Sucursal = Texto(fila, 4, formato),
                        Frecuencia = Texto(fila, 11, formato)
                    });
            }
            return resultado;
        }

        private static void ValidarEncabezadoAustral(IRow fila, DataFormatter formato)
        {
            if (fila == null ||
                Normalizar(Texto(fila, 0, formato)) != "nroped" ||
                Normalizar(Texto(fila, 1, formato)) != "cliente" ||
                !Normalizar(Texto(fila, 5, formato)).Contains("entrcodpos"))
                throw new InvalidOperationException(
                    "La hoja Representacion no tiene las columnas esperadas.");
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

        private static bool FilaVacia(
            IRow fila, int desde, int hasta, DataFormatter formato)
        {
            for (int columna = desde; columna <= hasta; columna++)
                if (!string.IsNullOrWhiteSpace(Texto(fila, columna, formato)))
                    return false;
            return true;
        }

        private class DatosSla
        {
            public int Horas { get; set; }
            public string Sucursal { get; set; }
            public string Frecuencia { get; set; }
        }
    }
}
