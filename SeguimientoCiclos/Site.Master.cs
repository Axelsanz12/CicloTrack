using System;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace SeguimientoCiclos
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            bool autenticado = Context.User != null && Context.User.Identity.IsAuthenticated;
            bool esCustomer = autenticado && Context.User.IsInRole("Customer");
            bool esInvitado = autenticado && Context.User.IsInRole("Invitado");

            pnlUsuario.Visible = autenticado;
            pnlSalir.Visible = autenticado;


            lnkTurnos.Visible = autenticado && !esInvitado;
            lnkImportar.Visible = autenticado;
            lnkSeguimiento.Visible = autenticado;


            lnkPlanificacion.Visible = autenticado && Context.User.IsInRole("Administrador");
            lnkIndicadores.Visible = autenticado && !esCustomer && !esInvitado;
            lnkCiclos.Visible = autenticado && Context.User.IsInRole("Administrador");
            lnkMarca.NavigateUrl = esCustomer ? "~/Turnos.aspx" : "~/Inicio.aspx";
            if (autenticado)
            {
                lblUsuario.Text = Context.User.IsInRole("Administrador")
                    ? "Administrador"
                    : esCustomer
                        ? "Customer"
                    : "Operador";
            }
        }
    }
}
