using System;
using System.Data;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Dominio;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Planificacion : System.Web.UI.Page
    {
        private const string ClaveCicloSeleccionado = "CicloSeleccionadoId";
        protected Panel pnlMensaje;
        protected Label lblMensaje;
        protected DropDownList ddlPrograma;
        protected DropDownList ddlCiclo;
        protected GridView gvApms;
        protected TextBox txtFiltroApm;
        protected TextBox txtNuevoCodigo;
        protected TextBox txtNuevoFantasia;
        protected TextBox txtNuevoSla;
        protected TextBox txtNuevoCodigoPostal;
        protected TextBox txtNuevaProvincia;
        protected TextBox txtNuevaLocalidad;
        protected TextBox txtNuevaFrecuencia;
        protected DropDownList ddlNuevoAnalista;

        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPlanificacionNegocio planificacionNegocio =
            new ImportacionPlanificacionNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!EsAdministrador())
            {
                Response.Redirect("~/Inicio.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                CargarProgramas();
                CargarCiclos();
                CargarGrilla();
                CargarAnalistas();
            }
        }

        protected void ddlPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarCiclos();
            CargarGrilla();
            CargarAnalistas();
        }

        protected void ddlCiclo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarCicloSeleccionado();
            CargarGrilla();
            CargarAnalistas();
        }

        protected void btnFiltrarApm_Click(object sender, EventArgs e)
        {
            gvApms.PageIndex = 0;
            CargarGrilla();
        }

        protected void gvApms_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvApms.PageIndex = e.NewPageIndex;
            CargarGrilla();
        }

        protected void gvApms_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "GuardarApm", StringComparison.Ordinal) &&
                !string.Equals(e.CommandName, "EliminarApm", StringComparison.Ordinal)) return;

            int indice;
            int cicloId;
            if (!int.TryParse(e.CommandArgument.ToString(), out indice) ||
                !int.TryParse(ddlCiclo.SelectedValue, out cicloId) ||
                indice < 0 || indice >= gvApms.Rows.Count)
            {
                Mostrar("No se pudo identificar el APM.", false);
                return;
            }

            GridViewRow fila = gvApms.Rows[indice];
            int cicloApmId = Convert.ToInt32(gvApms.DataKeys[indice].Value);

            if (string.Equals(e.CommandName, "EliminarApm", StringComparison.Ordinal))
            {
                try
                {
                    planificacionNegocio.EliminarApmDelCiclo(cicloApmId, cicloId);
                    if (gvApms.Rows.Count == 1 && gvApms.PageIndex > 0)
                        gvApms.PageIndex--;
                    CargarGrilla();
                    CargarAnalistas();
                    Mostrar("APM eliminado de la base y de los ciclos sin pedidos.", true);
                }
                catch (Exception ex)
                {
                    Mostrar(ex.Message, false);
                }
                return;
            }

            int sla;
            int prioridad;
            int dia;
            TextBox txtSla = (TextBox)fila.FindControl("txtSla");
            TextBox txtFrecuencia = (TextBox)fila.FindControl("txtFrecuencia");
            TextBox txtAnalista = (TextBox)fila.FindControl("txtAnalista");
            TextBox txtPrioridad = (TextBox)fila.FindControl("txtPrioridad");
            TextBox txtDiaManual = (TextBox)fila.FindControl("txtDiaManual");

            if (!int.TryParse(txtSla.Text, out sla) ||
                !int.TryParse(txtPrioridad.Text, out prioridad))
            {
                Mostrar("SLA y prioridad deben ser números válidos.", false);
                return;
            }

            int? diaManual = int.TryParse(txtDiaManual.Text, out dia) ? (int?)dia : null;
            try
            {
                planificacionNegocio.ActualizarConfiguracionCiclo(cicloApmId, cicloId,
                    sla, txtFrecuencia.Text, txtAnalista.Text, prioridad, diaManual);
                CargarGrilla();
                Mostrar("APM actualizado en todos los ciclos del programa.", true);
            }
            catch (Exception ex)
            {
                Mostrar(ex.Message, false);
            }
        }

        protected void btnAgregarApm_Click(object sender, EventArgs e)
        {
            int cicloId;
            int sla;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId) ||
                !int.TryParse(txtNuevoSla.Text, out sla))
            {
                Mostrar("Seleccione ciclo e ingrese un SLA válido.", false);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtNuevoCodigoPostal.Text))
            {
                Mostrar("El código postal es obligatorio para agregar un APM.", false);
                return;
            }

            try
            {
                Ciclo ciclo = cicloNegocio.ObtenerPorId(cicloId);
                if (ciclo == null)
                    throw new InvalidOperationException("No se encontró el ciclo seleccionado.");
                var apm = new Apm
                {
                    // El día operativo se recalcula al replanificar. La tabla
                    // base no admite 0, por eso un APM manual inicia en día 1.
                    DiaPreparacion = 1,
                    ClienteCodigo = txtNuevoCodigo.Text,
                    Fantasia = txtNuevoFantasia.Text,
                    TiempoEntregaHoras = sla,
                    CodigoPostal = txtNuevoCodigoPostal.Text,
                    Provincia = txtNuevaProvincia.Text,
                    Localidad = txtNuevaLocalidad.Text,
                    FrecuenciaEntrega = txtNuevaFrecuencia.Text,
                    Analista = ddlNuevoAnalista.SelectedValue
                };
                planificacionNegocio.CrearApmEnCiclo(ciclo.ProgramaId, cicloId, apm,
                    0);
                CargarGrilla();
                CargarAnalistas();
                LimpiarNuevoApm();
                Mostrar("APM agregado al ciclo. Ya puede volver a importar la receta.", true);
            }
            catch (Exception ex)
            {
                Mostrar(ex.Message, false);
            }
        }

        protected void btnExportarPlanificacion_Click(object sender, EventArgs e)
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                Mostrar("Seleccione un ciclo para exportar.", false);
                return;
            }

            DataTable tabla = planificacionNegocio.ListarConfiguracionCiclo(cicloId, string.Empty);
            ExportacionExcel.Exportar(this, tabla,
                "Planificacion_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                new ExportacionExcel.Columna("DiaPreparacion", "Día de preparación"),
                new ExportacionExcel.Columna("CodigoPostal", "Código postal"),
                new ExportacionExcel.Columna("Provincia", "Provincia"),
                new ExportacionExcel.Columna("Localidad", "Localidad"),
                new ExportacionExcel.Columna("ClienteCodigo", "Cliente"),
                new ExportacionExcel.Columna("Fantasia", "APM"),
                new ExportacionExcel.Columna("TiempoEntregaHoras", "SLA (h)"),
                new ExportacionExcel.Columna("FrecuenciaEntrega", "Frecuencia"),
                new ExportacionExcel.Columna("Analista", "Analista"),
                new ExportacionExcel.Columna("DiaPlanificadoManual", "Día manual"));
        }

        private void CargarProgramas()
        {
            ddlPrograma.DataSource = programaNegocio.ListarActivos();
            ddlPrograma.DataTextField = "Nombre";
            ddlPrograma.DataValueField = "Id";
            ddlPrograma.DataBind();
        }

        private void CargarCiclos()
        {
            string programa = ddlPrograma.SelectedItem == null
                ? string.Empty : ddlPrograma.SelectedItem.Text;
            ddlCiclo.Items.Clear();
            ddlCiclo.Items.Add(new ListItem("Seleccione...", ""));
            foreach (Ciclo ciclo in cicloNegocio.Listar())
            {
                if (ciclo.Activo && string.Equals(ciclo.ProgramaNombre, programa,
                    StringComparison.OrdinalIgnoreCase))
                {
                    ddlCiclo.Items.Add(new ListItem(
                        ciclo.FechaInicio.ToString("dd/MM/yyyy"),
                        ciclo.Id.ToString()));
                }
            }
            string cicloGuardado = Convert.ToString(Session[ClaveCicloSeleccionado]);
            ListItem seleccionado = string.IsNullOrWhiteSpace(cicloGuardado)
                ? null : ddlCiclo.Items.FindByValue(cicloGuardado);
            if (seleccionado != null)
            {
                ddlCiclo.ClearSelection();
                seleccionado.Selected = true;
            }
            else if (ddlCiclo.Items.Count > 1)
            {
                // Sin una selección previa, se prefiere el ciclo más antiguo
                // de la lista para no saltar a una planificación futura.
                ddlCiclo.SelectedIndex = ddlCiclo.Items.Count - 1;
            }
        }

        private void CargarGrilla()
        {
            int cicloId;
            DataTable tabla = new DataTable();
            if (int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                tabla = planificacionNegocio.ListarConfiguracionCiclo(
                    cicloId, txtFiltroApm.Text);
            }
            gvApms.DataSource = tabla;
            gvApms.DataBind();
        }

        private void CargarAnalistas()
        {
            int cicloId;
            ddlNuevoAnalista.Items.Clear();
            ddlNuevoAnalista.Items.Add(new ListItem("Seleccione...", string.Empty));
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId)) return;

            ddlNuevoAnalista.DataSource = planificacionNegocio.ListarAnalistasCiclo(cicloId);
            ddlNuevoAnalista.DataTextField = "Analista";
            ddlNuevoAnalista.DataValueField = "Analista";
            ddlNuevoAnalista.DataBind();
            ddlNuevoAnalista.Items.Insert(0, new ListItem("Seleccione...", string.Empty));
        }

        private bool EsAdministrador()
        {
            return Context.User != null && Context.User.IsInRole("Administrador");
        }

        private void GuardarCicloSeleccionado()
        {
            if (string.IsNullOrWhiteSpace(ddlCiclo.SelectedValue))
                Session.Remove(ClaveCicloSeleccionado);
            else
                Session[ClaveCicloSeleccionado] = ddlCiclo.SelectedValue;
        }

        private void LimpiarNuevoApm()
        {
            txtNuevoCodigo.Text = string.Empty;
            txtNuevoFantasia.Text = string.Empty;
            txtNuevoSla.Text = string.Empty;
            txtNuevoCodigoPostal.Text = string.Empty;
            txtNuevaProvincia.Text = string.Empty;
            txtNuevaLocalidad.Text = string.Empty;
            txtNuevaFrecuencia.Text = string.Empty;
            ddlNuevoAnalista.ClearSelection();
        }

        private void Mostrar(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = correcto ? "alert alert-success" : "alert alert-danger";
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }
    }
}
