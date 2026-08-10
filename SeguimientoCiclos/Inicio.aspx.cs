using System;
using System.Web.UI.WebControls;

namespace SeguimientoCiclos
{
    public partial class Inicio : System.Web.UI.Page
    {
        protected Panel pnlCiclos;

        protected void Page_Load(object sender, EventArgs e)
        {
            pnlCiclos.Visible = Context.User != null &&
                Context.User.IsInRole("Administrador");
        }
    }
}
