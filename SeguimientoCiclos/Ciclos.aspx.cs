using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Ciclos : System.Web.UI.Page
    {
        private const string ClaveCicloPendienteEliminar = "CicloPendienteEliminar";
        private const string ClaveCicloSeleccionado = "CicloSeleccionadoId";
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();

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
                txtFechaInicio.Text = DateTime.Today.ToString("yyyy-MM-dd");
                ConfigurarRangoFecha();
                CargarPantalla();
            }
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            DateTime fechaInicio;
            int programaId;

            if (!int.TryParse(ddlPrograma.SelectedValue, out programaId) ||
                !DateTime.TryParseExact(
                    txtFechaInicio.Text,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out fechaInicio))
            {
                MostrarMensaje("Los datos ingresados no son válidos.", false);
                return;
            }

            try
            {
                cicloNegocio.Crear(programaId, fechaInicio);
                CargarCiclos();
                MostrarMensaje("El ciclo se creó correctamente.", true);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        protected void gvCiclos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (string.Equals(e.CommandName, "EliminarCiclo", StringComparison.Ordinal))
            {
                EliminarCiclo(e.CommandArgument);
                return;
            }

            if (!string.Equals(e.CommandName, "CambiarEstado", StringComparison.Ordinal))
            {
                return;
            }

            string[] argumentos = Convert.ToString(e.CommandArgument).Split('|');
            int cicloId;
            bool activoActual;

            if (argumentos.Length != 2 ||
                !int.TryParse(argumentos[0], out cicloId) ||
                !bool.TryParse(argumentos[1], out activoActual))
            {
                MostrarMensaje("No se pudo identificar el ciclo seleccionado.", false);
                return;
            }

            try
            {
                cicloNegocio.CambiarEstado(cicloId, !activoActual);
                CargarCiclos();
                MostrarMensaje("El estado del ciclo se actualizó correctamente.", true);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        protected void gvCiclos_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            Button btnEliminar = e.Row.FindControl("btnEliminar") as Button;
            int cicloId;
            int pendienteId;
            if (btnEliminar == null ||
                !int.TryParse(btnEliminar.CommandArgument, out cicloId) ||
                !int.TryParse(Convert.ToString(Session[ClaveCicloPendienteEliminar]), out pendienteId))
            {
                return;
            }

            if (cicloId == pendienteId)
            {
                btnEliminar.Text = "Confirmar eliminación";
                btnEliminar.CssClass = "btn btn-sm btn-danger ms-1";
            }
        }

        private void EliminarCiclo(object argumento)
        {
            int cicloId;
            if (!int.TryParse(Convert.ToString(argumento), out cicloId))
            {
                MostrarMensaje("No se pudo identificar el ciclo seleccionado.", false);
                return;
            }

            int pendienteId;
            if (!int.TryParse(
                    Convert.ToString(Session[ClaveCicloPendienteEliminar]),
                    out pendienteId) ||
                pendienteId != cicloId)
            {
                int pedidos = cicloNegocio.ContarPedidos(cicloId);
                Session[ClaveCicloPendienteEliminar] = cicloId;
                CargarCiclos();
                MostrarMensaje(
                    "Para confirmar, vuelva a hacer clic en 'Confirmar eliminación'.",
                    false);
                MostrarMensaje(
                    "Se eliminará el ciclo y " + pedidos +
                    " pedido(s) asociados. Haga clic otra vez en Confirmar eliminación.",
                    false);
                return;
            }

            try
            {
                string usuario = Context.User != null &&
                    Context.User.Identity != null &&
                    Context.User.Identity.IsAuthenticated
                        ? Context.User.Identity.Name
                        : "Usuario local";

                cicloNegocio.Eliminar(cicloId, usuario);
                Session.Remove(ClaveCicloPendienteEliminar);
                if (string.Equals(
                    Convert.ToString(Session[ClaveCicloSeleccionado]),
                    cicloId.ToString(CultureInfo.InvariantCulture),
                    StringComparison.Ordinal))
                {
                    Session.Remove(ClaveCicloSeleccionado);
                }
                CargarCiclos();
                MostrarMensaje("El ciclo se eliminó correctamente.", true);
            }
            catch (SqlException)
            {
                MostrarMensaje(
                    "El ciclo no puede eliminarse porque tiene información relacionada.",
                    false);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void CargarPantalla()
        {
            try
            {
                ddlPrograma.DataSource = programaNegocio.ListarActivos();
                ddlPrograma.DataTextField = "Nombre";
                ddlPrograma.DataValueField = "Id";
                ddlPrograma.DataBind();
                CargarCiclos();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void ConfigurarRangoFecha()
        {
            DateTime hoy = DateTime.Today;
            txtFechaInicio.Attributes["min"] =
                hoy.ToString("yyyy-MM-dd");
            txtFechaInicio.Attributes["max"] =
                new DateTime(hoy.Year, 12, 31).ToString("yyyy-MM-dd");
        }

        private void CargarCiclos()
        {
            gvCiclos.DataSource = cicloNegocio.Listar();
            gvCiclos.DataBind();
        }

        private void MostrarError(Exception ex)
        {
            if (ex is SqlException)
            {
                MostrarMensaje(
                    "No se pudo acceder a SQL Server. Verifique la cadena de conexión y ejecute el script BaseDatos/001_EstructuraInicial.sql.",
                    false);
                return;
            }

            MostrarMensaje(ex.Message, false);
        }

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = correcto ? "alert alert-success" : "alert alert-danger";
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }

        private bool EsAdministrador()
        {
            return Context.User != null && Context.User.IsInRole("Administrador");
        }
    }
}
