using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Turnos : System.Web.UI.Page
    {
        private const string NombrePrograma = "Beta";
        private const string ClaveCicloSeleccionado = "CicloSeleccionadoId";

        private readonly ProgramaNegocio programaNegocio = new ProgramaNegocio();
        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly TurnoNegocio turnoNegocio = new TurnoNegocio();
        private ISet<DateTime> feriados;

        private ISet<DateTime> Feriados
        {
            get
            {
                if (feriados == null)
                    feriados = turnoNegocio.ListarFeriados();
                return feriados;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarProgramas();
                CargarCiclos();
                CargarAnalistas();
                CargarDias();
                CargarGrilla();
            }
            else if (!string.IsNullOrWhiteSpace(Request.Form["turnoAutomatico"]))
            {
                GuardarTurnoAutomatico(Request.Form["turnoAutomatico"]);
            }
            else if (!string.IsNullOrWhiteSpace(Request.Form["filtroDinamico"]))
            {
                ActualizarFiltrosDinamicos(Request.Form["filtroDinamico"]);
            }
        }

        protected void ddlCiclo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuardarCicloSeleccionado();
            ReiniciarPaginacion();
            CargarAnalistas();
            CargarDias();
            CargarGrilla();
        }

        protected void filtro_SelectedIndexChanged(object sender, EventArgs e)
        {
            ReiniciarPaginacion();
            CargarGrilla();
        }

        private void ActualizarFiltrosDinamicos(string origen)
        {
            ReiniciarPaginacion();
            if (!string.IsNullOrWhiteSpace(origen) &&
                origen.EndsWith("ddlCiclo", StringComparison.Ordinal))
            {
                GuardarCicloSeleccionado();
                CargarAnalistas();
                CargarDias();
            }

            CargarGrilla();
        }

        protected void gvTurnos_PageIndexChanging(
            object sender,
            GridViewPageEventArgs e)
        {
            gvTurnos.PageIndex = e.NewPageIndex;
            CargarGrilla();
        }

        protected void gvTurnos_RowDataBound(
            object sender,
            GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            DataRowView datos = (DataRowView)e.Row.DataItem;
            string frecuencia = Convert.ToString(datos["FrecuenciaEntrega"]);
            DropDownList ddlFecha =
                (DropDownList)e.Row.FindControl("ddlFechaTurno");
            DropDownList ddlFranja =
                (DropDownList)e.Row.FindControl("ddlFranja");
            DropDownList ddlEstadoTurno =
                (DropDownList)e.Row.FindControl("ddlEstadoTurno");
            HiddenField hfFrecuencia =
                (HiddenField)e.Row.FindControl("hfFrecuencia");

            hfFrecuencia.Value = frecuencia;
            ddlFecha.Items.Add(new ListItem("Seleccione...", string.Empty));
            if (datos["FechaPlanificada"] != DBNull.Value)
            {
                DateTime fechaBase =
                    Convert.ToDateTime(datos["FechaPlanificada"]).Date;
                foreach (DateTime fecha in turnoNegocio.ObtenerFechasDisponibles(
                    frecuencia, fechaBase, Feriados, 12))
                {
                    ddlFecha.Items.Add(new ListItem(
                        fecha.ToString(
                            "dddd dd/MM/yyyy",
                            new CultureInfo("es-AR")),
                        fecha.ToString("yyyy-MM-dd")));
                }
            }

            ddlFranja.Items.Add(new ListItem("Seleccione...", string.Empty));
            foreach (string franja in turnoNegocio.ObtenerFranjas(frecuencia))
                ddlFranja.Items.Add(new ListItem(franja, franja));

            string fechaGuardada = datos["FechaTurno"] == DBNull.Value
                ? string.Empty
                : Convert.ToDateTime(datos["FechaTurno"]).ToString("yyyy-MM-dd");
            AgregarSiFalta(ddlFecha, fechaGuardada, fechaGuardada);
            SeleccionarSiExiste(ddlFecha, fechaGuardada);

            string franjaGuardada = Convert.ToString(datos["FranjaHoraria"]);
            AgregarSiFalta(ddlFranja, franjaGuardada, franjaGuardada);
            SeleccionarSiExiste(ddlFranja, franjaGuardada);
            SeleccionarSiExiste(
                ddlEstadoTurno,
                Convert.ToString(datos["EstadoTurno"]));

            bool entregado = string.Equals(
                Convert.ToString(datos["EstadoTurno"]).Trim(),
                "Entregado",
                StringComparison.OrdinalIgnoreCase);
            if (entregado)
            {
                ddlFecha.Enabled = false;
                ddlFranja.Enabled = false;
                ddlEstadoTurno.Enabled = false;
            }
        }

        private void GuardarTurnoDeFila(int pedidoId, GridViewRow fila)
        {
            DropDownList ddlFecha =
                (DropDownList)fila.FindControl("ddlFechaTurno");
            DropDownList ddlFranja =
                (DropDownList)fila.FindControl("ddlFranja");
            DropDownList ddlEstadoTurno =
                (DropDownList)fila.FindControl("ddlEstadoTurno");
            HiddenField hfFrecuencia =
                (HiddenField)fila.FindControl("hfFrecuencia");

            DateTime fecha;
            DateTime? fechaTurno = DateTime.TryParseExact(
                ddlFecha.SelectedValue,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out fecha)
                    ? (DateTime?)fecha
                    : null;

            try
            {
                turnoNegocio.Guardar(
                    pedidoId,
                    fechaTurno,
                    ddlFranja.SelectedValue,
                    ddlEstadoTurno.SelectedValue,
                    hfFrecuencia.Value,
                    Feriados);
                CargarGrilla();
                MostrarMensaje("El turno se actualizó automáticamente.", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        private void GuardarTurnoAutomatico(string controlId)
        {
            foreach (GridViewRow fila in gvTurnos.Rows)
            {
                DropDownList fecha = (DropDownList)fila.FindControl("ddlFechaTurno");
                DropDownList franja = (DropDownList)fila.FindControl("ddlFranja");
                DropDownList estado = (DropDownList)fila.FindControl("ddlEstadoTurno");
                if ((fecha != null && fecha.UniqueID == controlId) ||
                    (franja != null && franja.UniqueID == controlId) ||
                    (estado != null && estado.UniqueID == controlId))
                {
                    int pedidoId = Convert.ToInt32(gvTurnos.DataKeys[fila.RowIndex].Value);
                    GuardarTurnoDeFila(pedidoId, fila);
                    return;
                }
            }

            MostrarMensaje("No se pudo identificar el turno a actualizar.", false);
        }

        protected void btnExportar_Click(object sender, EventArgs e)
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                MostrarMensaje("Seleccione un ciclo.", false);
                return;
            }

            DataTable tabla = turnoNegocio.ListarParaExportar(
                cicloId,
                ddlAnalista.SelectedValue,
                ddlEstado.SelectedValue,
                ObtenerDiaSeleccionado());
            ExportacionExcel.Exportar(
                this,
                tabla,
                "Turnos_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                new ExportacionExcel.Columna("NroPed", "NroPed"),
                new ExportacionExcel.Columna("Fecha", "Fecha"),
                new ExportacionExcel.Columna("Fantasia", "Fantasia"),
                new ExportacionExcel.Columna("Direccion", "Direccion"),
                new ExportacionExcel.Columna("Localidad", "Localidad"),
                new ExportacionExcel.Columna("CodPost", "CodPost"),
                new ExportacionExcel.Columna("Sucursal", "Sucursal"),
                new ExportacionExcel.Columna("Provincia", "Provincia"),
                new ExportacionExcel.Columna("Remito", "Remito"),
                new ExportacionExcel.Columna("FechaRemito", "Fecha remito"),
                new ExportacionExcel.Columna("EstadoRem", "EstadoRem"),
                new ExportacionExcel.Columna("NroEntrega", "Nro Entrega"),
                new ExportacionExcel.Columna("FechaGuia", "Fecha guía"),
                new ExportacionExcel.Columna("EstadoTurno", "Estado"),
                new ExportacionExcel.Columna("Cantidad", "Cant"),
                new ExportacionExcel.Columna("Descripcion", "Descrip"),
                new ExportacionExcel.Columna("Turno", "Turno"),
                new ExportacionExcel.Columna("Horario", "Horario"),
                new ExportacionExcel.Columna("Analista", "Analista"),
                new ExportacionExcel.Columna("Frecuencia", "Frecuencia"),
                new ExportacionExcel.Columna("Observaciones", "Observaciones"));
        }

        private void CargarProgramas()
        {
            var programasBeta = new List<SeguimientoCiclos.Dominio.Programa>();
            foreach (var programa in programaNegocio.ListarActivos())
            {
                if (string.Equals(
                    programa.Nombre,
                    NombrePrograma,
                    StringComparison.OrdinalIgnoreCase))
                {
                    programasBeta.Add(programa);
                }
            }

            ddlPrograma.DataSource = programasBeta;
            ddlPrograma.DataTextField = "Nombre";
            ddlPrograma.DataValueField = "Id";
            ddlPrograma.DataBind();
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
        }

        private void CargarAnalistas()
        {
            int cicloId;
            int.TryParse(ddlCiclo.SelectedValue, out cicloId);
            ddlAnalista.DataSource = turnoNegocio.ListarAnalistas(cicloId);
            ddlAnalista.DataTextField = "Analista";
            ddlAnalista.DataValueField = "Analista";
            ddlAnalista.DataBind();
            ddlAnalista.Items.Insert(0, new ListItem("Todos", string.Empty));
        }

        private void CargarDias()
        {
            int cicloId;
            int.TryParse(ddlCiclo.SelectedValue, out cicloId);
            ddlDia.DataSource = turnoNegocio.ListarDias(cicloId);
            ddlDia.DataTextField = "FechaPlanificada";
            ddlDia.DataValueField = "FechaPlanificada";
            ddlDia.DataTextFormatString = "{0:dd/MM/yyyy}";
            ddlDia.DataBind();
            ddlDia.Items.Insert(0, new ListItem("Todos", string.Empty));
        }

        private void CargarGrilla()
        {
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                gvTurnos.DataSource = null;
                gvTurnos.DataBind();
                ActualizarIndicadores(null);
                btnExportar.Enabled = false;
                return;
            }

            try
            {
                DataTable turnos = turnoNegocio.Listar(
                    cicloId,
                    ddlAnalista.SelectedValue,
                    ddlEstado.SelectedValue,
                    ObtenerDiaSeleccionado());
                gvTurnos.DataSource = turnos;
                gvTurnos.DataBind();
                ActualizarIndicadores(turnos);
                btnExportar.Enabled = true;
            }
            catch (SqlException)
            {
                MostrarMensaje("No se pudo consultar los turnos.", false);
            }
        }

        private void ActualizarIndicadores(DataTable turnos)
        {
            int total = 0;
            int pendientes = 0;
            int enEspera = 0;
            int turnados = 0;
            int entregados = 0;

            if (turnos != null)
            {
                foreach (DataRow fila in turnos.Rows)
                {
                    total++;
                    string estado = Convert.ToString(fila["EstadoTurno"]);
                    if (string.Equals(estado, "Entregado", StringComparison.OrdinalIgnoreCase))
                        entregados++;
                    else if (string.Equals(estado, "Turnado", StringComparison.OrdinalIgnoreCase))
                        turnados++;
                    else if (string.Equals(estado, "Espera de confirmación", StringComparison.OrdinalIgnoreCase))
                        enEspera++;
                    else
                        pendientes++;
                }
            }

            lblTotalTurnos.Text = total.ToString();
            lblTurnosPendientes.Text = pendientes.ToString();
            lblTurnosEnEspera.Text = enEspera.ToString();
            lblTurnosTurnados.Text = turnados.ToString();
            lblTurnosEntregados.Text = entregados.ToString();
        }

        private void ReiniciarPaginacion()
        {
            gvTurnos.PageIndex = 0;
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

        private DateTime? ObtenerDiaSeleccionado()
        {
            DateTime fecha;
            return DateTime.TryParse(
                ddlDia.SelectedValue,
                CultureInfo.CurrentCulture,
                DateTimeStyles.None,
                out fecha)
                    ? (DateTime?)fecha.Date
                    : null;
        }

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass =
                correcto ? "alert alert-success" : "alert alert-danger";
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }

        private static void SeleccionarSiExiste(
            DropDownList lista,
            string valor)
        {
            ListItem item = lista.Items.FindByValue(valor ?? string.Empty);
            if (item != null)
            {
                lista.ClearSelection();
                item.Selected = true;
            }
        }

        private static void AgregarSiFalta(
            DropDownList lista,
            string texto,
            string valor)
        {
            if (!string.IsNullOrWhiteSpace(valor) &&
                lista.Items.FindByValue(valor) == null)
                lista.Items.Add(new ListItem(texto, valor));
        }
    }
}
