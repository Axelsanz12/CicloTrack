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
        private const string ClaveProgramaSeleccionado = "ProgramaSeleccionadoId";
        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPlanificacionNegocio importacionPlanificacionNegocio =
            new ImportacionPlanificacionNegocio();
        private readonly ImportacionPedidosNegocio importacionPedidosNegocio =
            new ImportacionPedidosNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarProgramas();
                RestringirProgramasParaCustomer();
                RestaurarProgramaSeleccionado();
                CargarCiclos();
                ConfigurarTipoArchivo();
            }
        }

        protected void ddlPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarProgramaSeleccionado();
            LimpiarCicloSeleccionadoAnterior();
            CargarCiclos();
            ConfigurarTipoArchivo();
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
                if (ddlTipo.SelectedValue != "Pedidos" &&
                    ddlTipo.SelectedValue != "Planificacion" &&
                    ddlTipo.SelectedValue != "ActualizarBaseBeta")
                {
                    MostrarMensaje("El tipo de archivo seleccionado no está habilitado.", false);
                    return;
                }

                if (ddlTipo.SelectedValue == "Planificacion" && !EsAdministrador())
                {
                    MostrarMensaje("Solo el administrador puede importar la planificacion.", false);
                    return;
                }

                int cicloId = Convert.ToInt32(ddlCiclo.SelectedValue);
                Ciclo cicloSeleccionado = cicloNegocio.ObtenerPorId(cicloId);
                if (cicloSeleccionado == null || !cicloSeleccionado.Activo)
                {
                    MostrarMensaje("El ciclo seleccionado no existe o está cerrado.", false);
                    return;
                }

                // El programa real se toma del ciclo. Así no dependemos de un
                // ID duplicado de Programas que tenga el mismo nombre (Beta/Austral).
                int programaId = cicloSeleccionado.ProgramaId;
                string programa = cicloSeleccionado.ProgramaNombre;
                if (ddlTipo.SelectedValue == "Planificacion" && string.Equals(
                    programa, "Beta", StringComparison.OrdinalIgnoreCase))
                {
                    MostrarMensaje(
                        "La planificación Beta se administra desde la página Planificación. " +
                        "Aquí solo se cargan recetas y guías.", false);
                    return;
                }
                if (ddlTipo.SelectedValue == "ActualizarBaseBeta" &&
                    !string.Equals(programa, "Beta", StringComparison.OrdinalIgnoreCase))
                {
                    MostrarMensaje("La actualización de la base solo está disponible para Beta.", false);
                    return;
                }
                if (EsCustomer() && !string.Equals(
                    programa, "Beta", StringComparison.OrdinalIgnoreCase))
                {
                    MostrarMensaje("El usuario customer solo puede importar recetas de Beta.", false);
                    return;
                }
                if (string.Equals(programa, "Beta", StringComparison.OrdinalIgnoreCase))
                    cicloNegocio.AsegurarBaseBeta(cicloId);
                fuArchivo.FileContent.Position = 0;

                if (ddlTipo.SelectedValue == "Planificacion")
                {
                    int cantidad;
                    if (string.Equals(
                        programa, "Austral", StringComparison.OrdinalIgnoreCase))
                    {
                        cantidad = importacionPlanificacionNegocio.ImportarAustral(
                            programaId, cicloId, fuArchivo.FileContent);
                    }
                    else
                    {
                        MostrarMensaje(
                            "El programa no tiene un formato de planificacion configurado.",
                            false);
                        return;
                    }

                    importacionPedidosNegocio.RegistrarImportacionPlanificacion(
                        cicloId,
                        Path.GetFileName(fuArchivo.FileName),
                        cantidad,
                        ObtenerUsuario());
                    MostrarMensaje(
                        "Planificacion importada correctamente. APM guardados: " +
                        cantidad + ".", true);
                    return;
                }

                if (ddlTipo.SelectedValue == "ActualizarBaseBeta")
                {
                    int cantidad = importacionPlanificacionNegocio.ActualizarBaseBetaDesdeExportacion(
                        programaId, cicloId, fuArchivo.FileContent);
                    importacionPedidosNegocio.RegistrarImportacionPlanificacion(
                        cicloId, Path.GetFileName(fuArchivo.FileName), cantidad, ObtenerUsuario());
                    MostrarMensaje(
                        "Base Beta actualizada: " + cantidad +
                        " APM. Se actualizó el ciclo seleccionado y la base para los próximos ciclos.", true);
                    return;
                }

                GuardarCicloSeleccionado();
                string nombreArchivo = Path.GetFileName(fuArchivo.FileName);
                ResultadoImportacion resultado =
                    string.Equals(
                        programa, "Austral", StringComparison.OrdinalIgnoreCase)
                    ? importacionPedidosNegocio.ProcesarAustral(
                        cicloId, programaId, nombreArchivo,
                        fuArchivo.FileContent, ObtenerUsuario())
                    : importacionPedidosNegocio.Procesar(
                        cicloId, programaId, nombreArchivo,
                        fuArchivo.FileContent, ObtenerUsuario());

                MostrarMensaje(
                    string.Format(
                        "Importacion completada: {0} filas, {1} pedidos y {2} detalles. " +
                        "Quedan {3} pedidos guardados en este ciclo." +
                        (resultado.PedidosFueraPlanificacion > 0
                            ? " Se ignoraron {4} pedidos fuera de la planificacion."
                            : string.Empty),
                        resultado.FilasProcesadas,
                        resultado.PedidosProcesados,
                        resultado.DetallesProcesados,
                        resultado.PedidosGuardadosEnCiclo,
                        resultado.PedidosFueraPlanificacion),
                    true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        private void ConfigurarTipoArchivo()
        {
            bool esBeta = ddlPrograma.SelectedItem != null && string.Equals(
                ddlPrograma.SelectedItem.Text, "Beta", StringComparison.OrdinalIgnoreCase);
            string tipoAnterior = ddlTipo.SelectedValue;

            ddlTipo.Items.Clear();
            if (EsAdministrador() && esBeta)
            {
                ddlTipo.Items.Add(new ListItem(
                    "Actualizar base Beta (Excel exportado)", "ActualizarBaseBeta"));
            }
            else if (EsAdministrador())
            {
                ddlTipo.Items.Add(new ListItem(
                    "Planificación (padrón inicial)", "Planificacion"));
            }
            ddlTipo.Items.Add(new ListItem("Pedidos / Recetas / Guías", "Pedidos"));

            ListItem tipoGuardado = ddlTipo.Items.FindByValue(tipoAnterior);
            if (tipoGuardado != null)
            {
                ddlTipo.ClearSelection();
                tipoGuardado.Selected = true;
            }

            valCiclo.Enabled = true;
            ddlCiclo.Enabled = true;
            lblCiclo.Text = "Ciclo";
        }

        private void RestringirProgramasParaCustomer()
        {
            if (!EsCustomer()) return;

            ListItem beta = ddlPrograma.Items.FindByText("Beta");
            ddlPrograma.Items.Clear();
            if (beta != null)
                ddlPrograma.Items.Add(beta);
            ddlPrograma.Enabled = false;
        }

        private bool EsAdministrador()
        {
            return Context.User != null && Context.User.IsInRole("Administrador");
        }

        private bool EsCustomer()
        {
            return Context.User != null && Context.User.IsInRole("Customer");
        }

        private string ObtenerUsuario()
        {
            return Context.User != null && Context.User.Identity != null &&
                Context.User.Identity.IsAuthenticated
                ? Context.User.Identity.Name
                : "Usuario local";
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
            string programa = ddlPrograma.SelectedItem == null
                ? string.Empty
                : ddlPrograma.SelectedItem.Text;

            ddlCiclo.Items.Clear();
            ddlCiclo.Items.Add(new ListItem("Seleccione...", string.Empty));
            foreach (Ciclo ciclo in cicloNegocio.Listar())
            {
                if (ciclo.Activo && string.Equals(
                    ciclo.ProgramaNombre,
                    programa,
                    StringComparison.OrdinalIgnoreCase))
                {
                    ddlCiclo.Items.Add(new ListItem(
                        ciclo.FechaInicio.ToString("dd/MM/yyyy"),
                        ciclo.Id.ToString()));
                }
            }
            RestaurarCicloSeleccionado();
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

        private int ObtenerProgramaSeleccionadoId()
        {
            int programaId;
            string valorPosteado = Request.Form[ddlPrograma.UniqueID];
            string valor = string.IsNullOrWhiteSpace(valorPosteado)
                ? ddlPrograma.SelectedValue
                : valorPosteado;

            return int.TryParse(valor, out programaId) ? programaId : 0;
        }

        private void GuardarCicloSeleccionado()
        {
            if (string.IsNullOrWhiteSpace(ddlCiclo.SelectedValue))
            {
                Session.Remove(ObtenerClaveCicloSeleccionado());
                return;
            }

            Session[ObtenerClaveCicloSeleccionado()] = ddlCiclo.SelectedValue;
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

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass =
                correcto ? "alert alert-success" : "alert alert-danger";
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }
    }
}
