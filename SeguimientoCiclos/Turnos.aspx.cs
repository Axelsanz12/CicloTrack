using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.Services;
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
            // Los datos de turnos dependen de la configuración del APM.
            // No se reutiliza una respuesta anterior del navegador.
            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));

            if (!IsPostBack)
            {
                CargarProgramas();
                CargarCiclos();
                CargarAnalistas();
                CargarDias();
                CargarGrilla();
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
            Label lblDisponibleDesde =
                (Label)e.Row.FindControl("lblDisponibleDesde");

            string pedidoId = Convert.ToString(datos["PedidoId"]);
            ddlFecha.Attributes["data-pedido-id"] = pedidoId;
            ddlFranja.Attributes["data-pedido-id"] = pedidoId;
            ddlEstadoTurno.Attributes["data-pedido-id"] = pedidoId;
            DateTime? fechaGuia = datos["FechaGuia"] == DBNull.Value
                ? (DateTime?)null
                : Convert.ToDateTime(datos["FechaGuia"]).Date;
            int? slaHoras = datos["TiempoEntregaHoras"] == DBNull.Value
                ? (int?)null
                : Convert.ToInt32(datos["TiempoEntregaHoras"]);
            DateTime? fechaDisponible = turnoNegocio.CalcularFechaDisponible(
                fechaGuia, slaHoras, Feriados);
            lblDisponibleDesde.Text = fechaDisponible.HasValue
                ? fechaDisponible.Value.ToString("dd/MM/yyyy")
                : "Sin fecha de guía";
            ddlFecha.Items.Add(new ListItem("Seleccione...", string.Empty));
            if (fechaDisponible.HasValue)
            {
                foreach (DateTime fecha in turnoNegocio.ObtenerFechasDisponibles(
                    frecuencia, fechaDisponible.Value, Feriados, 12))
                {
                    ddlFecha.Items.Add(new ListItem(
                        fecha.ToString(
                            "dddd dd/MM/yyyy",
                            new CultureInfo("es-AR")),
                        fecha.ToString("yyyy-MM-dd")));
                }
            }

            ddlFranja.Items.Add(new ListItem("Seleccione...", string.Empty));
            foreach (string franja in turnoNegocio.ObtenerFranjas(
                frecuencia, Convert.ToString(datos["Apm"])))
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
                    break;
                }
            }

            ddlPrograma.DataSource = programasBeta;
            ddlPrograma.DataTextField = "Nombre";
            ddlPrograma.DataValueField = "Id";
            ddlPrograma.DataBind();
        }

        private void CargarCiclos()
        {
            // Se filtra por el nombre visible, no por un ID histórico de
            // Programas, para que todos los ciclos Beta aparezcan juntos.
            ddlCiclo.Items.Clear();
            ddlCiclo.Items.Insert(0, new ListItem("Seleccione...", string.Empty));
            foreach (SeguimientoCiclos.Dominio.Ciclo ciclo in cicloNegocio.Listar())
            {
                if (ciclo.Activo && string.Equals(
                    ciclo.ProgramaNombre, NombrePrograma,
                    StringComparison.OrdinalIgnoreCase))
                {
                    ddlCiclo.Items.Add(new ListItem(
                        ciclo.FechaInicio.ToString("dd/MM/yyyy"),
                        ciclo.Id.ToString()));
                }
            }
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
                correcto
                    ? "notificacion-turnos-datos notificacion-turnos-exito"
                    : "notificacion-turnos-datos notificacion-turnos-error";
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

        [WebMethod]
        public static ResultadoGuardadoTurno GuardarTurnoAjax(
            int pedidoId,
            string fechaTurno,
            string franjaHoraria,
            string estado)
        {
            try
            {
                HttpContext contexto = HttpContext.Current;
                if (contexto == null || contexto.User == null ||
                    !contexto.User.Identity.IsAuthenticated)
                    return ResultadoGuardadoTurno.Error("La sesión expiró. Ingrese nuevamente.");

                if (!string.Equals(contexto.Request.HttpMethod, "POST",
                    StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(contexto.Request.Headers["X-Requested-With"],
                        "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
                    return ResultadoGuardadoTurno.Error("Solicitud no válida.");

                DateTime fecha;
                DateTime? fechaSeleccionada = DateTime.TryParseExact(
                    fechaTurno,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out fecha)
                        ? (DateTime?)fecha
                        : null;
                TurnoNegocio negocio = new TurnoNegocio();
                negocio.GuardarDesdePedido(
                    pedidoId,
                    fechaSeleccionada,
                    franjaHoraria,
                    estado,
                    negocio.ListarFeriados());
                return ResultadoGuardadoTurno.Exito("Turno guardado.");
            }
            catch (Exception ex)
            {
                return ResultadoGuardadoTurno.Error(ex.Message);
            }
        }
    }

    public class ResultadoGuardadoTurno
    {
        public bool Correcto { get; set; }
        public string Mensaje { get; set; }

        public static ResultadoGuardadoTurno Exito(string mensaje)
        {
            return new ResultadoGuardadoTurno { Correcto = true, Mensaje = mensaje };
        }

        public static ResultadoGuardadoTurno Error(string mensaje)
        {
            return new ResultadoGuardadoTurno { Correcto = false, Mensaje = mensaje };
        }
    }
}
