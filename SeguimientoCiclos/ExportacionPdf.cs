using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;

namespace SeguimientoCiclos
{
    public static class ExportacionPdf
    {
        public sealed class Dato
        {
            public Dato(string titulo, string valor) { Titulo = titulo; Valor = valor; }
            public string Titulo { get; private set; }
            public string Valor { get; private set; }
        }

        public static void DescargarIndicadores(
            HttpResponse respuesta, string nombreArchivo, string programa, string ciclo,
            string dia, IList<Dato> indicadores, IList<Dato> cumplimiento, DataTable resumen)
        {
            List<string> paginas = new List<string>();
            StringBuilder primera = NuevaPagina();
            Rectangulo(primera, 0, 760, 595, 82, "1f2937");
            Texto(primera, 42, 810, 19, "F2", "SEGUIMIENTO DE CICLOS");
            Texto(primera, 42, 788, 10, "F1", "Indicadores operativos y cumplimiento");
            Texto(primera, 42, 740, 10, "F1", "Programa: " + programa + "    Ciclo: " + ciclo + "    Día: " + dia);
            Texto(primera, 42, 724, 8, "F1", "Generado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

            int x = 42;
            int y = 673;
            for (int i = 0; i < indicadores.Count; i++)
            {
                Rectangulo(primera, x, y, 160, 49, i % 2 == 0 ? "fff7ed" : "f8fafc");
                Texto(primera, x + 10, y + 34, 8, "F1", indicadores[i].Titulo);
                TextoColor(primera, x + 10, y + 14, 17, "F2", indicadores[i].Valor, "9a3412");
                x += 175;
                if ((i + 1) % 3 == 0) { x = 42; y -= 59; }
            }

            TextoColor(primera, 42, 534, 12, "F2", "CUMPLIMIENTO DE REMITOS", "8b2635");
            Texto(primera, 42, 518, 8, "F1", "Contra fecha planificada: remito en fecha si se emitió antes o el mismo día.");
            x = 42;
            for (int i = 0; i < cumplimiento.Count; i++)
            {
                Rectangulo(primera, x, 466, 160, 38, "f8fafc");
                Texto(primera, x + 8, 491, 7, "F1", cumplimiento[i].Titulo);
                TextoColor(primera, x + 8, 475, 12, "F2", cumplimiento[i].Valor, "8b2635");
                x += 175;
            }
            DibujarGraficos(primera, resumen);
            paginas.Add(primera.ToString());

            StringBuilder paginaTabla = NuevaPagina();
            Rectangulo(paginaTabla, 0, 792, 595, 50, "1f2937");
            Texto(paginaTabla, 42, 812, 14, "F2", "Resumen por día planificado - " + programa + " - " + ciclo);
            AgregarTabla(paginas, paginaTabla, resumen, 760, 30, programa, ciclo);
            Descargar(respuesta, nombreArchivo, paginas);
        }

        private static void DibujarGraficos(StringBuilder pagina, DataTable resumen)
        {
            int enFecha = 0;
            int fueraFecha = 0;
            int pendientes = 0;
            if (resumen != null)
            {
                foreach (DataRow fila in resumen.Rows)
                {
                    enFecha += Convert.ToInt32(fila["EnFecha"]);
                    fueraFecha += Convert.ToInt32(fila["FueraFecha"]);
                    pendientes += Convert.ToInt32(fila["PendienteRemito"]);
                }
            }
            int total = enFecha + fueraFecha + pendientes;
            decimal pctEnFecha = Porcentaje(enFecha, total);
            decimal pctFuera = Porcentaje(fueraFecha, total);

            TextoColor(pagina, 42, 432, 11, "F2", "Resumen general", "344054");
            Texto(pagina, 42, 414, 8, "F1", "Cumplimiento de remitos");
            DibujarDona(pagina, 110, 360, 54, 24, pctEnFecha, pctFuera);
            TextoColor(pagina, 82, 357, 13, "F2", pctEnFecha.ToString("0.#", CultureInfo.InvariantCulture) + "%", "8b2635");
            Texto(pagina, 86, 344, 7, "F1", "en fecha");
            Leyenda(pagina, 43, 300, "8b2635", "En fecha");
            Leyenda(pagina, 126, 300, "f59e5b", "Fuera de fecha");
            Leyenda(pagina, 225, 300, "98a2b3", "Pendiente");

            TextoColor(pagina, 310, 432, 11, "F2", "Cumplimiento por día planificado", "344054");
            int y = 408;
            if (resumen != null)
            {
                foreach (DataRow fila in resumen.Rows)
                {
                    if (y < 294) break;
                    int dia = Convert.ToInt32(fila["Dia"]);
                    int e = Convert.ToInt32(fila["EnFecha"]);
                    int f = Convert.ToInt32(fila["FueraFecha"]);
                    int p = Convert.ToInt32(fila["PendienteRemito"]);
                    int suma = e + f + p;
                    decimal pe = Porcentaje(e, suma);
                    decimal pf = Porcentaje(f, suma);
                    decimal pp = Math.Max(0, 100 - pe - pf);
                    Texto(pagina, 310, y + 2, 7, "F1", "Día " + dia);
                    Rectangulo(pagina, 345, y, 186, 11, "eaecf0");
                    Rectangulo(pagina, 345, y, (int)Math.Round(186 * pe / 100), 11, "8b2635");
                    Rectangulo(pagina, 345 + (int)Math.Round(186 * pe / 100), y, (int)Math.Round(186 * pf / 100), 11, "f59e5b");
                    Rectangulo(pagina, 345 + (int)Math.Round(186 * (pe + pf) / 100), y, (int)Math.Round(186 * pp / 100), 11, "98a2b3");
                    Texto(pagina, 536, y + 2, 7, "F2", suma.ToString());
                    y -= 17;
                }
            }
        }

        private static decimal Porcentaje(int valor, int total)
        {
            return total == 0 ? 0 : Math.Round((decimal)valor * 100 / total, 1);
        }

        private static void Leyenda(StringBuilder pagina, int x, int y, string color, string texto)
        {
            Rectangulo(pagina, x, y, 7, 7, color);
            Texto(pagina, x + 10, y, 7, "F1", texto);
        }

        private static void DibujarDona(StringBuilder pagina, int centroX, int centroY, int radio, int radioInterno, decimal enFecha, decimal fueraFecha)
        {
            // El gráfico se forma con anillos concéntricos: color de fondo, segmentos y centro blanco.
            DibujarSector(pagina, centroX, centroY, radio, 0, 360, "98a2b3");
            DibujarSector(pagina, centroX, centroY, radio, 90, 90 + enFecha * 3.6m, "8b2635");
            DibujarSector(pagina, centroX, centroY, radio, 90 + enFecha * 3.6m, 90 + (enFecha + fueraFecha) * 3.6m, "f59e5b");
            DibujarSector(pagina, centroX, centroY, radioInterno, 0, 360, "ffffff");
        }

        private static void DibujarSector(StringBuilder pagina, int cx, int cy, int radio, decimal inicio, decimal fin, string color)
        {
            decimal angulo = inicio;
            pagina.Append(Color(color)).Append(" rg ");
            while (angulo < fin)
            {
                decimal siguiente = Math.Min(angulo + 45, fin);
                double a1 = (double)(angulo * (decimal)Math.PI / 180m);
                double a2 = (double)(siguiente * (decimal)Math.PI / 180m);
                double delta = 4.0 / 3.0 * Math.Tan((a2 - a1) / 4.0);
                double x1 = cx + radio * Math.Cos(a1), y1 = cy + radio * Math.Sin(a1);
                double x2 = cx + radio * Math.Cos(a2), y2 = cy + radio * Math.Sin(a2);
                double c1x = x1 - radio * delta * Math.Sin(a1), c1y = y1 + radio * delta * Math.Cos(a1);
                double c2x = x2 + radio * delta * Math.Sin(a2), c2y = y2 - radio * delta * Math.Cos(a2);
                pagina.Append(cx).Append(' ').Append(cy).Append(" m ")
                    .Append(x1.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ').Append(y1.ToString("0.##", CultureInfo.InvariantCulture)).Append(" l ")
                    .Append(c1x.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ').Append(c1y.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(c2x.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ').Append(c2y.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(x2.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ').Append(y2.ToString("0.##", CultureInfo.InvariantCulture)).Append(" c h f ");
                angulo = siguiente;
            }
        }

        private static void AgregarTabla(List<string> paginas, StringBuilder actual, DataTable tabla,
            int yInicial, int filasPrimeraPagina, string programa, string ciclo)
        {
            int indice = 0;
            int y = yInicial;
            if (tabla == null || tabla.Rows.Count == 0)
            {
                Texto(actual, 42, y - 18, 9, "F1", "No hay datos para mostrar.");
                paginas.Add(actual.ToString());
                return;
            }
            while (indice < tabla.Rows.Count)
            {
                DibujarEncabezadoTabla(actual, y);
                y -= 20;
                int limite = paginas.Count == 1 ? filasPrimeraPagina : 30;
                for (int fila = 0; fila < limite && indice < tabla.Rows.Count; fila++, indice++)
                {
                    DataRow datos = tabla.Rows[indice];
                    if (fila % 2 == 0) Rectangulo(actual, 42, y - 3, 511, 16, "f8fafc");
                    string fecha = datos["Fecha"] == DBNull.Value ? "-" : Convert.ToDateTime(datos["Fecha"]).ToString("dd/MM/yy");
                    string[] valores = { Convert.ToString(datos["Dia"]), fecha, Convert.ToString(datos["Pedidos"]), Convert.ToString(datos["Guias"]), Convert.ToString(datos["Remitidos"]), Convert.ToString(datos["Entregados"]), Convert.ToString(datos["Pendientes"]), Convert.ToString(datos["Avance"]) };
                    int[] columnas = { 48, 82, 138, 194, 254, 324, 398, 474 };
                    for (int c = 0; c < valores.Length; c++) Texto(actual, columnas[c], y + 3, 7, "F1", valores[c]);
                    y -= 16;
                }
                paginas.Add(actual.ToString());
                if (indice < tabla.Rows.Count)
                {
                    actual = NuevaPagina();
                    Rectangulo(actual, 0, 792, 595, 50, "1f2937");
                    Texto(actual, 42, 812, 14, "F2", "Resumen diario - " + programa + " - " + ciclo);
                    y = 760;
                }
            }
        }

        private static void DibujarEncabezadoTabla(StringBuilder pagina, int y)
        {
            Rectangulo(pagina, 42, y - 2, 511, 18, "344054");
            string[] titulos = { "Día", "Fecha", "Pedidos", "Guías", "Remitidos", "Entregados", "Sin guía", "Avance" };
            int[] columnas = { 48, 82, 138, 194, 254, 324, 398, 474 };
            for (int i = 0; i < titulos.Length; i++) TextoColor(pagina, columnas[i], y + 4, 7, "F2", titulos[i], "ffffff");
        }

        private static StringBuilder NuevaPagina() { return new StringBuilder(); }

        private static void Rectangulo(StringBuilder salida, int x, int y, int ancho, int alto, string hex)
        {
            salida.Append(Color(hex)).Append(" rg ").Append(x).Append(' ').Append(y).Append(' ').Append(ancho).Append(' ').Append(alto).Append(" re f ");
        }

        private static void Texto(StringBuilder salida, int x, int y, int tamano, string fuente, string valor)
        {
            TextoColor(salida, x, y, tamano, fuente, valor, "344054");
        }

        private static void TextoColor(StringBuilder salida, int x, int y, int tamano, string fuente, string valor, string hex)
        {
            salida.Append("BT ").Append(Color(hex)).Append(" rg /").Append(fuente).Append(' ').Append(tamano).Append(" Tf ")
                .Append(x).Append(' ').Append(y).Append(" Td (").Append(Escapar(valor)).Append(") Tj ET ");
        }

        private static string Color(string hex)
        {
            return (int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber) / 255d).ToString("0.###", CultureInfo.InvariantCulture) + " " +
                (int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber) / 255d).ToString("0.###", CultureInfo.InvariantCulture) + " " +
                (int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber) / 255d).ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static void Descargar(HttpResponse respuesta, string nombreArchivo, IList<string> paginas)
        {
            int objetos = 2 + paginas.Count * 2;
            List<string> pdf = new List<string> { "%PDF-1.4" };
            int[] posiciones = new int[objetos + 1];
            AgregarObjeto(pdf, posiciones, 1, "<< /Type /Catalog /Pages 2 0 R >>");
            StringBuilder hijos = new StringBuilder();
            for (int i = 0; i < paginas.Count; i++) hijos.Append(3 + i * 2).Append(" 0 R ");
            AgregarObjeto(pdf, posiciones, 2, "<< /Type /Pages /Kids [" + hijos + "] /Count " + paginas.Count + " >>");
            for (int i = 0; i < paginas.Count; i++)
            {
                int pagina = 3 + i * 2;
                int contenido = pagina + 1;
                AgregarObjeto(pdf, posiciones, pagina, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> /F2 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >> >> >> /Contents " + contenido + " 0 R >>");
                string flujo = paginas[i];
                AgregarObjeto(pdf, posiciones, contenido, "<< /Length " + Encoding.ASCII.GetByteCount(flujo) + " >>\nstream\n" + flujo + "\nendstream");
            }
            int xref = Longitud(pdf);
            pdf.Add("xref"); pdf.Add("0 " + (objetos + 1)); pdf.Add("0000000000 65535 f ");
            for (int i = 1; i <= objetos; i++) pdf.Add(posiciones[i].ToString("D10") + " 00000 n ");
            pdf.Add("trailer << /Size " + (objetos + 1) + " /Root 1 0 R >>"); pdf.Add("startxref"); pdf.Add(xref.ToString()); pdf.Add("%%EOF");
            respuesta.Clear(); respuesta.BufferOutput = true; respuesta.ContentType = "application/pdf";
            respuesta.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreArchivo + ".pdf\"");
            respuesta.BinaryWrite(Encoding.ASCII.GetBytes(string.Join("\n", pdf)));
            respuesta.Flush(); HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private static void AgregarObjeto(List<string> pdf, int[] posiciones, int numero, string cuerpo) { posiciones[numero] = Longitud(pdf); pdf.Add(numero + " 0 obj"); pdf.Add(cuerpo); pdf.Add("endobj"); }
        private static int Longitud(IList<string> partes) { int total = 0; foreach (string parte in partes) total += Encoding.ASCII.GetByteCount(parte) + 1; return total; }
        private static string Escapar(string valor)
        {
            string texto = (valor ?? string.Empty).Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace("ñ", "n").Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U").Replace("Ñ", "N");
            return texto.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }
    }
}
