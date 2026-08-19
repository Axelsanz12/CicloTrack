using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI.WebControls;
using SeguimientoCiclos.Dominio;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    public partial class Inicio : System.Web.UI.Page
    {
        protected Panel pnlCiclos;
        protected Panel pnlEstadoOperativo;
        protected Panel pnlAlertasInicio;
        protected Label lblCicloActivo;
        protected Label lblPedidosActivos;
        protected Label lblAvanceActivo;
        protected Label lblCierreActivo;
        protected Label lblAlertasInicio;

        private readonly CicloNegocio cicloNegocio = new CicloNegocio();
        private readonly ImportacionPedidosNegocio pedidosNegocio = new ImportacionPedidosNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            pnlCiclos.Visible = Context.User != null && Context.User.IsInRole("Administrador");
            if (!IsPostBack) CargarEstadoOperativo();
        }

        private void CargarEstadoOperativo()
        {
            try
            {
            IList<Ciclo> todos = cicloNegocio.Listar();
            List<Ciclo> activos = new List<Ciclo>();
            Ciclo actual = null;
            foreach (Ciclo ciclo in todos)
            {
                if (!ciclo.Activo) continue;
                activos.Add(ciclo);
                if (ciclo.FechaInicio.Date <= DateTime.Today && ciclo.FechaCierre.Date >= DateTime.Today)
                    actual = ciclo;
            }
            if (actual == null && activos.Count > 0) actual = activos[0];
            if (actual == null) return;

            DataTable tabla = pedidosNegocio.ListarSeguimiento(actual.Id, null, "", "", "", "", "");
            HashSet<string> pedidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> entregados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in tabla.Rows)
            {
                string pedido = Convert.ToString(fila["NumeroPedidoMulti"]);
                if (string.IsNullOrWhiteSpace(pedido)) continue;
                pedidos.Add(pedido.Trim());
                if (string.Equals(Convert.ToString(fila["EstadoGuia"]).Trim(), "E", StringComparison.OrdinalIgnoreCase))
                    entregados.Add(pedido.Trim());
            }
            pnlEstadoOperativo.Visible = true;
            lblCicloActivo.Text = actual.ProgramaNombre + " · " + actual.FechaInicio.ToString("dd/MM/yyyy");
            lblPedidosActivos.Text = pedidos.Count.ToString();
            lblAvanceActivo.Text = pedidos.Count == 0 ? "0%" : Math.Round((decimal)entregados.Count * 100 / pedidos.Count, 1) + "%";
            lblCierreActivo.Text = actual.FechaCierre.ToString("dd/MM/yyyy");

            int restantes = (actual.FechaCierre.Date - DateTime.Today).Days;
            List<string> alertas = new List<string>();
            if (activos.Count > 1) alertas.Add("Hay " + activos.Count + " ciclos activos en simultáneo.");
            if (restantes >= 0 && restantes <= 2) alertas.Add("El ciclo finaliza en " + (restantes + 1) + " día(s).");
            if (alertas.Count > 0)
            {
                pnlAlertasInicio.Visible = true;
                lblAlertasInicio.Text = string.Join(" ", alertas);
            }
            }
            catch
            {
                pnlEstadoOperativo.Visible = false;
            }
        }
    }
}
