using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Dominio;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Seguimiento : System.Web.UI.Page
    {
        // Declarados aquí porque este proyecto conserva archivos designer heredados
        // en codificación ANSI.
        protected Panel pnlModoReplanificacion;
        protected DropDownList ddlModoReplanificacion;
        protected TextBox txtFiltroApm;

        private const string ClaveCicloSeleccionado = "CicloSeleccionadoId";
        private const string ClaveProgramaSeleccionado = "ProgramaSeleccionadoId";
        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPedidosNegocio pedidosNegocio = new ImportacionPedidosNegocio();
        protected Panel pnlUltimaActualizacion;
        protected Label lblUltimaActualizacion;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Seguimiento es operativo: al volver a la página se debe consultar
            // la base y no reutilizar una grilla anterior del navegador.
            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));

            bool esAdministrador = EsAdministrador();
            pnlReplanificacion.Visible = esAdministrador;
            pnlModoReplanificacion.Visible = esAdministrador;
            pnlBotonReplanificar.Visible = esAdministrador;
            if (!IsPostBack)
            {
                CargarProgramas();
                RestaurarProgramaSeleccionado();
                CargarCiclos();
                CargarDias();
                CargarGrilla();
                CargarUltimaActualizacion();
                CargarAvisos();
            }
            else if (!string.IsNullOrWhiteSpace(Request.Form["filtroDinamico"]))
            {
                AplicarFiltros();
            }
        }
        protected void ddlPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarProgramaSeleccionado();
            LimpiarCicloSeleccionadoAnterior();
            ReiniciarPaginacion();
            CargarCiclos();
            CargarDias();
            CargarGrilla();
            CargarUltimaActualizacion();
            CargarAvisos();
        }

        protected void ddlCiclo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarCicloSeleccionado();
            ReiniciarPaginacion();
            CargarConfiguracionCiclo();
            CargarDias();
            CargarGrilla();
            CargarUltimaActualizacion();
        }

        protected void btnAplicarFiltros_Click(object sender, EventArgs e)
        {
            AplicarFiltros();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            ddlDia.SelectedIndex = 0;
            ddlRemito.SelectedIndex = 0;
            ddlEntrega.SelectedIndex = 0;
            ddlGuiaGestionada.SelectedIndex = 0;
            txtNumeroPedido.Text = string.Empty;
            txtNumeroGuia.Text = string.Empty;
            txtFiltroApm.Text = string.Empty;
            ReiniciarPaginacion();
            CargarGrilla();
            CargarUltimaActualizacion();
            CargarAvisos();
        }

        private void AplicarFiltros()
        {
            string diaSeleccionado = ddlDia.SelectedValue;
            GuardarProgramaSeleccionado();
            GuardarCicloSeleccionado();
            ReiniciarPaginacion();
            CargarCiclos();
            CargarConfiguracionCiclo();
            CargarDias();
            RestaurarDiaSeleccionado(diaSeleccionado);
            CargarGrilla();
            CargarUltimaActualizacion();
            CargarAvisos();
        }

        private void CargarUltimaActualizacion()
        {
            int cicloId;
            pnlUltimaActualizacion.Visible = false;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId)) return;

            DataTable tabla = pedidosNegocio.ObtenerUltimaImportacionRecetas(cicloId);
            if (tabla.Rows.Count == 0) return;
            DataRow fila = tabla.Rows[0];
            DateTime fecha = Convert.ToDateTime(fila["FechaCarga"]);
            int desfase;
            if (int.TryParse(ConfigurationManager.AppSettings["DesfaseHorarioServidor"], out desfase))
                fecha = fecha.AddHours(desfase);
            lblUltimaActualizacion.Text = fecha.ToString("dd/MM/yyyy HH:mm") + " · " +
                Server.HtmlEncode(Convert.ToString(fila["NombreArchivo"]));
            pnlUltimaActualizacion.Visible = true;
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

            int diasPlanificacion;
            if (!int.TryParse(txtDiasPlanificacion.Text, out diasPlanificacion) ||
                diasPlanificacion < 1 || diasPlanificacion > 365)
            {
                MostrarError("Indique entre 1 y 365 días para replanificar.");
                return;
            }

            try
            {
                string usuario = Context.User != null &&
                    Context.User.Identity != null &&
                    Context.User.Identity.IsAuthenticated
                        ? Context.User.Identity.Name
                        : "Usuario local";

                bool conservarCambios = string.Equals(
                    ddlModoReplanificacion.SelectedValue,
                    "Conservar",
                    StringComparison.OrdinalIgnoreCase);
                pedidosNegocio.Replanificar(cicloId, usuario, diasPlanificacion,
                    conservarCambios);
                ReiniciarPaginacion();
                CargarCiclos();
                CargarDias();
                ddlDia.SelectedIndex = 0;
                CargarGrilla();
                CargarAvisos();
                pnlMensaje.Visible = true;
                pnlMensaje.CssClass = "alert alert-success";
                lblMensaje.Text = conservarCambios
                    ? "La planificación se generó conservando los días manuales."
                    : "La planificación completa se generó correctamente.";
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
                ddlEntrega.SelectedValue,
                txtNumeroPedido.Text,
                txtNumeroGuia.Text,
                ddlGuiaGestionada.SelectedValue,
                txtFiltroApm.Text);
            tabla = OcultarApmSinPedidoAustral(tabla);

            List<ExportacionExcel.Columna> columnas =
                CrearColumnasExportacion();
            ExportacionExcel.Exportar(
                this,
                tabla,
                "Seguimiento_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                columnas.ToArray());
        }

        private void CargarProgramas()
        {
            ddlPrograma.DataSource = programaNegocio.ListarActivos();
            ddlPrograma.DataTextField = "Nombre";
            ddlPrograma.DataValueField = "Id";
            ddlPrograma.DataBind();
            ddlPrograma.Items.Insert(0, new ListItem("Seleccione...", string.Empty));
        }

        private void RestaurarProgramaSeleccionado()
        {
            string programaGuardado = Convert.ToString(
                Session[ClaveProgramaSeleccionado]);
            ListItem programa = string.IsNullOrWhiteSpace(programaGuardado)
                ? null
                : ddlPrograma.Items.FindByValue(programaGuardado);
            if (programa != null)
            {
                ddlPrograma.ClearSelection();
                programa.Selected = true;
                return;
            }

            ListItem beta = ddlPrograma.Items.FindByText("Beta");
            if (beta != null)
            {
                ddlPrograma.ClearSelection();
                beta.Selected = true;
            }
        }

        private void GuardarProgramaSeleccionado()
        {
            if (!string.IsNullOrWhiteSpace(ddlPrograma.SelectedValue))
                Session[ClaveProgramaSeleccionado] = ddlPrograma.SelectedValue;
        }

        private void CargarCiclos()
        {
            string programa = ddlPrograma.SelectedItem == null
                ? string.Empty
                : ddlPrograma.SelectedItem.Text;

            ddlCiclo.Items.Clear();
            ddlCiclo.Items.Add(new ListItem("Seleccione...", string.Empty));
            foreach (Ciclo ciclo in cicloNegocio.Listar())
            {
                if (ciclo.Activo && string.Equals(
                    ciclo.ProgramaNombre, programa,
                    StringComparison.OrdinalIgnoreCase))
                {
                    ddlCiclo.Items.Add(new ListItem(
                        ciclo.FechaInicio.ToString("dd/MM/yyyy"),
                        ciclo.Id.ToString()));
                }
            }
            RestaurarCicloSeleccionado();
            CargarConfiguracionCiclo();
        }

        private void GuardarCicloSeleccionado()
        {
            if (!string.IsNullOrWhiteSpace(ddlCiclo.SelectedValue))
            {
                Session[ObtenerClaveCicloSeleccionado()] = ddlCiclo.SelectedValue;
            }
        }

        private int ObtenerProgramaSeleccionadoId()
        {
            int programaId;
            string valorPosteado = Request.Form[ddlPrograma.UniqueID];
            string valor = string.IsNullOrWhiteSpace(valorPosteado)
                ? ddlPrograma.SelectedValue
                : valorPosteado;

            return int.TryParse(valor, out programaId) ? programaId : 0;
        }

        private void RestaurarCicloSeleccionado()
        {
            string cicloGuardado = Convert.ToString(
                Session[ObtenerClaveCicloSeleccionado()]);
            ListItem item = string.IsNullOrWhiteSpace(cicloGuardado)
                ? null
                : ddlCiclo.Items.FindByValue(cicloGuardado);
            if (item != null)
            {
                ddlCiclo.ClearSelection();
                item.Selected = true;
                return;
            }

            if (ddlCiclo.Items.Count > 1)
            {
                ddlCiclo.SelectedIndex = 1;
            }
        }

        private string ObtenerClaveCicloSeleccionado()
        {
            return ClaveCicloSeleccionado + "_" + ddlPrograma.SelectedValue;
        }

        private void LimpiarCicloSeleccionadoAnterior()
        {
            Session.Remove(ClaveCicloSeleccionado);
            Session.Remove(ObtenerClaveCicloSeleccionado());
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
            ConfigurarColumnasPorPrograma();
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
                    ddlEntrega.SelectedValue,
                    txtNumeroPedido.Text,
                    txtNumeroGuia.Text,
                    ddlGuiaGestionada.SelectedValue,
                    txtFiltroApm.Text);
                seguimiento = OcultarApmSinPedidoAustral(seguimiento);

                gvSeguimiento.DataSource = seguimiento;
                gvSeguimiento.DataBind();
                ActualizarIndicadores(seguimiento);
            }
            catch (SqlException)
            {
                MostrarError("No se pudo consultar el seguimiento.");
            }
        }

        private void ConfigurarColumnasPorPrograma()
        {
            // La planificación de Austral no usa analistas por ahora.
            gvSeguimiento.Columns[10].Visible = !EsProgramaAustral();
        }

        private bool EsProgramaAustral()
        {
            return ddlPrograma.SelectedItem != null &&
                string.Equals(
                    ddlPrograma.SelectedItem.Text,
                    "Austral",
                    StringComparison.OrdinalIgnoreCase);
        }

        private DataTable OcultarApmSinPedidoAustral(DataTable tabla)
        {
            if (!EsProgramaAustral() || tabla == null) return tabla;

            DataTable soloConPedidos = tabla.Clone();
            foreach (DataRow fila in tabla.Rows)
            {
                if (!string.IsNullOrWhiteSpace(
                    Convert.ToString(fila["NumeroPedidoMulti"])))
                    soloConPedidos.ImportRow(fila);
            }
            return soloConPedidos;
        }

        private List<ExportacionExcel.Columna> CrearColumnasExportacion()
        {
            List<ExportacionExcel.Columna> columnas =
                new List<ExportacionExcel.Columna>
                {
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
                    new ExportacionExcel.Columna("NumeroPedidoMulti", "NroPed"),
                    new ExportacionExcel.Columna("Pedido", "Pedido"),
                    new ExportacionExcel.Columna("Remito", "Nro. de remito"),
                    new ExportacionExcel.Columna("NumeroEntrega", "Nro. entrega"),
                    new ExportacionExcel.Columna("Estado", "Estado")
                };
            if (!EsProgramaAustral())
                columnas.Insert(10,
                    new ExportacionExcel.Columna("Analista", "Analista"));
            return columnas;
        }

        private void CargarAvisos()
        {
            pnlAvisos.Visible = false;
            lblAvisos.Text = string.Empty;

            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId)) return;

            IList<string> avisos = new List<string>();
            IList<Ciclo> simultaneos = cicloNegocio.ListarSimultaneos(cicloId);
            if (simultaneos.Count > 0)
            {
                IList<string> detalle = new List<string>();
                foreach (Ciclo ciclo in simultaneos)
                {
                    detalle.Add(Server.HtmlEncode(ciclo.ProgramaNombre) +
                        " (" + ciclo.FechaInicio.ToString("dd/MM") +
                        " al " + ciclo.FechaCierre.ToString("dd/MM") + ")");
                }
                avisos.Add("Hay ciclos activos en simultáneo: " +
                    string.Join(", ", detalle) + ".");
            }

            DateTime? finPlanificacion = pedidosNegocio.ObtenerFinPlanificacion(cicloId);
            if (finPlanificacion.HasValue)
            {
                int diasRestantes = (finPlanificacion.Value.Date - DateTime.Today).Days;
                if (diasRestantes >= 0 && diasRestantes <= 2)
                {
                    avisos.Add("La planificación termina el " +
                        finPlanificacion.Value.ToString("dd/MM/yyyy") +
                        ". Queda" + (diasRestantes == 1 ? " 1 día." :
                        "n " + diasRestantes + " días."));
                }
            }

            if (avisos.Count == 0) return;

            pnlAvisos.Visible = true;
            lblAvisos.Text = string.Join("<br />", avisos);
        }

        private void ActualizarIndicadores(DataTable seguimiento)
        {
            ISet<string> apms =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> apmsConPedido =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> pedidos =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> pedidosRemitidos =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> pedidosEntregados =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ISet<string> guiasGeneradas =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (seguimiento != null)
            {
                foreach (DataRow fila in seguimiento.Rows)
                {
                    string clienteCodigo = Convert.ToString(fila["ClienteCodigo"]);
                    if (!string.IsNullOrWhiteSpace(clienteCodigo))
                        apms.Add(clienteCodigo);

                    string numeroPedido =
                        Convert.ToString(fila["NumeroPedidoMulti"]);

                    if (string.IsNullOrWhiteSpace(numeroPedido))
                    {
                        continue;
                    }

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
                    string numeroEntrega = Convert.ToString(fila["NumeroEntrega"]);

                    if (tieneRemito)
                    {
                        pedidosRemitidos.Add(numeroPedido);
                    }

                    if (entregado)
                    {
                        pedidosEntregados.Add(numeroPedido);
                    }

                    if (!string.IsNullOrWhiteSpace(numeroEntrega))
                    {
                        guiasGeneradas.Add(numeroEntrega.Trim());
                    }
                }
            }

            int totalPedidos = pedidos.Count;
            int totalRemitidos = pedidosRemitidos.Count;
            int totalEntregados = pedidosEntregados.Count;

            lblTotalApm.Text = apms.Count.ToString();
            lblConPedido.Text = totalPedidos.ToString();
            lblGuiasGestionadas.Text = guiasGeneradas.Count.ToString();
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
