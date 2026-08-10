using System;
using System.Data.SqlClient;
using System.IO;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Dominio;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class ImportarPedidos : System.Web.UI.Page
    {
        private const int TamanioMaximo = 10 * 1024 * 1024;
        private const string ClaveCicloSeleccionado = "CicloSeleccionadoId";
        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPlanificacionNegocio importacionPlanificacionNegocio =
            new ImportacionPlanificacionNegocio();
        private readonly ImportacionPedidosNegocio importacionPedidosNegocio =
            new ImportacionPedidosNegocio();
        private readonly ImportacionTurnosNegocio importacionTurnosNegocio =
            new ImportacionTurnosNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarProgramas();
                SeleccionarProgramaBeta();
                CargarCiclos();
                RestringirTipoArchivoParaInvitado();
                ConfigurarTipoArchivo();
            }
        }

        protected void ddlPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarCiclos();
        }

        protected void ddlTipo_SelectedIndexChanged(object sender, EventArgs e)
        {
            ConfigurarTipoArchivo();
        }

        protected void ddlCiclo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarCicloSeleccionado();
        }

        protected void valArchivo_ServerValidate(
            object source,
            ServerValidateEventArgs args)
        {
            args.IsValid = fuArchivo.HasFile && EsArchivoValido();
        }

        protected void btnValidar_Click(object sender, EventArgs e)
        {
            ConfigurarTipoArchivo();
            Page.Validate("Importacion");
            if (!Page.IsValid)
            {
                MostrarMensaje("Revise los datos indicados.", false);
                return;
            }

            try
            {
                if ((ddlTipo.SelectedValue == "Planificacion" || ddlTipo.SelectedValue == "Turnos") && !EsAdministrador())
                {
                    MostrarMensaje("Solo el administrador puede importar la planificacion.", false);
                    return;
                }

                int programaId = Convert.ToInt32(ddlPrograma.SelectedValue);
                string programa = ddlPrograma.SelectedItem.Text;
                fuArchivo.FileContent.Position = 0;

                if (ddlTipo.SelectedValue == "Planificacion")
                {
                    int cantidad;
                    if (string.Equals(
                        programa, "Beta", StringComparison.OrdinalIgnoreCase))
                    {
                        cantidad = importacionPlanificacionNegocio.ImportarBeta(
                            programaId, fuArchivo.FileContent);
                    }
                    else if (string.Equals(
                        programa, "Austral", StringComparison.OrdinalIgnoreCase))
                    {
                        cantidad = importacionPlanificacionNegocio.ImportarAustral(
                            programaId, fuArchivo.FileContent);
                    }
                    else
                    {
                        MostrarMensaje(
                            "El programa no tiene un formato de planificacion configurado.",
                            false);
                        return;
                    }

                    MostrarMensaje(
                        "Planificacion importada correctamente. APM guardados: " +
                        cantidad + ".", true);
                    return;
                }

                int cicloId = Convert.ToInt32(ddlCiclo.SelectedValue);
                GuardarCicloSeleccionado();
                if (ddlTipo.SelectedValue == "Turnos")
                {
                    ResultadoImportacionTurnos turnos = importacionTurnosNegocio.Procesar(
                        cicloId, programaId, fuArchivo.FileContent);
                    MostrarMensaje(string.Format(
                        "Turnos actualizados: {0}. Pedidos no encontrados en el ciclo: {1}.",
                        turnos.TurnosActualizados, turnos.PedidosNoEncontrados), true);
                    return;
                }

                string nombreArchivo = Path.GetFileName(fuArchivo.FileName);
                ResultadoImportacion resultado =
                    string.Equals(
                        programa, "Austral", StringComparison.OrdinalIgnoreCase)
                    ? importacionPedidosNegocio.ProcesarAustral(
                        cicloId, programaId, nombreArchivo,
                        fuArchivo.FileContent)
                    : importacionPedidosNegocio.Procesar(
                        cicloId, programaId, nombreArchivo,
                        fuArchivo.FileContent);

                MostrarMensaje(
                    string.Format(
                        "Importacion completada: {0} filas, {1} pedidos y {2} detalles. " +
                        "Quedan {3} pedidos guardados en este ciclo.",
                        resultado.FilasProcesadas,
                        resultado.PedidosProcesados,
                        resultado.DetallesProcesados,
                        resultado.PedidosGuardadosEnCiclo),
                    true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        private void ConfigurarTipoArchivo()
        {
            bool requiereCiclo = ddlTipo.SelectedValue == "Pedidos" || ddlTipo.SelectedValue == "Turnos";
            valCiclo.Enabled = requiereCiclo;
            ddlCiclo.Enabled = true;
            lblCiclo.Text = requiereCiclo
                ? "Ciclo"
                : "Ciclo (opcional para el padrón)";
        }

        private void RestringirTipoArchivoParaInvitado()
        {
            if (EsAdministrador()) return;

            ddlTipo.Items.Clear();
            ddlTipo.Items.Add(new ListItem("Pedidos / Recetas / Guias", "Pedidos"));
        }

        private bool EsAdministrador()
        {
            return Context.User != null && Context.User.IsInRole("Administrador");
        }

        private bool EsArchivoValido()
        {
            string extension = Path.GetExtension(fuArchivo.FileName);
            if ((!extension.Equals(".xls", StringComparison.OrdinalIgnoreCase) &&
                 !extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) ||
                fuArchivo.PostedFile.ContentLength <= 0 ||
                fuArchivo.PostedFile.ContentLength > TamanioMaximo)
                return false;

            byte[] firma = new byte[4];
            Stream contenido = fuArchivo.FileContent;
            contenido.Position = 0;
            int leidos = contenido.Read(firma, 0, firma.Length);
            contenido.Position = 0;

            bool esXls = leidos == 4 &&
                         firma[0] == 0xD0 && firma[1] == 0xCF &&
                         firma[2] == 0x11 && firma[3] == 0xE0;
            bool esXlsx = leidos >= 2 &&
                          firma[0] == 0x50 && firma[1] == 0x4B;
            if (esXls || esXlsx) return true;

            if (extension.Equals(".xls", StringComparison.OrdinalIgnoreCase))
            {
                contenido.Position = 0;
                using (StreamReader lector = new StreamReader(
                    contenido,
                    System.Text.Encoding.GetEncoding(1252),
                    true,
                    1024,
                    true))
                {
                    char[] buffer = new char[512];
                    int cantidad = lector.Read(buffer, 0, buffer.Length);
                    string encabezado = new string(buffer, 0, cantidad)
                        .TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                    contenido.Position = 0;
                    bool esTextoSeparado = encabezado.StartsWith(
                        "NROPED;NROINT;FECHA;",
                        StringComparison.OrdinalIgnoreCase);
                    bool esTablaHtml =
                        encabezado.StartsWith(
                            "<TABLE",
                            StringComparison.OrdinalIgnoreCase) &&
                        encabezado.IndexOf(
                            "<TR",
                            StringComparison.OrdinalIgnoreCase) >= 0;
                    return esTextoSeparado || esTablaHtml;
                }
            }

            return false;
        }

        private void CargarProgramas()
        {
            try
            {
                ddlPrograma.DataSource = programaNegocio.ListarActivos();
                ddlPrograma.DataTextField = "Nombre";
                ddlPrograma.DataValueField = "Id";
                ddlPrograma.DataBind();
                ddlPrograma.Items.Insert(
                    0, new ListItem("Seleccione...", string.Empty));
            }
            catch (SqlException)
            {
                MostrarMensaje("No se pudo acceder a SQL Server.", false);
            }
        }

        private void CargarCiclos()
        {
            int programaId;
            int.TryParse(ddlPrograma.SelectedValue, out programaId);
            ddlCiclo.DataSource =
                cicloNegocio.ListarActivosPorPrograma(programaId);
            ddlCiclo.DataTextField = "FechaInicio";
            ddlCiclo.DataValueField = "Id";
            ddlCiclo.DataTextFormatString = "{0:dd/MM/yyyy}";
            ddlCiclo.DataBind();
            ddlCiclo.Items.Insert(
                0, new ListItem("Seleccione...", string.Empty));
            RestaurarCicloSeleccionado();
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

        private void GuardarCicloSeleccionado()
        {
            if (string.IsNullOrWhiteSpace(ddlCiclo.SelectedValue))
            {
                Session.Remove(ClaveCicloSeleccionado);
                return;
            }

            Session[ClaveCicloSeleccionado] = ddlCiclo.SelectedValue;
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

            if (ddlCiclo.Items.Count > 1)
            {
                ddlCiclo.SelectedIndex = 1;
            }
        }

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass =
                correcto ? "alert alert-success" : "alert alert-danger";
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }
    }
}
