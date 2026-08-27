using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;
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

        private string ApmReturnadoActivo
        {
            get { return Convert.ToString(ViewState["ApmReturnadoActivo"]); }
            set { ViewState["ApmReturnadoActivo"] = value; }
        }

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

            btnExportarCompleto.Visible =
                Request.IsAuthenticated && !Context.User.IsInRole("Invitado");
            pnlReturnado.Visible = PuedeReturnar();
            pnlExportarHistorial.Visible = PuedeReturnar();
            ConfigurarBotonReturnar();

            if (!IsPostBack)
            {
                CargarProgramas();
                CargarCiclos();
                CargarAnalistas();
                CargarDias();
                CargarApmsReturnables();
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
            ApmReturnadoActivo = string.Empty;
            CargarApmsReturnables();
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
                ApmReturnadoActivo = string.Empty;
                CargarApmsReturnables();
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
            bool bloqueado = datos["Bloqueado"] != DBNull.Value &&
                              Convert.ToBoolean(datos["Bloqueado"]);
            bool habilitadoPorReturnado = bloqueado && PuedeReturnar() &&
                string.Equals(
                    Convert.ToString(datos["ClienteCodigo"]),
                    ApmReturnadoActivo,
                    StringComparison.OrdinalIgnoreCase);

            if (entregado || (bloqueado && !habilitadoPorReturnado))
            {
                ddlFecha.Enabled = false;
                ddlFranja.Enabled = false;
                ddlEstadoTurno.Enabled = false;
            }
            else if (habilitadoPorReturnado)
            {
                // Returnar solo permite corregir fecha y horario. El estado
                // confirmado permanece bloqueado.
                ddlEstadoTurno.Enabled = false;
            }
        }

        protected void btnReturnar_Click(object sender, EventArgs e)
        {
            if (!PuedeReturnar())
            {
                MostrarMensaje("No tiene permisos para returnar turnos.", false);
                return;
            }

            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                MostrarMensaje("Seleccione un ciclo.", false);
                return;
            }

            if (string.IsNullOrWhiteSpace(ApmReturnadoActivo))
            {
                string clienteCodigo = ddlApmReturnado.SelectedValue;
                if (string.IsNullOrWhiteSpace(clienteCodigo))
                {
                    MostrarMensaje("Busque y seleccione un APM con turno asignado.", false);
                    return;
                }

                ApmReturnadoActivo = clienteCodigo;
                ReiniciarPaginacion();
                CargarGrilla();
                ConfigurarBotonReturnar();
                MostrarMensaje(
                    "APM habilitado temporalmente. Modifique fecha u horario y confirme el returnado.",
                    true);
                return;
            }

            var pedidoIds = new List<int>();
            var fechas = new List<DateTime?>();
            var franjas = new List<string>();
            var estados = new List<string>();

            for (int indice = 0; indice < gvTurnos.Rows.Count; indice++)
            {
                DataKey clave = gvTurnos.DataKeys[indice];
                if (!string.Equals(
                    Convert.ToString(clave.Values["ClienteCodigo"]),
                    ApmReturnadoActivo,
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                GridViewRow fila = gvTurnos.Rows[indice];
                DropDownList fecha = (DropDownList)fila.FindControl("ddlFechaTurno");
                DropDownList franja = (DropDownList)fila.FindControl("ddlFranja");
                DropDownList estado = (DropDownList)fila.FindControl("ddlEstadoTurno");
                if (fecha == null || franja == null || estado == null || !fecha.Enabled)
                    continue;

                object valorFechaAnterior = clave.Values["FechaTurno"];
                string fechaAnterior = valorFechaAnterior == null ||
                                       valorFechaAnterior == DBNull.Value ||
                                       string.IsNullOrWhiteSpace(Convert.ToString(valorFechaAnterior))
                    ? string.Empty
                    : Convert.ToDateTime(valorFechaAnterior).ToString("yyyy-MM-dd");
                string franjaAnterior = Convert.ToString(clave.Values["FranjaHoraria"]);
                if (string.Equals(fecha.SelectedValue, fechaAnterior, StringComparison.Ordinal) &&
                    string.Equals(franja.SelectedValue, franjaAnterior, StringComparison.Ordinal))
                    continue;

                int pedidoId;
                if (!int.TryParse(Convert.ToString(clave.Values["PedidoId"]), out pedidoId))
                    continue;

                DateTime fechaSeleccionada;
                pedidoIds.Add(pedidoId);
                fechas.Add(DateTime.TryParseExact(
                    fecha.SelectedValue,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out fechaSeleccionada)
                        ? (DateTime?)fechaSeleccionada.Date
                        : null);
                franjas.Add(franja.SelectedValue);
                estados.Add(estado.SelectedValue);
            }

            if (pedidoIds.Count == 0)
            {
                MostrarMensaje("No se detectaron cambios para confirmar.", false);
                return;
            }

            try
            {
                turnoNegocio.GuardarReturnado(
                    cicloId,
                    ApmReturnadoActivo,
                    pedidoIds,
                    fechas,
                    franjas,
                    estados,
                    txtObservacionReturnado.Text,
                    Feriados);
                ApmReturnadoActivo = string.Empty;
                txtObservacionReturnado.Text = string.Empty;
                CargarApmsReturnables();
                CargarGrilla();
                ConfigurarBotonReturnar();
                MostrarMensaje("Returnado confirmado. El turno volvió a quedar bloqueado.", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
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

        protected void btnExportarCompleto_Click(object sender, EventArgs e)
        {
            if (!Request.IsAuthenticated || Context.User.IsInRole("Invitado"))
            {
                Response.StatusCode = 403;
                MostrarMensaje("No tiene permisos para generar este reporte.", false);
                return;
            }

            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                MostrarMensaje("Seleccione un ciclo.", false);
                return;
            }

            DataTable tabla = turnoNegocio.ListarCompletoParaExportar(
                cicloId,
                ddlAnalista.SelectedValue,
                ddlEstado.SelectedValue,
                ObtenerDiaSeleccionado());
            ExportacionExcel.Exportar(
                this,
                tabla,
                "TurnosCompleto_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                new ExportacionExcel.Columna("Remito", "Remito"),
                new ExportacionExcel.Columna("Cliente", "Cliente"),
                new ExportacionExcel.Columna("Fantasia", "Fantasia"),
                new ExportacionExcel.Columna("Direccion", "Direccion"),
                new ExportacionExcel.Columna("Localidad", "Localidad"),
                new ExportacionExcel.Columna("Provincia", "Provincia"),
                new ExportacionExcel.Columna("Pedido", "Pedido"),
                new ExportacionExcel.Columna("NroEntrega", "Nro Entrega"),
                new ExportacionExcel.Columna("FechaOl", "Fecha_OL"),
                new ExportacionExcel.Columna("FechaEntrega", "FechaEntrega"),
                new ExportacionExcel.Columna("EstadoGuia", "EstadoGuia"),
                new ExportacionExcel.Columna("EstadoTurno", "estado de turno"),
                new ExportacionExcel.Columna("Turno", "turno"),
                new ExportacionExcel.Columna("Horario", "horario"),
                new ExportacionExcel.Columna("Analista", "analista"),
                new ExportacionExcel.Columna("CantidadReturnados", "Returnados"));
        }

        protected void btnExportarHistorial_Click(object sender, EventArgs e)
        {
            if (!PuedeReturnar() || !CoincidePasswordHistorial(txtPasswordHistorial.Text))
            {
                MostrarMensaje("Contraseña incorrecta o usuario sin permisos.", false);
                return;
            }
            int cicloId;
            if (!int.TryParse(ddlCiclo.SelectedValue, out cicloId))
            {
                MostrarMensaje("Seleccione un ciclo.", false);
                return;
            }
            DataTable tabla = turnoNegocio.ListarHistorialReturnados(
                cicloId, ddlAnalista.SelectedValue, ddlEstado.SelectedValue,
                ObtenerDiaSeleccionado(),
                txtBuscarApmReturnado.Text);
            ExportacionExcel.Exportar(this, tabla,
                "HistorialReturnados_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
                new ExportacionExcel.Columna("FechaModificacion", "Fecha y hora modificación"),
                new ExportacionExcel.Columna("EstadoTurno", "Estado de turno"),
                new ExportacionExcel.Columna("Analista", "Analista"),
                new ExportacionExcel.Columna("ClienteCodigo", "Cliente"),
                new ExportacionExcel.Columna("Fantasia", "APM"),
                new ExportacionExcel.Columna("Provincia", "Provincia"),
                new ExportacionExcel.Columna("Localidad", "Localidad"),
                new ExportacionExcel.Columna("FrecuenciaEntrega", "Frecuencia"),
                new ExportacionExcel.Columna("Remito", "Remito"),
                new ExportacionExcel.Columna("NumeroPedido", "Pedido"),
                new ExportacionExcel.Columna("NumeroEntrega", "Nro Entrega"),
                new ExportacionExcel.Columna("FechaPlanificada", "Día planificado"),
                new ExportacionExcel.Columna("FechaTurnoAnterior", "Turno anterior"),
                new ExportacionExcel.Columna("FechaTurnoNueva", "Turno nuevo"),
                new ExportacionExcel.Columna("HorarioAnterior", "Horario anterior"),
                new ExportacionExcel.Columna("HorarioNuevo", "Horario nuevo"),
                new ExportacionExcel.Columna("Observacion", "Observación"),
                new ExportacionExcel.Columna("NumeroReturnado", "Nro Returnado"));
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

        private void CargarApmsReturnables()
        {
            if (!PuedeReturnar()) return;

            int cicloId;
            int.TryParse(ddlCiclo.SelectedValue, out cicloId);
            string seleccionado = ddlApmReturnado.SelectedValue;
            DataTable tabla = turnoNegocio.ListarApmsReturnables(cicloId);
            tabla.Columns.Add("Descripcion", typeof(string));
            foreach (DataRow fila in tabla.Rows)
                fila["Descripcion"] = Convert.ToString(fila["Fantasia"]) +
                    " (" + Convert.ToString(fila["ClienteCodigo"]) + ")";

            ddlApmReturnado.DataSource = tabla;
            ddlApmReturnado.DataTextField = "Descripcion";
            ddlApmReturnado.DataValueField = "ClienteCodigo";
            ddlApmReturnado.DataBind();
            ddlApmReturnado.Items.Insert(0, new ListItem("Seleccione...", string.Empty));
            SeleccionarSiExiste(ddlApmReturnado, seleccionado);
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
                btnExportarCompleto.Enabled = false;
                btnReturnar.Enabled = false;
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
                btnExportarCompleto.Enabled = true;
                btnReturnar.Enabled = PuedeReturnar();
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

        private bool PuedeReturnar()
        {
            return Request.IsAuthenticated && Context.User != null &&
                   (Context.User.IsInRole("Administrador") ||
                    Context.User.IsInRole("Customer"));
        }

        private void ConfigurarBotonReturnar()
        {
            if (btnReturnar == null) return;
            bool confirmando = !string.IsNullOrWhiteSpace(ApmReturnadoActivo);
            btnReturnar.Text = confirmando ? "Confirmar returnado" : "Returnar";
            btnReturnar.CssClass = confirmando
                ? "btn btn-danger w-100"
                : "btn btn-warning w-100";
            btnReturnar.OnClientClick = confirmando
                ? "return confirm('¿Está seguro de confirmar el returnado? El turno volverá a quedar bloqueado.');"
                : "return confirm('¿Desea habilitar temporalmente el APM seleccionado para modificar su turno?');";
        }

        private static bool CoincidePasswordHistorial(string password)
        {
            string esperado = ConfigurationManager.AppSettings[
                "Seguridad.Returnados.PasswordHash"] ?? string.Empty;
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? string.Empty));
                var texto = new StringBuilder(hash.Length * 2);
                foreach (byte valor in hash) texto.Append(valor.ToString("x2"));
                byte[] izquierda = Encoding.UTF8.GetBytes(texto.ToString());
                byte[] derecha = Encoding.UTF8.GetBytes(esperado);
                if (izquierda.Length != derecha.Length) return false;
                int diferencia = 0;
                for (int i = 0; i < izquierda.Length; i++) diferencia |= izquierda[i] ^ derecha[i];
                return diferencia == 0;
            }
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
