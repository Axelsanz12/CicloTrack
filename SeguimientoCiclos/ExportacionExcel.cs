using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI;

namespace SeguimientoCiclos
{
    public static class ExportacionExcel
    {
        public sealed class Columna
        {
            public Columna(string campo, string titulo)
            {
                Campo = campo;
                Titulo = titulo;
            }

            public string Campo { get; private set; }
            public string Titulo { get; private set; }
        }

        public static void Exportar(
            Page pagina,
            DataTable tabla,
            string nombreArchivo,
            params Columna[] columnas)
        {
            Columna[] columnasExportadas =
                columnas != null && columnas.Length > 0
                    ? columnas
                    : CrearColumnasPredeterminadas(tabla);

            HttpResponse respuesta = pagina.Response;
            respuesta.Clear();
            respuesta.Buffer = true;
            respuesta.ContentEncoding = Encoding.UTF8;
            respuesta.Charset = "utf-8";
            respuesta.ContentType = "application/vnd.ms-excel";
            respuesta.AddHeader(
                "Content-Disposition",
                "attachment; filename=" + nombreArchivo + ".xls");

            StringBuilder html = new StringBuilder();
            html.Append("<html><head><meta charset=\"utf-8\"></head><body>");
            html.Append("<table border=\"1\"><thead><tr>");
            foreach (Columna columna in columnasExportadas)
            {
                html.Append("<th>")
                    .Append(HttpUtility.HtmlEncode(columna.Titulo))
                    .Append("</th>");
            }
            html.Append("</tr></thead><tbody>");

            foreach (DataRow fila in tabla.Rows)
            {
                html.Append("<tr>");
                foreach (Columna columna in columnasExportadas)
                {
                    DataColumn definicion = tabla.Columns[columna.Campo];
                    object valor = fila[columna.Campo];
                    string texto = valor == DBNull.Value
                        ? string.Empty
                        : valor is DateTime
                            ? ((DateTime)valor).ToString("dd/MM/yyyy")
                            : Convert.ToString(valor);

                    bool exportarComoTexto =
                        definicion.DataType == typeof(string) ||
                        definicion.DataType == typeof(DateTime);
                    html.Append(exportarComoTexto
                            ? "<td style=\"mso-number-format:'\\@';\">"
                            : "<td>")
                        .Append(HttpUtility.HtmlEncode(texto))
                        .Append("</td>");
                }
                html.Append("</tr>");
            }

            html.Append("</tbody></table></body></html>");
            respuesta.Write(html.ToString());
            respuesta.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private static Columna[] CrearColumnasPredeterminadas(DataTable tabla)
        {
            Columna[] columnas = new Columna[tabla.Columns.Count];
            for (int indice = 0; indice < tabla.Columns.Count; indice++)
            {
                string nombre = tabla.Columns[indice].ColumnName;
                columnas[indice] = new Columna(nombre, nombre);
            }

            return columnas;
        }
    }
}
