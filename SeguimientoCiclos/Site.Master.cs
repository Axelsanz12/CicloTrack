using System;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace SeguimientoCiclos
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        protected HtmlGenericControl pnlUsuario;
        protected Label lblUsuario;
        protected HtmlGenericControl pnlSalir;

        protected void Page_Load(object sender, EventArgs e)
        {
            bool autenticado = Context.User != null && Context.User.Identity.IsAuthenticated;
            bool esCustomer = autenticado && Context.User.IsInRole("Customer");
            pnlUsuario.Visible = autenticado;
            pnlSalir.Visible = autenticado;
            lnkTurnos.Visible = autenticado;
            lnkImportar.Visible = autenticado;
            lnkSeguimiento.Visible = autenticado && !esCustomer;
            lnkIndicadores.Visible = autenticado && !esCustomer;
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
