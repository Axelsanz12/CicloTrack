using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NPOI.SS.UserModel;
using SeguimientoCiclos.Datos;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Negocio
{
    public class ImportacionTurnosNegocio
    {
        private readonly TurnoDatos turnoDatos = new TurnoDatos();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();

        public ResultadoImportacionTurnos Procesar(
            int cicloId, int programaId, Stream archivo)
        {
            if (cicloId <= 0) throw new ArgumentException("Debe seleccionar un ciclo.");
            cicloNegocio.ValidarParaImportacion(cicloId, programaId);
            if (archivo == null || !archivo.CanRead)
                throw new ArgumentException("El archivo no se puede leer.");

            int filas;
            IList<TurnoImportado> turnos = LeerAnalisis(archivo, out filas);
            if (turnos.Count == 0)
                throw new InvalidOperationException("La hoja Analisis no contiene turnos.");

            ResultadoImportacionTurnos resultado = turnoDatos.ActualizarDesdeImportacion(
                cicloId, turnos);
            resultado.FilasProcesadas = filas;
            return resultado;
        }

        private static IList<TurnoImportado> LeerAnalisis(Stream archivo, out int filas)
        {
            IWorkbook libro = WorkbookFactory.Create(archivo);
            try
            {
                ISheet hoja = libro.GetSheet("Analisis");
                if (hoja == null)
                    throw new InvalidOperationException("El Excel debe contener la hoja 'Analisis'.");

                DataFormatter formato = new DataFormatter();
                IRow encabezado = hoja.GetRow(hoja.FirstRowNum);
                IDictionary<string, int> columnas = ObtenerColumnas(encabezado, formato);
                Requerir(columnas, "NROPED");
                Requerir(columnas, "ESTADO");
                Requerir(columnas, "TURNO");
                Requerir(columnas, "ANALISTA");

                var resultado = new List<TurnoImportado>();
                var numeros = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                filas = 0;
                for (int i = hoja.FirstRowNum + 1; i <= hoja.LastRowNum; i++)
                {
                    IRow fila = hoja.GetRow(i);
                    string numero = Texto(fila, columnas["NROPED"], formato);
                    if (string.IsNullOrWhiteSpace(numero)) continue;
                    if (!numeros.Add(numero))
                        throw new InvalidOperationException("El NroPed " + numero + " se repite en la fila " + (i + 1) + ".");

                    string estado = NormalizarEstado(Texto(fila, columnas["ESTADO"], formato), i + 1);
                    resultado.Add(new TurnoImportado
                    {
                        NumeroPedido = numero,
                        FechaTurno = Fecha(fila, columnas["TURNO"], formato, i + 1),
                        Horario = TextoOpcional(fila, columnas, "HORARIO", formato),
                        Estado = estado,
                        Analista = Texto(fila, columnas["ANALISTA"], formato),
                        Contacto = TextoOpcional(fila, columnas, "CONTACTO", formato),
                        Observaciones = TextoOpcional(fila, columnas, "OBSERVACIONES", formato)
                    });
                    filas++;
                    if (filas > 10000)
                        throw new InvalidOperationException("El archivo supera el máximo de 10.000 filas.");
                }
                return resultado;
            }
            finally { libro.Close(); }
        }

        private static IDictionary<string, int> ObtenerColumnas(IRow encabezado, DataFormatter formato)
        {
            var columnas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (encabezado == null) throw new InvalidOperationException("No se encontraron encabezados en Analisis.");
            for (int i = encabezado.FirstCellNum; i < encabezado.LastCellNum; i++)
            {
                string nombre = Normalizar(Texto(encabezado, i, formato));
                if (!string.IsNullOrWhiteSpace(nombre) && !columnas.ContainsKey(nombre))
                    columnas.Add(nombre, i);
            }
            if (columnas.ContainsKey("OBERVACIONES") && !columnas.ContainsKey("OBSERVACIONES"))
                columnas.Add("OBSERVACIONES", columnas["OBERVACIONES"]);
            return columnas;
        }

        private static void Requerir(IDictionary<string, int> columnas, string nombre)
        {
            if (!columnas.ContainsKey(nombre))
                throw new InvalidOperationException("Falta la columna '" + nombre + "' en la hoja Analisis.");
        }

        private static string TextoOpcional(IRow fila, IDictionary<string, int> columnas, string nombre, DataFormatter formato)
        {
            int columna;
            return columnas.TryGetValue(nombre, out columna) ? Texto(fila, columna, formato) : string.Empty;
        }

        private static string Texto(IRow fila, int columna, DataFormatter formato)
        {
            if (fila == null) return string.Empty;
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            return celda == null ? string.Empty : formato.FormatCellValue(celda).Trim();
        }

        private static DateTime? Fecha(IRow fila, int columna, DataFormatter formato, int numeroFila)
        {
            ICell celda = fila.GetCell(columna, MissingCellPolicy.RETURN_BLANK_AS_NULL);
            if (celda == null || string.IsNullOrWhiteSpace(formato.FormatCellValue(celda))) return null;
            if (celda.CellType == CellType.Numeric && DateUtil.IsCellDateFormatted(celda))
                return celda.DateCellValue.Value.Date;
            DateTime fecha;
            if (DateTime.TryParse(formato.FormatCellValue(celda), new CultureInfo("es-AR"), DateTimeStyles.None, out fecha))
                return fecha.Date;
            throw new InvalidOperationException("La fila " + numeroFila + " tiene un turno inválido.");
        }

        private static string NormalizarEstado(string estado, int fila)
        {
            string valor = Normalizar(estado);
            if (valor == "PENDIENTE" || valor.StartsWith("PENDIENTE "))
                return "Pendiente";
            if (valor == "ESPERA DE CONFIRMACION" ||
                valor == "AGUARDANDO CONFIRMACION" ||
                valor == "EN ESPERA DE CONFIRMACION" ||
                (valor.StartsWith("AGUARDANDO ") &&
                 valor.Contains("CONFIRMACION")))
                return "Espera de confirmación";
            if (valor == "TURNADO") return "Turnado";
            if (valor == "ENTREGADO") return "Entregado";
            throw new InvalidOperationException(
                "La fila " + fila + " tiene el estado '" + estado +
                "' inválido. Estados aceptados: Pendiente, Aguardando confirmación, Turnado o Entregado.");
        }

        private static string Normalizar(string texto)
        {
            string valor = (texto ?? string.Empty).Trim().ToUpperInvariant()
                .Normalize(NormalizationForm.FormD);
            StringBuilder resultado = new StringBuilder();
            foreach (char caracter in valor)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) !=
                    UnicodeCategory.NonSpacingMark)
                    resultado.Append(caracter);
            }

            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
