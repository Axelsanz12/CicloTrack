using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Dominio;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Seguimiento : System.Web.UI.Page
    {
        private const string ClaveCicloSeleccionado = "CicloSeleccionadoId";
        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPedidosNegocio pedidosNegocio = new ImportacionPedidosNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            btnReplanificar.Visible = EsAdministrador();
            if (!IsPostBack)
            {
                CargarProgramas();
                SeleccionarProgramaBeta();
                CargarCiclos();
                CargarDias();
                CargarGrilla();
            }
            else if (!string.IsNullOrWhiteSpace(Request.Form["filtroDinamico"]))
            {
                AplicarFiltros();
            }
        }
        protected void ddlPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            ReiniciarPaginacion();
            CargarCiclos();
            CargarDias();
            CargarGrilla();
        }

        protected void ddlCiclo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarCicloSeleccionado();
            ReiniciarPaginacion();
            CargarConfiguracionCiclo();
            CargarDias();
            CargarGrilla();
        }

        protected void btnAplicarFiltros_Click(object sender, EventArgs e)
        {
            AplicarFiltros();
        }

        private void AplicarFiltros()
        {
            string diaSeleccionado = ddlDia.SelectedValue;
            GuardarCicloSeleccionado();
            ReiniciarPaginacion();
            CargarCiclos();
            CargarConfiguracionCiclo();
            CargarDias();
            RestaurarDiaSeleccionado(diaSeleccionado);
            CargarGrilla();
        }

        protected void gvSeguimiento_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSeguimiento.PageIndex = e.NewPageIndex;
            CargarGrilla();
        }

        protected void gvSeguimiento_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            string estado = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "Estado"));
            string clase = "estado-sin-pedido";
            if (string.Equals(estado, "Con pedido", StringComparison.OrdinalIgnoreCase))
                clase = "estado-con-pedido";
            else if (string.Equals(estado, "Remitido", StringComparison.OrdinalIgnoreCase))
                clase = "estado-remitido";
            else if (string.Equals(estado, "Entregado", StringComparison.OrdinalIgnoreCase))
                clase = "estado-entregado";

            e.Row.Cells[e.Row.Cells.Count - 1].CssClass = "estado-col " + clase;
        }

        protected void btnReplanificar_Click(object sender, EventArgs e)
        {
            if (!EsAdministrador())
            {
                MostrarError("Solo el administrador puede replanificar.");
                return;
            }

            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                MostrarError("Seleccione un ciclo e ingrese una capacidad válida.");
                return;
            }

            try
            {
                string usuario = Context.User != null &&
                    Context.User.Identity != null &&
                    Context.User.Identity.IsAuthenticated
                        ? Context.User.Identity.Name
                        : "Usuario local";

                pedidosNegocio.Replanificar(cicloId, usuario);
                ReiniciarPaginacion();
                CargarGrilla();
                pnlMensaje.Visible = true;
                pnlMensaje.CssClass = "alert alert-success";
                lblMensaje.Text = "La planificación se generó correctamente.";
            }
            catch (Exception ex)
            {
                MostrarError(ex.Message);
            }
        }

        protected void btnExportar_Click(object sender, EventArgs e)
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                MostrarError("Seleccione un ciclo.");
                return;
            }

            int dia;
            int? diaSeleccionado = int.TryParse(ddlDia.SelectedValue, out dia)
                ? (int?)dia
                : null;
            DataTable tabla = pedidosNegocio.ListarSeguimiento(
                cicloId,
                diaSeleccionado,
                ddlRemito.SelectedValue,
                ddlEntrega.SelectedValue);
            ExportacionExcel.Exportar(
                this,
                tabla,
                "Seguimiento_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                new ExportacionExcel.Columna("OrdenPlanificacion", "Orden"),
                new ExportacionExcel.Columna("DiaPlanificado", "Día planificado"),
                new ExportacionExcel.Columna("FechaPlanificada", "Fecha"),
                new ExportacionExcel.Columna("ClienteCodigo", "Cliente"),
                new ExportacionExcel.Columna("Fantasia", "APM"),
                new ExportacionExcel.Columna("TiempoEntregaHoras", "SLA (h)"),
                new ExportacionExcel.Columna("CantidadLineas", "Líneas"),
                new ExportacionExcel.Columna("CantidadTotal", "Cantidad"),
                new ExportacionExcel.Columna("Provincia", "Provincia"),
                new ExportacionExcel.Columna("Localidad", "Localidad"),
                new ExportacionExcel.Columna("Analista", "Analista"),
                new ExportacionExcel.Columna("NumeroPedidoMulti", "NroPed"),
                new ExportacionExcel.Columna("Remito", "Remito"),
                new ExportacionExcel.Columna("NumeroEntrega", "Entrega"),
                new ExportacionExcel.Columna("Estado", "Estado"));
        }

        private void CargarProgramas()
        {
            ddlPrograma.DataSource = programaNegocio.ListarActivos();
            ddlPrograma.DataTextField = "Nombre";
            ddlPrograma.DataValueField = "Id";
            ddlPrograma.DataBind();
            ddlPrograma.Items.Insert(0, new ListItem("Seleccione...", string.Empty));
        }

        private void SeleccionarProgramaBeta()
        {
            ListItem beta = ddlPrograma.Items.FindByText("Beta");
            if (beta != null)
            {
                ddlPrograma.ClearSelection();
                beta.Selected = true;
            }
        }

        private void CargarCiclos()
        {
            int programaId;
            int.TryParse(ddlPrograma.SelectedValue, out programaId);

            ddlCiclo.DataSource = cicloNegocio.ListarActivosPorPrograma(programaId);
            ddlCiclo.DataTextField = "FechaInicio";
            ddlCiclo.DataValueField = "Id";
            ddlCiclo.DataTextFormatString = "{0:dd/MM/yyyy}";
            ddlCiclo.DataBind();
            ddlCiclo.Items.Insert(0, new ListItem("Seleccione...", string.Empty));
            RestaurarCicloSeleccionado();
            CargarConfiguracionCiclo();
        }

        private void GuardarCicloSeleccionado()
        {
            if (!string.IsNullOrWhiteSpace(ddlCiclo.SelectedValue))
            {
                Session[ClaveCicloSeleccionado] = ddlCiclo.SelectedValue;
            }
        }

        private void RestaurarCicloSeleccionado()
        {
            string cicloGuardado = Convert.ToString(Session[ClaveCicloSeleccionado]);
            ListItem item = string.IsNullOrWhiteSpace(cicloGuardado)
                ? null
                : ddlCiclo.Items.FindByValue(cicloGuardado);
            if (item != null)
            {
                ddlCiclo.ClearSelection();
                item.Selected = true;
                return;
            }

            int programaId;
            int cicloConPedidos = int.TryParse(ddlPrograma.SelectedValue, out programaId)
                ? pedidosNegocio.ObtenerUltimoCicloConPedidos(programaId)
                : 0;
            item = ddlCiclo.Items.FindByValue(cicloConPedidos.ToString());
            if (item != null)
            {
                ddlCiclo.ClearSelection();
                item.Selected = true;
                Session[ClaveCicloSeleccionado] = item.Value;
                return;
            }

            if (ddlCiclo.Items.Count > 1)
            {
                ddlCiclo.SelectedIndex = 1;
            }
        }

        private void CargarConfiguracionCiclo()
        {
            int cicloId;
            Ciclo ciclo = int.TryParse(ddlCiclo.SelectedValue, out cicloId)
                ? cicloNegocio.ObtenerPorId(cicloId)
                : null;

            btnReplanificar.Enabled = ciclo != null;
            btnExportar.Enabled = ciclo != null;
        }

        private void CargarDias()
        {
            int cicloId;
            ddlDia.Items.Clear();
            ddlDia.Items.Add(new ListItem("Todos", string.Empty));
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId)) return;

            DataTable dias = pedidosNegocio.ListarDiasPlanificados(cicloId);
            foreach (DataRow fila in dias.Rows)
            {
                int dia = Convert.ToInt32(fila["DiaPlanificado"]);
                string texto = "Día " + dia;
                if (fila["FechaPlanificada"] != DBNull.Value)
                {
                    texto += " - " + Convert.ToDateTime(
                        fila["FechaPlanificada"]).ToString("dd/MM/yyyy");
                }
                ddlDia.Items.Add(new ListItem(texto, dia.ToString()));
            }
        }

        private void RestaurarDiaSeleccionado(string valor)
        {
            ListItem item = ddlDia.Items.FindByValue(valor ?? string.Empty);
            if (item == null) return;

            ddlDia.ClearSelection();
            item.Selected = true;
        }

        private void CargarGrilla()
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                gvSeguimiento.DataSource = null;
                gvSeguimiento.DataBind();
                ActualizarIndicadores(null);
                return;
            }
            try
            {
                int dia;
                int? diaSeleccionado = int.TryParse(ddlDia.SelectedValue, out dia)
                    ? (int?)dia
                    : null;

                DataTable seguimiento = pedidosNegocio.ListarSeguimiento(
                    cicloId,
                    diaSeleccionado,
                    ddlRemito.SelectedValue,
                    ddlEntrega.SelectedValue);

                gvSeguimiento.DataSource = seguimiento;
                gvSeguimiento.DataBind();
                ActualizarIndicadores(seguimiento);
            }
            catch (SqlException)
            {
                MostrarError("No se pudo consultar el seguimiento.");
            }
        }

        private void ActualizarIndicadores(DataTable seguimiento)
        {
            ISet<string> apmsConPedido =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> pedidos =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> pedidosRemitidos =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> pedidosEntregados =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (seguimiento != null)
            {
                foreach (DataRow fila in seguimiento.Rows)
                {
                    string numeroPedido =
                        Convert.ToString(fila["NumeroPedidoMulti"]);

                    if (string.IsNullOrWhiteSpace(numeroPedido))
                    {
                        continue;
                    }

                    string clienteCodigo = Convert.ToString(fila["ClienteCodigo"]);
                    if (!string.IsNullOrWhiteSpace(clienteCodigo))
                    {
                        apmsConPedido.Add(clienteCodigo);
                    }

                    pedidos.Add(numeroPedido);

                    bool tieneRemito =
                        fila["Remito"] != DBNull.Value &&
                        !string.IsNullOrWhiteSpace(Convert.ToString(fila["Remito"]));
                    bool entregado = string.Equals(
                        Convert.ToString(fila["EstadoGuia"]).Trim(),
                        "E",
                        StringComparison.OrdinalIgnoreCase);

                    if (tieneRemito)
                    {
                        pedidosRemitidos.Add(numeroPedido);
                    }

                    if (entregado)
                    {
                        pedidosEntregados.Add(numeroPedido);
                    }
                }
            }

            int totalPedidos = pedidos.Count;
            int totalRemitidos = pedidosRemitidos.Count;
            int totalEntregados = pedidosEntregados.Count;

            lblTotalApm.Text = apmsConPedido.Count.ToString();
            lblConPedido.Text = totalPedidos.ToString();
            lblSinPedido.Text = "0";
            lblRemitidos.Text = totalRemitidos.ToString();
            lblEntregados.Text = totalEntregados.ToString();
            lblPendientesEntrega.Text =
                (totalPedidos - totalEntregados).ToString();
            lblPorcentajeRemitidos.Text =
                Porcentaje(totalRemitidos, totalPedidos) + " de los pedidos";
            lblPorcentajeEntregados.Text =
                Porcentaje(totalEntregados, totalPedidos) + " de los pedidos";
        }

        private void ReiniciarPaginacion()
        {
            gvSeguimiento.PageIndex = 0;
        }

        private void MostrarError(string mensaje)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = "alert alert-danger";
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }

        private static string Porcentaje(int cantidad, int total)
        {
            if (total == 0)
            {
                return "0%";
            }

            return Math.Round(cantidad * 100m / total, 1).ToString("0.#") + "%";
        }

        private bool EsAdministrador()
        {
            return Context.User != null && Context.User.IsInRole("Administrador");
        }
    }
}
