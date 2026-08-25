using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Indicadores : System.Web.UI.Page
    {
        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPedidosNegocio pedidosNegocio = new ImportacionPedidosNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Context.User != null && Context.User.IsInRole("Invitado"))
            {
                Response.Redirect("~/Inicio.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                CargarProgramas();
                SeleccionarProgramaInicial();
                CargarCiclos();
                CargarDias();
                CargarIndicadores();
                CargarProgramasComparacion();
                CargarCiclosComparacion();
                CargarComparacion();
            }
            else if (!string.IsNullOrWhiteSpace(Request.Form["filtroComparacion"]))
            {
                ActualizarComparacionDinamica(Request.Form["filtroComparacion"]);
            }
            else if (!string.IsNullOrWhiteSpace(Request.Form["filtroDinamico"]))
            {
                ActualizarFiltrosDinamicos(Request.Form["filtroDinamico"]);
            }
        }

        protected void ddlPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarCiclos();
            CargarDias();
            CargarIndicadores();
        }

        protected void ddlCiclo_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarDias();
            CargarIndicadores();
        }

        protected void ddlDia_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarIndicadores();
        }

        protected void btnExportarPdf_Click(object sender, EventArgs e)
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
                return;

            int dia;
            int? diaSeleccionado = int.TryParse(ddlDia.SelectedValue, out dia)
                ? (int?)dia
                : null;
            DataTable tabla = pedidosNegocio.ListarSeguimiento(
                cicloId, diaSeleccionado, "", "", "", "", "");
            CumplimientoCiclo cumplimiento = CalcularCumplimiento(tabla);
            ResumenPdf resumen = CrearResumenPdf(tabla);
            IList<ExportacionPdf.Dato> indicadores = new List<ExportacionPdf.Dato>
            {
                new ExportacionPdf.Dato("Pedidos", resumen.Pedidos.ToString()),
                new ExportacionPdf.Dato("Guías generadas", resumen.Guias.ToString()),
                new ExportacionPdf.Dato("Remitidos", resumen.Remitidos.ToString()),
                new ExportacionPdf.Dato("Entregados", resumen.Entregados.ToString()),
                new ExportacionPdf.Dato("Sin guía generada", (resumen.Pedidos - resumen.Guias).ToString()),
                new ExportacionPdf.Dato("Avance de entrega", Porcentaje(resumen.Entregados, resumen.Pedidos))
            };
            IList<ExportacionPdf.Dato> datosCumplimiento = new List<ExportacionPdf.Dato>
            {
                new ExportacionPdf.Dato("En fecha", cumplimiento.EnFecha + " (" + Porcentaje(cumplimiento.EnFecha, cumplimiento.Total) + ")"),
                new ExportacionPdf.Dato("Fuera de fecha", cumplimiento.FueraDeFecha + " (" + Porcentaje(cumplimiento.FueraDeFecha, cumplimiento.Total) + ")"),
                new ExportacionPdf.Dato("Pendientes", cumplimiento.Pendientes + " (" + Porcentaje(cumplimiento.Pendientes, cumplimiento.Total) + ")")
            };
            ExportacionPdf.DescargarIndicadores(
                Response,
                "Indicadores_" + ddlPrograma.SelectedItem.Text + "_" + ddlCiclo.SelectedItem.Text.Replace("/", "-"),
                ddlPrograma.SelectedItem.Text,
                ddlCiclo.SelectedItem.Text,
                diaSeleccionado.HasValue ? "Día " + diaSeleccionado.Value : "Todo el ciclo",
                indicadores,
                datosCumplimiento,
                ConstruirResumenDiario(cicloId, diaSeleccionado));
        }

        private static ResumenPdf CrearResumenPdf(DataTable tabla)
        {
            ResumenPdf resultado = new ResumenPdf();
            ISet<string> pedidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> remitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> entregados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> guias = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in tabla.Rows)
            {
                string pedido = Convert.ToString(fila["NumeroPedidoMulti"]);
                if (string.IsNullOrWhiteSpace(pedido) || !pedidos.Add(pedido.Trim())) continue;
                if (!string.IsNullOrWhiteSpace(Convert.ToString(fila["Remito"]))) remitidos.Add(pedido.Trim());
                if (string.Equals(Convert.ToString(fila["EstadoGuia"]).Trim(), "E", StringComparison.OrdinalIgnoreCase)) entregados.Add(pedido.Trim());
                string guia = Convert.ToString(fila["NumeroEntrega"]);
                if (!string.IsNullOrWhiteSpace(guia)) guias.Add(guia.Trim());
            }
            resultado.Pedidos = pedidos.Count; resultado.Guias = guias.Count; resultado.Remitidos = remitidos.Count; resultado.Entregados = entregados.Count;
            return resultado;
        }

        private sealed class ResumenPdf
        {
            public int Pedidos; public int Guias; public int Remitidos; public int Entregados;
        }

        protected void btnExportarExcel_Click(object sender, EventArgs e)
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId)) return;
            int dia;
            int? diaSeleccionado = int.TryParse(ddlDia.SelectedValue, out dia) ? (int?)dia : null;
            ExportacionExcel.Exportar(this, ConstruirResumenDiario(cicloId, diaSeleccionado),
                "Indicadores_" + ddlPrograma.SelectedItem.Text + "_" + ddlCiclo.SelectedItem.Text.Replace("/", "-"),
                new ExportacionExcel.Columna("Dia", "Día"),
                new ExportacionExcel.Columna("Fecha", "Fecha planificada"),
                new ExportacionExcel.Columna("Pedidos", "Pedidos"),
                new ExportacionExcel.Columna("Guias", "Guías generadas"),
                new ExportacionExcel.Columna("Remitidos", "Remitidos"),
                new ExportacionExcel.Columna("Entregados", "Entregados"),
                new ExportacionExcel.Columna("Pendientes", "Sin guía generada"),
                new ExportacionExcel.Columna("Avance", "Avance entrega"),
                new ExportacionExcel.Columna("EnFecha", "Remitos en fecha"),
                new ExportacionExcel.Columna("FueraFecha", "Remitos fuera de fecha"),
                new ExportacionExcel.Columna("PendienteRemito", "Pendientes de remito"));
        }

        private void ActualizarFiltrosDinamicos(string controlModificado)
        {
            if (string.Equals(controlModificado, ddlPrograma.UniqueID, StringComparison.Ordinal))
            {
                CargarCiclos();
                CargarDias();
            }
            else if (string.Equals(controlModificado, ddlCiclo.UniqueID, StringComparison.Ordinal))
            {
                CargarDias();
            }

            CargarIndicadores();
        }

        private void ActualizarComparacionDinamica(string controlModificado)
        {
            if (string.Equals(controlModificado, ddlProgramaComparacion.UniqueID, StringComparison.Ordinal))
                CargarCiclosComparacion();

            CargarComparacion();
        }

        private void CargarProgramas()
        {
            ddlPrograma.DataSource = programaNegocio.ListarActivos();
            ddlPrograma.DataTextField = "Nombre";
            ddlPrograma.DataValueField = "Id";
            ddlPrograma.DataBind();
            ddlPrograma.Items.Insert(0, new ListItem("Seleccione...", ""));
        }

        // La pantalla debe iniciar igual que Seguimiento: Beta como programa
        // predeterminado, o el primer programa disponible si Beta no existe.
        private void SeleccionarProgramaInicial()
        {
            ListItem beta = ddlPrograma.Items.FindByText("Beta");
            if (beta != null)
            {
                ddlPrograma.ClearSelection();
                beta.Selected = true;
                return;
            }

            if (ddlPrograma.Items.Count > 1)
                ddlPrograma.SelectedIndex = 1;
        }

        private void CargarCiclos()
        {
            ddlCiclo.Items.Clear();
            int programaId;
            if (!int.TryParse(ddlPrograma.SelectedValue, out programaId))
            {
                ddlCiclo.Items.Add(new ListItem("Seleccione...", ""));
                return;
            }

            ddlCiclo.DataSource = cicloNegocio.ListarActivosPorPrograma(programaId);
            ddlCiclo.DataTextField = "FechaInicio";
            ddlCiclo.DataValueField = "Id";
            ddlCiclo.DataTextFormatString = "{0:dd/MM/yyyy}";
            ddlCiclo.DataBind();
            ddlCiclo.Items.Insert(0, new ListItem("Seleccione...", ""));
            if (ddlCiclo.Items.Count > 1) ddlCiclo.SelectedIndex = 1;
        }

        private void CargarDias()
        {
            ddlDia.Items.Clear();
            ddlDia.Items.Add(new ListItem("Todo el ciclo", ""));
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId)) return;
            foreach (DataRow fila in pedidosNegocio.ListarDiasPlanificados(cicloId).Rows)
            {
                string texto = "Día " + fila["DiaPlanificado"];
                if (fila["FechaPlanificada"] != DBNull.Value)
                    texto += " - " + Convert.ToDateTime(fila["FechaPlanificada"]).ToString("dd/MM/yyyy");
                ddlDia.Items.Add(new ListItem(texto, Convert.ToString(fila["DiaPlanificado"])));
            }
        }

        private void CargarProgramasComparacion()
        {
            ddlProgramaComparacion.DataSource = programaNegocio.ListarActivos();
            ddlProgramaComparacion.DataTextField = "Nombre";
            ddlProgramaComparacion.DataValueField = "Id";
            ddlProgramaComparacion.DataBind();

            ListItem programaActual = ddlProgramaComparacion.Items.FindByValue(ddlPrograma.SelectedValue);
            if (programaActual != null)
            {
                ddlProgramaComparacion.ClearSelection();
                programaActual.Selected = true;
            }
        }

        private void CargarCiclosComparacion()
        {
            ddlCicloAComparacion.Items.Clear();
            ddlCicloBComparacion.Items.Clear();

            int programaId;
            if (!int.TryParse(ddlProgramaComparacion.SelectedValue, out programaId))
                return;

            IList<SeguimientoCiclos.Dominio.Ciclo> ciclos =
                cicloNegocio.ListarActivosPorPrograma(programaId);
            CargarListaCiclosComparacion(ddlCicloAComparacion, ciclos);
            CargarListaCiclosComparacion(ddlCicloBComparacion, ciclos);

            if (ddlCicloAComparacion.Items.Count > 0)
                ddlCicloAComparacion.SelectedIndex = 0;
            if (ddlCicloBComparacion.Items.Count > 1)
                ddlCicloBComparacion.SelectedIndex = 1;
        }

        private static void CargarListaCiclosComparacion(
            DropDownList lista,
            IList<SeguimientoCiclos.Dominio.Ciclo> ciclos)
        {
            lista.DataSource = ciclos;
            lista.DataTextField = "FechaInicio";
            lista.DataValueField = "Id";
            lista.DataTextFormatString = "{0:dd/MM/yyyy}";
            lista.DataBind();
        }

        private void CargarComparacion()
        {
            int cicloAId;
            int cicloBId;
            if (!int.TryParse(ddlCicloAComparacion.SelectedValue, out cicloAId) ||
                !int.TryParse(ddlCicloBComparacion.SelectedValue, out cicloBId) ||
                cicloAId == cicloBId)
            {
                pnlComparacion.Visible = false;
                pnlComparacionSinCiclos.Visible = true;
                return;
            }

            SeguimientoCiclos.Dominio.Ciclo cicloA = cicloNegocio.ObtenerPorId(cicloAId);
            SeguimientoCiclos.Dominio.Ciclo cicloB = cicloNegocio.ObtenerPorId(cicloBId);
            if (cicloA == null || cicloB == null || cicloA.ProgramaId != cicloB.ProgramaId)
            {
                pnlComparacion.Visible = false;
                pnlComparacionSinCiclos.Visible = true;
                return;
            }

            pnlComparacionSinCiclos.Visible = false;
            pnlComparacion.Visible = true;
            MostrarComparacionCiclo(
                cicloA,
                CalcularCumplimiento(cicloAId),
                lblTituloCicloA,
                lblEnFechaA,
                lblFueraFechaA,
                lblPendienteA,
                barraEnFechaA,
                barraFueraFechaA,
                barraPendienteA);
            MostrarComparacionCiclo(
                cicloB,
                CalcularCumplimiento(cicloBId),
                lblTituloCicloB,
                lblEnFechaB,
                lblFueraFechaB,
                lblPendienteB,
                barraEnFechaB,
                barraFueraFechaB,
                barraPendienteB);
        }

        private CumplimientoCiclo CalcularCumplimiento(int cicloId)
        {
            DataTable tabla = pedidosNegocio.ListarSeguimiento(cicloId, null, "", "", "", "", "");
            return CalcularCumplimiento(tabla);
        }

        private static CumplimientoCiclo CalcularCumplimiento(DataTable tabla)
        {
            ISet<string> pedidosProcesados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CumplimientoCiclo resultado = new CumplimientoCiclo();

            foreach (DataRow fila in tabla.Rows)
            {
                string pedido = Convert.ToString(fila["NumeroPedidoMulti"]);
                if (string.IsNullOrWhiteSpace(pedido))
                    pedido = Convert.ToString(fila["Pedido"]);
                if (string.IsNullOrWhiteSpace(pedido) || !pedidosProcesados.Add(pedido.Trim()))
                    continue;

                resultado.Total++;
                if (fila["FechaRemito"] == DBNull.Value)
                {
                    resultado.Pendientes++;
                    continue;
                }

                DateTime fechaRemito = Convert.ToDateTime(fila["FechaRemito"]).Date;
                if (fila["FechaPlanificada"] != DBNull.Value &&
                    fechaRemito <= Convert.ToDateTime(fila["FechaPlanificada"]).Date)
                    resultado.EnFecha++;
                else
                    resultado.FueraDeFecha++;
            }

            return resultado;
        }

        private static void MostrarComparacionCiclo(
            SeguimientoCiclos.Dominio.Ciclo ciclo,
            CumplimientoCiclo cumplimiento,
            Label titulo,
            Label enFecha,
            Label fueraFecha,
            Label pendiente,
            HtmlGenericControl barraEnFecha,
            HtmlGenericControl barraFueraFecha,
            HtmlGenericControl barraPendiente)
        {
            titulo.Text = ciclo.ProgramaNombre + " - " + ciclo.FechaInicio.ToString("dd/MM/yyyy");
            enFecha.Text = cumplimiento.EnFecha + " (" + Porcentaje(cumplimiento.EnFecha, cumplimiento.Total) + ")";
            fueraFecha.Text = cumplimiento.FueraDeFecha + " (" + Porcentaje(cumplimiento.FueraDeFecha, cumplimiento.Total) + ")";
            pendiente.Text = cumplimiento.Pendientes + " (" + Porcentaje(cumplimiento.Pendientes, cumplimiento.Total) + ")";
            AsignarAnchoBarra(barraEnFecha, cumplimiento.EnFecha, cumplimiento.Total);
            AsignarAnchoBarra(barraFueraFecha, cumplimiento.FueraDeFecha, cumplimiento.Total);
            AsignarAnchoBarra(barraPendiente, cumplimiento.Pendientes, cumplimiento.Total);
        }

        private static void AsignarAnchoBarra(HtmlGenericControl barra, int valor, int total)
        {
            decimal porcentaje = total == 0 ? 0 : Math.Round((decimal)valor * 100 / total, 2);
            barra.Style["width"] = porcentaje.ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        private void CargarIndicadores()
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                pnlSinCiclo.Visible = true;
                pnlIndicadores.Visible = false;
                pnlCumplimiento.Visible = false;
                gvResumenDiario.DataSource = null;
                gvResumenDiario.DataBind();
                return;
            }

            pnlSinCiclo.Visible = false;
            pnlIndicadores.Visible = true;
            int dia;
            int? diaSeleccionado = int.TryParse(ddlDia.SelectedValue, out dia) ? (int?)dia : null;
            DataTable tabla = pedidosNegocio.ListarSeguimiento(cicloId, diaSeleccionado, "", "", "", "", "");
            MostrarResumen(tabla);
            MostrarCumplimiento(CalcularCumplimiento(tabla));
            CargarResumenDiario(cicloId, diaSeleccionado);
        }

        private void MostrarCumplimiento(CumplimientoCiclo cumplimiento)
        {
            pnlCumplimiento.Visible = true;
            lblRemitosEnFecha.Text = cumplimiento.EnFecha.ToString();
            lblPorcentajeEnFecha.Text = Porcentaje(cumplimiento.EnFecha, cumplimiento.Total);
            lblRemitosFueraFecha.Text = cumplimiento.FueraDeFecha.ToString();
            lblPorcentajeFueraFecha.Text = Porcentaje(cumplimiento.FueraDeFecha, cumplimiento.Total);
            lblPendientesRemito.Text = cumplimiento.Pendientes.ToString();
            lblPorcentajeRemitido.Text = Porcentaje(
                cumplimiento.EnFecha + cumplimiento.FueraDeFecha,
                cumplimiento.Total);
            lblDonaPorcentaje.Text = Porcentaje(cumplimiento.EnFecha, cumplimiento.Total);

            decimal enFecha = ObtenerPorcentaje(cumplimiento.EnFecha, cumplimiento.Total);
            decimal fueraFecha = ObtenerPorcentaje(cumplimiento.FueraDeFecha, cumplimiento.Total);
            decimal pendiente = Math.Max(0, 100 - enFecha - fueraFecha);
            graficoDona.Style["background"] = string.Format(
                CultureInfo.InvariantCulture,
                "conic-gradient(var(--cumplimiento-en-fecha) 0 {0}%, var(--cumplimiento-fuera-fecha) {0}% {1}%, var(--cumplimiento-pendiente) {1}% {2}%)",
                enFecha,
                enFecha + fueraFecha,
                enFecha + fueraFecha + pendiente);
        }

        private void MostrarResumen(DataTable tabla)
        {
            ISet<string> pedidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> remitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> entregados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> guias = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in tabla.Rows)
            {
                string pedido = Convert.ToString(fila["NumeroPedidoMulti"]);
                if (string.IsNullOrWhiteSpace(pedido)) continue;
                pedidos.Add(pedido);
                if (!string.IsNullOrWhiteSpace(Convert.ToString(fila["Remito"]))) remitidos.Add(pedido);
                if (string.Equals(Convert.ToString(fila["EstadoGuia"]).Trim(), "E", StringComparison.OrdinalIgnoreCase)) entregados.Add(pedido);
                string guia = Convert.ToString(fila["NumeroEntrega"]);
                if (!string.IsNullOrWhiteSpace(guia)) guias.Add(guia.Trim());
            }
            int total = pedidos.Count;
            lblPedidos.Text = total.ToString();
            lblGuias.Text = guias.Count.ToString();
            lblRemitidos.Text = remitidos.Count.ToString();
            lblEntregados.Text = entregados.Count.ToString();
            lblSinGuia.Text = (total - guias.Count).ToString();
            lblPorcentajeRemitidos.Text = Porcentaje(remitidos.Count, total) + " de los pedidos";
            lblPorcentajeEntregados.Text = Porcentaje(entregados.Count, total) + " de los pedidos";
            lblAvance.Text = Porcentaje(entregados.Count, total);
        }

        private void CargarResumenDiario(int cicloId, int? diaSeleccionado)
        {
            DataTable resultado = ConstruirResumenDiario(cicloId, diaSeleccionado);
            gvResumenDiario.DataSource = resultado;
            gvResumenDiario.DataBind();
            CargarGraficoDiario(resultado);
        }

        private DataTable ConstruirResumenDiario(int cicloId, int? diaSeleccionado)
        {
            DataTable resultado = new DataTable();
            resultado.Columns.Add("Dia", typeof(int));
            resultado.Columns.Add("Fecha", typeof(DateTime));
            resultado.Columns.Add("Pedidos", typeof(int));
            resultado.Columns.Add("Guias", typeof(int));
            resultado.Columns.Add("Remitidos", typeof(int));
            resultado.Columns.Add("Entregados", typeof(int));
            resultado.Columns.Add("Pendientes", typeof(int));
            resultado.Columns.Add("Avance", typeof(string));
            resultado.Columns.Add("EnFecha", typeof(int));
            resultado.Columns.Add("FueraFecha", typeof(int));
            resultado.Columns.Add("PendienteRemito", typeof(int));
            foreach (DataRow filaDia in pedidosNegocio.ListarDiasPlanificados(cicloId).Rows)
            {
                int dia = Convert.ToInt32(filaDia["DiaPlanificado"]);
                if (diaSeleccionado.HasValue && dia != diaSeleccionado.Value)
                    continue;

                DataTable tablaDia = pedidosNegocio.ListarSeguimiento(cicloId, dia, "", "", "", "", "");
                ISet<string> pedidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                ISet<string> remitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                ISet<string> entregados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                ISet<string> guias = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow fila in tablaDia.Rows)
                {
                    string pedido = Convert.ToString(fila["NumeroPedidoMulti"]);
                    if (string.IsNullOrWhiteSpace(pedido)) continue;
                    pedidos.Add(pedido);
                    if (!string.IsNullOrWhiteSpace(Convert.ToString(fila["Remito"]))) remitidos.Add(pedido);
                    if (string.Equals(Convert.ToString(fila["EstadoGuia"]).Trim(), "E", StringComparison.OrdinalIgnoreCase)) entregados.Add(pedido);
                    string guia = Convert.ToString(fila["NumeroEntrega"]);
                    if (!string.IsNullOrWhiteSpace(guia)) guias.Add(guia.Trim());
                }
                CumplimientoCiclo cumplimientoDia = CalcularCumplimiento(tablaDia);
                DataRow filaResultado = resultado.NewRow();
                filaResultado["Dia"] = dia;
                filaResultado["Fecha"] = filaDia["FechaPlanificada"];
                filaResultado["Pedidos"] = pedidos.Count;
                filaResultado["Guias"] = guias.Count;
                filaResultado["Remitidos"] = remitidos.Count;
                filaResultado["Entregados"] = entregados.Count;
                filaResultado["Pendientes"] = pedidos.Count - guias.Count;
                filaResultado["Avance"] = Porcentaje(entregados.Count, pedidos.Count);
                filaResultado["EnFecha"] = cumplimientoDia.EnFecha;
                filaResultado["FueraFecha"] = cumplimientoDia.FueraDeFecha;
                filaResultado["PendienteRemito"] = cumplimientoDia.Pendientes;
                resultado.Rows.Add(filaResultado);
            }
            return resultado;
        }

        private void CargarGraficoDiario(DataTable resumen)
        {
            StringBuilder html = new StringBuilder("<div class=\"grafico-diario\">");
            foreach (DataRow fila in resumen.Rows)
            {
                int total = Convert.ToInt32(fila["EnFecha"]) +
                    Convert.ToInt32(fila["FueraFecha"]) +
                    Convert.ToInt32(fila["PendienteRemito"]);
                decimal enFecha = ObtenerPorcentaje(Convert.ToInt32(fila["EnFecha"]), total);
                decimal fueraFecha = ObtenerPorcentaje(Convert.ToInt32(fila["FueraFecha"]), total);
                decimal pendiente = Math.Max(0, 100 - enFecha - fueraFecha);
                html.Append("<div class=\"grafico-dia-fila\"><span>Día ")
                    .Append(Convert.ToInt32(fila["Dia"]))
                    .Append("</span><div class=\"grafico-barra-apilada\" title=\"En fecha: ")
                    .Append(fila["EnFecha"]).Append(" | Fuera de fecha: ")
                    .Append(fila["FueraFecha"]).Append(" | Pendientes: ")
                    .Append(fila["PendienteRemito"]).Append("\">")
                    .Append("<i class=\"barra-en-fecha\" style=\"width:")
                    .Append(enFecha.ToString("0.##", CultureInfo.InvariantCulture)).Append("%\"></i>")
                    .Append("<i class=\"barra-fuera-fecha\" style=\"width:")
                    .Append(fueraFecha.ToString("0.##", CultureInfo.InvariantCulture)).Append("%\"></i>")
                    .Append("<i class=\"barra-pendiente\" style=\"width:")
                    .Append(pendiente.ToString("0.##", CultureInfo.InvariantCulture)).Append("%\"></i>")
                    .Append("</div><b>").Append(total).Append("</b></div>");
            }
            html.Append("</div>");
            ltGraficoDiario.Text = html.ToString();
        }

        private static string Porcentaje(int parte, int total)
        {
            return total == 0 ? "0%" : Math.Round((decimal)parte * 100 / total, 1).ToString("0.#") + "%";
        }

        private static decimal ObtenerPorcentaje(int parte, int total)
        {
            return total == 0 ? 0 : Math.Round((decimal)parte * 100 / total, 2);
        }

        private sealed class CumplimientoCiclo
        {
            public int Total { get; set; }
            public int EnFecha { get; set; }
            public int FueraDeFecha { get; set; }
            public int Pendientes { get; set; }
        }
    }
}
