using System;
using System.Security.Principal;
using System.Web;
using System.Web.Security;

namespace SeguimientoCiclos
{
    public class AplicacionWebForms : HttpApplication
    {
        protected void Application_Start()
        {
            // La inicialización global de WebForms se agregará aquí cuando sea necesaria.
        }

        protected void Application_AuthenticateRequest(object sender, EventArgs e)
        {
            if (Context.User == null ||
                !Context.User.Identity.IsAuthenticated ||
                !(Context.User.Identity is FormsIdentity))
            {
                return;
            }

            FormsIdentity identidad = (FormsIdentity)Context.User.Identity;
            Context.User = new GenericPrincipal(identidad, new[] { identidad.Ticket.UserData });
        }

        protected void Application_AuthorizeRequest(object sender, EventArgs e)
        {
            string ruta = Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            if (!ruta.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase) ||
                EsRutaPublica(ruta))
            {
                return;
            }

            if (Context.User != null && Context.User.Identity.IsAuthenticated)
            {
                if (Context.User.IsInRole("Customer") &&
                    !EsRutaPermitidaParaCustomer(ruta))
                {
                    Response.Redirect("~/Turnos.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                return;
            }

            string destino = Server.UrlEncode(Request.RawUrl);
            Response.Redirect("~/Login.aspx?returnUrl=" + destino, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static bool EsRutaPermitidaParaCustomer(string ruta)
        {
            return ruta.Equals("~/Seguimiento.aspx", StringComparison.OrdinalIgnoreCase) ||
                   ruta.Equals("~/Turnos.aspx", StringComparison.OrdinalIgnoreCase) ||
                   ruta.Equals("~/ImportarPedidos.aspx", StringComparison.OrdinalIgnoreCase) ||
                   ruta.Equals("~/CerrarSesion.aspx", StringComparison.OrdinalIgnoreCase);
        }

        private static bool EsRutaPublica(string ruta)
        {
            return ruta.Equals("~/Login.aspx", StringComparison.OrdinalIgnoreCase) ||
                   ruta.Equals("~/SincronizarPlanificacion.aspx", StringComparison.OrdinalIgnoreCase);
        }

    }
}
